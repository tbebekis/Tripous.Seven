using Avalonia.VisualTree;
using MiniErp.Common;

namespace MiniErp.RemApp;

/// <summary>
/// Supports remote document calculation, posting, and transformation.
/// </summary>
public sealed class RemoteDocumentForm : RemoteDataForm
{
    Button fCalculate;
    Button fPost;
    Button fTransform;
    Button fEditProductName;
    bool fCalculating;
    bool fExecutingDocumentAction;

    /// <summary>
    /// Gets the status of the currently displayed document.
    /// </summary>
    TradeStatus CurrentStatus
    {
        get
        {
            string Field = CurrentRow?.Table.TableName == "Trade" ? "TradeStatusId" : "StatusId";
            return CurrentRow?[Field] is int Value ? (TradeStatus)Value : TradeStatus.None;
        }
    }

    /// <summary>
    /// Adds document actions beside Save.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        fCalculate = ToolBar.AddButton("table_refresh.png", "Recalculate", CalculateAsync);
        ToolBar.PlaceControlAfter(btnSave, fCalculate);
        fPost = ToolBar.AddButton("table_refresh.png", "Post", PostAsync);
        ToolBar.PlaceControlAfter(fCalculate, fPost);
        (string Target, string Label)[] Actions = DataFormContext.RegistryName switch
        {
            "SalesOrder" => [("SalesDeliveryNote", "Create Delivery Note")],
            "SalesDeliveryNote" => [("SalesInvoice", "Create Invoice"), ("SalesReturn", "Create Return")],
            "SalesInvoice" =>
            [
                ("CustomerReceipt", "Create Receipt"),
                ("SalesCreditNote", "Create Credit Note"),
                ("SalesCancellation", "Create Invoice Cancellation"),
            ],
            "CustomerReceipt" => [("CustomerReceiptCancellation", "Create Receipt Cancellation")],
            "PurchaseOrder" => [("PurchaseDeliveryNote", "Create Delivery Note")],
            "PurchaseDeliveryNote" => [("PurchaseInvoice", "Create Invoice"), ("PurchaseReturn", "Create Return")],
            "PurchaseInvoice" =>
            [
                ("SupplierPayment", "Create Payment"),
                ("PurchaseCreditNote", "Create Credit Note"),
                ("PurchaseCancellation", "Create Invoice Cancellation"),
            ],
            "SupplierPayment" => [("SupplierPaymentCancellation", "Create Payment Cancellation")],
            "StockTrade" => [("StockTrade", "Create Stock Transaction Cancellation")],
            _ => [],
        };
        ContextMenu Menu = new();
        foreach ((string Target, string Label) in Actions)
        {
            if (DataFormContext.RegistryFinder.FindForm(Target) != null)
            {
                MenuItem Item = new() { Header = Label };
                Item.Click += async (_, _) => await TransformAsync(Target);
                Menu.Items.Add(Item);
            }
        }

