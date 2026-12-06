namespace MiniErp.Desktop;

/// <summary>
/// Edits drafts and displays posted sales orders.
/// </summary>
public sealed class SalesOrderForm : DocumentDataForm
{
    Button btnCreateDeliveryNote;

    /// <summary>
    /// Opens a delivery note draft copied from the current sales order.
    /// </summary>
    async Task ExecuteCreateDeliveryNote()
    {
        if (Module is SalesOrderDataModule { CanCreateDeliveryNote: true } Order)
        {
            await OpenTransformedDocument("SalesDeliveryNote", "Sales Delivery Note", Order.CreateDeliveryNote);
        }
    }

    /// <summary>
    /// Adds the command that converts posted sales orders to delivery notes.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnCreateDeliveryNote = ToolBar.AddButton("document_export.png", "Create Sales Delivery Note", ExecuteCreateDeliveryNote);
        ToolBar.PlaceControlAfter(btnPost, btnCreateDeliveryNote);
        return true;
    }

    /// <summary>
    /// Enables delivery only for a posted order with remaining quantities.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        btnCreateDeliveryNote.IsEnabled = FormState == DataFormState.Edit && IsEditableForm &&
            Module is SalesOrderDataModule { CanCreateDeliveryNote: true };
    }

    /// <summary>
    /// Gets the caption of the sales order posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Sales Order";
}
