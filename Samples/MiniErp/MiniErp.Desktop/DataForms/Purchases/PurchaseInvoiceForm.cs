namespace MiniErp.Desktop;

/// <summary>
/// Displays invoices and creates corrections from their posted quantities.
/// </summary>
public sealed class PurchaseInvoiceForm : DocumentDataForm
{
    Button btnCreatePayment;
    Button btnCreateCreditNote;
    Button btnCreateCancellation;

    /// <summary>
    /// Opens a draft payment for the outstanding supplier amount.
    /// </summary>
    async Task ExecuteCreatePayment()
    {
        if (Module is PurchaseInvoiceDataModule { CanCreateSupplierPayment: true } Invoice)
        {
            await OpenTransformedDocument("SupplierPayment", "Supplier Payment", Invoice.CreateSupplierPayment);
        }
    }

    /// <summary>
    /// Opens a credit note draft from the current invoice.
    /// </summary>
    async Task ExecuteCreateCreditNote()
    {
        if (Module is PurchaseInvoiceDataModule { CanCreateCreditNote: true } Invoice)
        {
            await OpenTransformedDocument("PurchaseCreditNote", "Purchase Credit Note", Invoice.CreateCreditNote);
        }
    }

    /// <summary>
    /// Opens a cancellation draft from the current invoice.
    /// </summary>
    async Task ExecuteCreateCancellation()
    {
        if (Module is PurchaseInvoiceDataModule { CanCreateCancellation: true } Invoice)
        {
            await OpenTransformedDocument("PurchaseCancellation", "Purchase Cancellation", Invoice.CreateCancellation);
        }
    }

    /// <summary>
    /// Adds the correction commands after Post.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnCreatePayment = ToolBar.AddButton("coins_add.png", "Create Supplier Payment", ExecuteCreatePayment);
        ToolBar.PlaceControlAfter(btnPost, btnCreatePayment);
        btnCreateCreditNote = ToolBar.AddButton("document_redirect.png", "Create Purchase Credit Note", ExecuteCreateCreditNote);
        ToolBar.PlaceControlAfter(btnCreatePayment, btnCreateCreditNote);
        btnCreateCancellation = ToolBar.AddButton("document_torn.png", "Create Purchase Cancellation", ExecuteCreateCancellation);
        ToolBar.PlaceControlAfter(btnCreateCreditNote, btnCreateCancellation);
        return true;
    }

    /// <summary>
    /// Enables each correction for an eligible invoice.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        bool CanTransform = FormState == DataFormState.Edit && IsEditableForm;
        btnCreatePayment.IsEnabled = CanTransform && Module is PurchaseInvoiceDataModule { CanCreateSupplierPayment: true };
        btnCreateCreditNote.IsEnabled = CanTransform && Module is PurchaseInvoiceDataModule { CanCreateCreditNote: true };
        btnCreateCancellation.IsEnabled = CanTransform && Module is PurchaseInvoiceDataModule { CanCreateCancellation: true };
    }

    /// <summary>
    /// Gets the caption of the posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Purchase Invoice";
}
