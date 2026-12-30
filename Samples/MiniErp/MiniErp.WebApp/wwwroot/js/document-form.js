/** Makes the generated fields and details of a finalized document read-only. */
app.DocumentItemPageBuilder = class extends app.ItemPageBuilder {
    /** Preserves descriptor field restrictions on editable drafts. */
    IsReadOnlyColumn(Column) {
        return this.Form.GetDocumentStatus() !== 1 || super.IsReadOnlyColumn(Column);
    }

    /** Allows detail editing only on a draft. */
    IsDetailGridEditable() {
        return this.Form.GetDocumentStatus() === 1 && super.IsDetailGridEditable();
    }
};

/** Opens MiniErp document forms with the actions available for each document type. */
app.DocumentForm = class extends tp.WebDataForm {
    /** Keeps document actions in the Save group, before Cancel and Close. */
    CreateToolBar(Element) {
        super.CreateToolBar(Element);
        const Post = this.AddToolBarButton("Post", "Post Document", "document_mark_as_final.png");
        this.ToolBar.PlaceControlAfter(this.Buttons.Save, Post);

        this.UpdateToolBar();
    }

    /** Adds the available transformations once WebDesk has assigned the form context. */
    async StartAsync() {
        const FormName = this.GetWebFormName();
        const Targets = app.DocumentForm.Transformations[FormName] ?? [];
        if (Targets.length > 0) {
            const CancellationOnly = ["CustomerReceipt", "SupplierPayment", "StockTrade"].includes(FormName);
            const Icon = CancellationOnly ? "document_torn.png" : "document_export.png";
            this.CreateDocumentButton = this.AddToolBarButton("Create", "Create Document", Icon);
            this.ToolBar.PlaceControlAfter(this.Buttons.Post, this.CreateDocumentButton);
            this.TransformMenu = new tp.ContextMenu();
            for (const [Target, Caption] of Targets) {
                this.TransformMenu.AddMenuItem(Caption, Target);
            }
            this.TransformMenu.On("ItemClick", Args => this.TransformAsync(Args.Command));
        }

        await super.StartAsync();
    }

    /** Creates the document-specific editor for both drafts and posted documents. */
    async RenderItemPageAsync() {
        if (!(this.ItemPageBuilder instanceof app.DocumentItemPageBuilder)) {
            this.ItemPageBuilder = new app.DocumentItemPageBuilder(this);
        }

        this.StopWatchingDraft();
        await super.RenderItemPageAsync();
        this.WatchDraft();
    }

    /** Stop listening before the module restores the original values. */
    CancelChanges() {
        this.StopWatchingDraft();
        super.CancelChanges();
    }

    /** Releases the popup menu along with the form. */
    DoDispose() {
        this.StopWatchingDraft();
        this.TransformMenu?.Dispose();
        super.DoDispose();
    }

    /** Gets the lifecycle status from the current item. */
    GetDocumentStatus() {
        const Row = this.Module?.Row;
        const StatusField = Row?.Table?.IndexOfColumn("TradeStatusId") >= 0 ? "TradeStatusId" : "StatusId";
        return Row?.Table?.IndexOfColumn(StatusField) >= 0 ? Number(Row.Get(StatusField)) : 0;
    }

    /** Updates document actions according to the current item and editor state. */
    EnableCommands() {
        super.EnableCommands();
        const CanAct = this.IsReadOnly !== true && !this.DocumentActionRunning && this.IsItemState();
        const IsEdit = this.FormState === tp.WebDataFormState.Edit;
        const Status = this.GetDocumentStatus();
        const IsSaved = IsEdit && !this.HasChanges();
        this.SetButtonEnabled("Post", CanAct && IsSaved && Status === 1);
        this.SetButtonEnabled("Create", CanAct && IsSaved && Status === 2);
        if (this.DocumentActionRunning || (IsEdit && Status !== 1)) {
            this.SetButtonEnabled("Save", false);
        }
    }

    /** Dispatches document toolbar actions and leaves standard actions to WebDesk. */
    async HandleToolBarButtonClick(Args) {
        switch (Args?.Command) {
            case "Post":
                if (this.IsButtonExecutable("Post")) {
                    await this.PostAsync();
                }
                break;
            case "Create":
                if (this.IsButtonExecutable("Create")) {
                    const Rect = this.CreateDocumentButton.Handle.getBoundingClientRect();
                    this.TransformMenu.ShowAt(Rect.left, Rect.bottom);
                }
                break;
            default:
                await super.HandleToolBarButtonClick(Args);
                break;
        }
    }

    /** Runs one document action at a time and reports server failures in the form. */
    async RunDocumentActionAsync(Action, FailureText) {
        if (this.DocumentActionRunning) {
            return;
        }

        this.DocumentActionRunning = true;
        this.UpdateToolBar();
        try {
            await Action();
        } catch (Error) {
            this.ReportError(FailureText + ": " + tp.ExceptionText(Error));
        } finally {
            this.DocumentActionRunning = false;
            this.UpdateToolBar();
        }
    }

    /** Accepts a transformed draft only after it has been saved successfully. */
    async OkAsync() {
        if (this.IsModal && this.InitialDataModule && this.FormState === tp.WebDataFormState.Insert) {
            await this.SaveAsync();
            if (this.FormState !== tp.WebDataFormState.Edit) {
                return;
            }
        }

        if (this.IsModal && this.InitialDataModule && this.HasChanges()) {
            await this.SaveAsync();
            if (this.HasChanges()) {
                return;
            }
        }

        await super.OkAsync();
    }

    /** Observe only the current editable draft. Grid editors post to the row on commit. */
    WatchDraft() {
        if (this.IsReadOnly || !this.IsItemState() || this.GetDocumentStatus() !== 1) {
            return;
        }

        const Draft = { Row: this.Module.Row, Listeners: [], Changes: [], Applying: false };
        this.Draft = Draft;
        for (const Table of this.Module.DataSet.Tables) {
            if (Table === this.Module.tblList) {
                continue;
            }

            const Listen = (Name, Handler) => {
                const Listener = Table.On(Name, Handler);
                Draft.Listeners.push(() => Table.Off(Name, Listener));
            };
            Listen("RowModified", Args => {
                const Field = Args.Column.Name;
                if (app.DocumentForm.CalculationFields.has(Field) || Field.startsWith("Billing") || Field.startsWith("Shipping")) {
                    this.QueueCalculation(Draft, Args.Row, Field);
                }
            });
            if (Table !== this.Module.tblItem) {
                Listen("RowAdded", () => this.QueueCalculation(Draft));
                Listen("RowRemoved", () => this.QueueCalculation(Draft));
            }
        }
    }

    /** Invalidate pending responses before leaving or rebuilding the item. */
    StopWatchingDraft() {
        if (this.Draft) {
            clearTimeout(this.Draft.Timer);
            for (const Remove of this.Draft.Listeners) {
                Remove();
            }
            this.Draft = null;
        }
    }

    /** Coalesce repeated edits without losing the field that drives discounts or defaults. */
    QueueCalculation(Draft, Row, Field) {
        if (Draft.Applying || this.Draft !== Draft || !this.IsItemState()) {
            return;
        }

        const Changes = Draft.Changes;
        const Previous = Changes.findIndex(Change => Change.Row === Row && Change.Field === Field);
        if (Previous >= 0) {
            Changes.splice(Previous, 1);
        }
        Changes.push({ Row, Field });
        clearTimeout(Draft.Timer);
        Draft.Timer = setTimeout(() => this.FlushCalculations(Draft), 150);
    }

    /** Drain one request at a time. Save shares the same promise and retries a failed preview. */
    FlushCalculations(Draft) {
        clearTimeout(Draft.Timer);
        if (!Draft.Pending) {
            Draft.Pending = this.CalculateDraftAsync(Draft).catch(Error => {
                if (this.Draft === Draft) {
                    this.ReportError("Calculation failed: " + tp.ExceptionText(Error));
                }
                return false;
            }).finally(() => {
                Draft.Pending = null;
            });
        }
        return Draft.Pending;
    }

    /** Ignore replies for an old document or a packet changed while the request was in flight. */
    async CalculateDraftAsync(Draft) {
        const Active = () => this.Draft === Draft && this.Module.Row === Draft.Row && this.IsItemState();
        while (Draft.Changes.length > 0) {
            if (!Active()) {
                return false;
            }
            const Change = Draft.Changes[0];
            const { Row, Field } = Change;
            if (Row && !Row.Table.Rows.includes(Row)) {
                Draft.Changes.shift();
                continue;
            }

            const DataModule = this.Module.toDataJSON();
            const Before = JSON.stringify(DataModule);
            const Packet = await tp.AjaxRequest.Execute("Document.Calculate", {
                ModuleName: this.ModuleName,
                WebFormName: this.GetWebFormName(),
                DataModule,
                TableName: Row?.Table.Name,
                FieldName: Field,
                RowKey: Row && Row !== Draft.Row ? Row.Get(Row.Table.KeyField) : undefined
            });
            if (!Active()) {
                return false;
            }
            if (Change !== Draft.Changes[0] || JSON.stringify(this.Module.toDataJSON()) !== Before) {
                continue;
            }

            Draft.Applying = true;
            try {
                this.ApplyCalculatedValues(new tp.DataModule(Packet.DataModule), Draft.Changes.slice(1));
                Draft.Changes.shift();
            } finally {
                Draft.Applying = false;
            }
        }
        return true;
    }

    /** Update bound cells in place so the current grid, selection and editors survive. */
    ApplyCalculatedValues(Calculated, Pending) {
        for (const Source of Calculated.DataSet.Tables) {
            const Table = this.Module.FindTable(Source.Name);
            if (!Table || Table === this.Module.tblList) {
                continue;
            }

            const Rows = new Map(Table.Rows.map(Row => [Row.Get(Table.KeyField), Row]));
            for (const Result of Source.Rows) {
                const Row = Rows.get(Result.Get(Source.KeyField));
                if (!Row) {
                    continue;
                }

                for (const Column of Source.Columns) {
                    const Value = Result.Get(Column);
                    const Current = Row.Get(Column.Name);
                    // A later edit (e.g. a discount amount after a quantity change) takes precedence.
                    if (Value?.valueOf() !== Current?.valueOf()
                        && !Pending.some(Change => Change.Row === Row && Change.Field === Column.Name)) {
                        Row.Set(Column.Name, Value);
                    }
                }
            }
        }
    }

    /** Finish pending field calculations before committing the working packet. */
    async SaveAsync() {
        const Draft = this.Draft;
        if (Draft?.Changes.length) {
            await this.RunDocumentActionAsync(async () => {
                if (await this.FlushCalculations(Draft) && this.Draft === Draft) {
                    await super.SaveAsync();
                }
            }, "Save failed");
            return;
        }
        await super.SaveAsync();
    }

    /** Posts the saved draft and reloads the posted document. */
    async PostAsync() {
        await this.RunDocumentActionAsync(async () => {
            if (await tp.YesNoBoxAsync("Post this document?") !== true) {
                return;
            }

            const Id = this.Module.Id;
            await this.ExecuteWithSpinner(function () {
                return tp.AjaxRequest.Execute("Document.Post", {
                    ModuleName: this.ModuleName,
                    WebFormName: this.GetWebFormName(),
                    Id: Id
                });
            });
            this.ListIsDirty = true;
            await this.EditItemAsync(Id);
            this.ReportSuccess("Document posted.");
        }, "Post failed");
    }

    /** Creates a working target draft and opens it in a separate form. */
    async TransformAsync(Target) {
        if (!this.IsButtonExecutable("Create")) {
            return;
        }

        await this.RunDocumentActionAsync(async () => {
            const Id = this.Module.Id;
            const Packet = await this.ExecuteWithSpinner(function () {
                return tp.AjaxRequest.Execute("Document.Transform", {
                    ModuleName: this.ModuleName,
                    WebFormName: this.GetWebFormName(),
                    Id: Id,
                    TargetModuleName: Target
                });
            });
            await tp.ShowWebFormModalAsync(Target, {
                InitialDataModule: Packet.DataModule,
                InitialFormState: tp.WebDataFormState.Insert
            }, tp.Classes.WebDeskLocatorForm);
            this.ListIsDirty = true;
            await this.EditItemAsync(Id);
        }, "Could not create document");
    }
};

