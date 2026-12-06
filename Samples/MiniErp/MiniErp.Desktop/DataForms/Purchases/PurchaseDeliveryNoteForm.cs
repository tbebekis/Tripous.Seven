namespace MiniErp.Desktop;

/// <summary>
/// Edits delivery drafts and creates invoices and returns from posted deliveries.
/// </summary>
public sealed class PurchaseDeliveryNoteForm : DocumentDataForm
{
    Button btnCreateReturn;
    Button btnCreateInvoice;

    /// <summary>
    /// Opens a return draft from the current delivery.
    /// </summary>
    async Task ExecuteCreateReturn()
    {
        if (Module is PurchaseDeliveryNoteDataModule { CanCreateReturn: true } Delivery)
        {
            await OpenTransformedDocument("PurchaseReturn", "Purchase Return", Delivery.CreateReturn);
        }
    }

    /// <summary>
    /// Opens an invoice draft from the current delivery.
    /// </summary>
    async Task ExecuteCreateInvoice()
    {
        if (Module is PurchaseDeliveryNoteDataModule { CanCreateInvoice: true } Delivery)
        {
            await OpenTransformedDocument("PurchaseInvoice", "Purchase Invoice", Delivery.CreateInvoice);
        }
    }

    /// <summary>
    /// Adds the transformation buttons after Post.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnCreateReturn = ToolBar.AddButton("document_redirect.png", "Create Purchase Return", ExecuteCreateReturn);
        ToolBar.PlaceControlAfter(btnPost, btnCreateReturn);
        btnCreateInvoice = ToolBar.AddButton("document_export.png", "Create Purchase Invoice", ExecuteCreateInvoice);
        ToolBar.PlaceControlAfter(btnCreateReturn, btnCreateInvoice);
        return true;
    }

    /// <summary>
    /// Enables each transformation when its source quantities are still available.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        bool CanTransform = FormState == DataFormState.Edit && IsEditableForm;
        btnCreateReturn.IsEnabled = CanTransform && Module is PurchaseDeliveryNoteDataModule { CanCreateReturn: true };
        btnCreateInvoice.IsEnabled = CanTransform && Module is PurchaseDeliveryNoteDataModule { CanCreateInvoice: true };
    }

    /// <summary>
    /// Gets the caption of the delivery posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Purchase Delivery Note";
}
