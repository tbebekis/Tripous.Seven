namespace MiniErp.Desktop;

/// <summary>
/// Edits purchase orders and creates delivery drafts from posted orders.
/// </summary>
public sealed class PurchaseOrderForm : DocumentDataForm
{
    Button btnCreateDeliveryNote;

    /// <summary>
    /// Opens a purchase delivery draft for the current purchase order.
    /// </summary>
    async Task ExecuteCreateDeliveryNote()
    {
        if (Module is PurchaseOrderDataModule { CanCreateDeliveryNote: true } Order)
        {
            await OpenTransformedDocument("PurchaseDeliveryNote", "Purchase Delivery Note", Order.CreateDeliveryNote);
        }
    }

    /// <summary>
    /// Adds the transformation action after Post.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnCreateDeliveryNote = ToolBar.AddButton("document_export.png", "Create Purchase Delivery Note", ExecuteCreateDeliveryNote);
        ToolBar.PlaceControlAfter(btnPost, btnCreateDeliveryNote);
        return true;
    }

    /// <summary>
    /// Enables the transformation when the selected order has outstanding quantities.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        btnCreateDeliveryNote.IsEnabled = FormState == DataFormState.Edit && IsEditableForm &&
            Module is PurchaseOrderDataModule { CanCreateDeliveryNote: true };
    }

    /// <summary>
    /// Gets the caption of the purchase order posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Purchase Order";
}