// Inputs handled by the commercial, inventory, payment and journal modules.
app.DocumentForm.CalculationFields = new Set([
    "ProductId", "UnitOfMeasureId", "Quantity", "UnitPrice", "DiscountPercent", "DiscountAmount",
    "TaxProductGroupId", "ChargesAmount", "TradeDate", "BranchId", "PersonId", "TaxBusinessGroupId",
    "OriginTaxJurisdictionId", "DestinationTaxJurisdictionId", "WarehouseId", "CountedQuantity",
    "UnitCost", "Amount", "DebitAmount", "CreditAmount"
]);

app.DocumentForm.Transformations = {
    SalesOrder: [["SalesDeliveryNote", "Create Delivery Note"]],
    SalesDeliveryNote: [["SalesInvoice", "Create Invoice"], ["SalesReturn", "Create Return"]],
    SalesInvoice: [
        ["CustomerReceipt", "Create Receipt"],
        ["SalesCreditNote", "Create Credit Note"],
        ["SalesCancellation", "Create Invoice Cancellation"]
    ],
    CustomerReceipt: [["CustomerReceiptCancellation", "Create Receipt Cancellation"]],
    PurchaseOrder: [["PurchaseDeliveryNote", "Create Delivery Note"]],
    PurchaseDeliveryNote: [["PurchaseInvoice", "Create Invoice"], ["PurchaseReturn", "Create Return"]],
    PurchaseInvoice: [
        ["SupplierPayment", "Create Payment"],
        ["PurchaseCreditNote", "Create Credit Note"],
        ["PurchaseCancellation", "Create Invoice Cancellation"]
    ],
    SupplierPayment: [["SupplierPaymentCancellation", "Create Payment Cancellation"]],
    StockTrade: [["StockTrade", "Create Stock Transaction Cancellation"]]
};
