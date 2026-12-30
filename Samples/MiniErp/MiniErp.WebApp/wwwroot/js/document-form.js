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
        const Recalculate = this.AddToolBarButton("Recalculate", "Recalculate", "table_refresh.png");
        this.ToolBar.PlaceControlAfter(this.Buttons.Save, Post);
        this.ToolBar.PlaceControlAfter(Post, Recalculate);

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

        await super.RenderItemPageAsync();
        const Row = this.Module?.Row;
        this.LoadedPartnerId = Row?.Table?.Name === "Trade" ? Row.Get("PersonId") : null;
    }

    /** Releases the popup menu along with the form. */
    DoDispose() {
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
        this.SetButtonEnabled("Recalculate", CanAct && Status === 1);
        this.SetButtonEnabled("Post", CanAct && IsSaved && Status === 1);
        this.SetButtonEnabled("Create", CanAct && IsSaved && Status === 2);
        if (this.DocumentActionRunning || (IsEdit && Status !== 1)) {
            this.SetButtonEnabled("Save", false);
        }
    }

    /** Dispatches document toolbar actions and leaves standard actions to WebDesk. */
    async HandleToolBarButtonClick(Args) {
        switch (Args?.Command) {
            case "Recalculate":
                if (this.IsButtonExecutable("Recalculate")) {
                    await this.RecalculateAsync();
                }
                break;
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

    /** Returns the server field-change context when the user has selected a different partner. */
    GetPartnerChange() {
        const Row = this.Module?.Row;
        if (Row?.Table?.Name === "Trade" && Row.Get("PersonId") && Row.Get("PersonId") !== this.LoadedPartnerId) {
            return { TableName: "Trade", FieldName: "PersonId" };
        }

        return null;
    }

    /** Calculates the working draft and applies the returned packet without saving it. */
    async ApplyDraftCalculationAsync(Change) {
        const Draft = this.Module.toDataJSON();
        const Before = JSON.stringify(Draft);
        const Packet = await this.ExecuteWithSpinner(function () {
            return tp.AjaxRequest.Execute("Document.Calculate", {
                ModuleName: this.ModuleName,
                WebFormName: this.GetWebFormName(),
                DataModule: Draft,
                ...Change
            });
        });
        if (JSON.stringify(this.Module.toDataJSON()) !== Before) {
            throw new Error("The draft changed during calculation. Recalculate again.");
        }

        this.Module.Assign(Packet.DataModule);
        await this.RenderItemPageAsync();
    }

    /** Runs the explicit Recalculate action. */
    async RecalculateAsync() {
        await this.RunDocumentActionAsync(async () => {
            await this.ApplyDraftCalculationAsync(this.GetPartnerChange());
            this.ReportSuccess("Document recalculated.");
        }, "Calculation failed");
    }

    /** Applies the selected partner's defaults before saving a trade document. */
    async SaveAsync() {
        const Change = this.GetPartnerChange();
        if (Change && this.IsReadOnly !== true && this.GetDocumentStatus() === 1) {
            await this.RunDocumentActionAsync(async () => {
                await this.ApplyDraftCalculationAsync(Change);
                await super.SaveAsync();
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