        if (Menu.Items.Count > 0)
        {
            fTransform = ToolBar.AddButton(null, "Create…", () => Menu.Open(fTransform));
            fTransform.Width = 78;
            fTransform.ContextMenu = Menu;
            ToolBar.PlaceControlAfter(fPost, fTransform);
        }
        if (ModuleDef.Table.Name == "Trade")
        {
            fEditProductName = ToolBar.AddButton("table_edit.png", "Edit Product Name", EditProductNameAsync);
            ToolBar.PlaceControlAfter(fTransform ?? fPost, fEditProductName);
        }
        return true;
    }

    /// <summary>
    /// Enables actions according to the current document status.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        if (fCalculate == null)
        {
            return;
        }

        fCalculate.IsEnabled = CanEditDraft();
        fPost.IsEnabled = CanRunSavedAction(TradeStatus.Draft);
        if (fTransform != null)
        {
            fTransform.IsEnabled = CanRunSavedAction(TradeStatus.Posted);
        }

        if (fEditProductName != null)
        {
            fEditProductName.IsEnabled = CanEditDraft();
        }

        if (FormState.In(DataFormState.Insert | DataFormState.Edit))
        {
            bool Locked = CurrentStatus != TradeStatus.Draft;
            ItemPage?.SetReadOnly(IsReadOnlyForm || Locked);
            btnSave.IsEnabled &= !Locked;
        }
    }

    /// <summary>
    /// Identifies an editable working draft.
    /// </summary>
    bool CanEditDraft()
    {
        return !fCalculating && !fExecutingDocumentAction && IsEnabled && IsEditableForm &&
            FormState.In(DataFormState.Insert | DataFormState.Edit) &&
            CurrentStatus == TradeStatus.Draft;
    }

    /// <summary>
    /// Edits the product snapshot on the selected commercial draft line.
    /// </summary>
    async Task EditProductNameAsync()
    {
        if (!CanEditDraft())
        {
            return;
        }

        GroupGrid Grid = ItemPage?.GetVisualDescendants().OfType<GroupGrid>()
            .FirstOrDefault(Item => GroupGridBinder.GetCurrentRowView(Item)?.Row.Table.TableName == "TradeLine");
        if (Grid?.IsEditing == true)
        {
            await MessageBox.Info("Finish editing the current cell before changing the product name.", this);
            return;
        }

        DataRow Line = Grid == null ? null : GroupGridBinder.GetCurrentRowView(Grid)?.Row;
        if (Line == null || Line.RowState is DataRowState.Deleted or DataRowState.Detached || Line.IsNull("ProductId"))
        {
            await MessageBox.Info("Select a line with a product first.", this);
            return;
        }

        InputBoxData Input = await InputBox.ShowModal("Product Name", Line.Field<string>("ProductName") ?? "", this);
        if (!Input.Result || !CanEditDraft() || !ReferenceEquals(Line, GroupGridBinder.GetCurrentRowView(Grid)?.Row))
        {
            return;
        }

        int MaxLength = Line.Table.Columns["ProductName"].MaxLength;
        if (string.IsNullOrWhiteSpace(Input.Value) || Input.Value.Length > MaxLength)
        {
            await MessageBox.Error($"Enter a product name between 1 and {MaxLength} characters.", this);
            return;
        }

        Line["ProductName"] = Input.Value;
        UpdateUi();
    }

    /// <summary>
    /// Checks the form state before running an action on a persisted document.
    /// </summary>
    bool CanRunSavedAction(TradeStatus Status)
    {
        return !fCalculating && !fExecutingDocumentAction && IsEnabled && IsEditableForm &&
            FormState == DataFormState.Edit && CurrentStatus == Status;
    }

    /// <summary>
    /// Confirms and posts the saved draft, then refreshes its current status.
    /// </summary>
    Task PostAsync()
    {
        return RunSavedActionAsync(TradeStatus.Draft, async (Source, Id) =>
        {
            if (await MessageBox.YesNo($"Post {CurrentRow["Code"]}?", this))
            {
                string Code = await Source.PostAsync(Id);
                Ui.SuccessNote($"Posted {Code}");
                await ExecuteRefresh();
            }
        });
    }

    /// <summary>
    /// Opens the transformed draft in a modal target form.
    /// </summary>
    Task TransformAsync(string TargetName)
    {
        return RunSavedActionAsync(TradeStatus.Posted, async (Source, Id) =>
        {
            if (await DataFormContext.ReferenceDataSourceFactory(TargetName) is not RemoteFormDataModule Target)
            {
                throw new InvalidOperationException($"Could not open {TargetName}.");
            }

            Target.InitialDraft = await Source.TransformAsync(Id, TargetName);
            DataFormContext Context = DataFormContext.CreateWithDataSource(TargetName, Target, this, DataFormContext.RegistryFinder);
            Context.ReferenceDataSourceFactory = DataFormContext.ReferenceDataSourceFactory;
            Context.StartAction = DataFormAction.Insert;
            await AppFormDialog.ShowModalDataForm(Context);
            await ExecuteRefresh();
        });
    }

    /// <summary>
    /// Runs one saved-document action at a time and reports server failures.
    /// </summary>
    async Task RunSavedActionAsync(TradeStatus Status, Func<RemoteFormDataModule, string, Task> Action)
    {
        if (!CanRunSavedAction(Status) || DataFormContext.DataSource is not RemoteFormDataModule Source)
        {
            return;
        }

        fExecutingDocumentAction = true;
        IsEnabled = false;
        try
        {
            if (Source.HasChanges() || ItemPage.GetVisualDescendants().OfType<GroupGrid>().Any(Grid => Grid.IsEditing))
            {
                await MessageBox.Error("Save the current document before running this action.", this);
                return;
            }

            string Id = Convert.ToString(CurrentRow[ModuleDef.Table.KeyField]);
            await Action(Source, Id);
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
        finally
        {
            IsEnabled = true;
            fExecutingDocumentAction = false;
            UpdateUi();
        }
    }

    /// <summary>
    /// Blocks keyboard Save for a locked document.
    /// </summary>
    protected override bool Executing(DataFormAction Value)
    {
        return (Value == DataFormAction.Save && CurrentStatus != TradeStatus.Draft) || base.Executing(Value);
    }

    /// <summary>
    /// Previews the draft and discards results if a newer edit or view takes precedence.
    /// </summary>
    async Task CalculateAsync()
    {
        if (!CanEditDraft() || DataFormContext.DataSource is not RemoteFormDataModule Source)
        {
            return;
        }

        GroupGrid Grid = ItemPage?.GetVisualDescendants().OfType<GroupGrid>().FirstOrDefault(Item => Item.IsEditing);
        if (Grid != null)
        {
            GroupGridInplaceEditorBase Editor = Grid.GetVisualChildren().OfType<GroupGridInplaceEditorBase>().FirstOrDefault();
            if (Editor == null || !Grid.CommitEdit(Editor.Value))
            {
                return;
            }
        }

        fCalculating = true;
        fCalculate.IsEnabled = false;
        try
        {
            await Source.CalculateAsync(() =>
                TopLevel.GetTopLevel(this) != null && IsEnabled && FormState.In(DataFormState.Insert | DataFormState.Edit) &&
                !ItemPage.GetVisualDescendants().OfType<GroupGrid>().Any(Item => Item.IsEditing) &&
                TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is not TextBox);
        }
        catch (Exception Error)
        {
            if (TopLevel.GetTopLevel(this) != null)
            {
                await MessageBox.Error(Error.Message, this);
            }
        }
        finally
        {
            fCalculating = false;
            UpdateUi();
        }
    }
}
