namespace MiniErp.Desktop;

/// <summary>
/// Displays invoices and creates corrections from their posted quantities.
/// </summary>
public sealed class SalesInvoiceForm : DocumentDataForm
{
    Button btnCreateReceipt;
    Button btnCreateCreditNote;
    Button btnCreateCancellation;

    /// <summary>
    /// Opens a receipt draft for the open amount of the current invoice.
    /// </summary>
    async Task ExecuteCreateReceipt()
    {
        if (Module is SalesInvoiceDataModule { CanCreateCustomerReceipt: true } Invoice)
        {
            await OpenTransformedDocument("CustomerReceipt", "Customer Receipt", Invoice.CreateCustomerReceipt);
        }
    }

    /// <summary>
    /// Opens a credit note draft from the current invoice.
    /// </summary>
    async Task ExecuteCreateCreditNote()
    {
        if (Module is SalesInvoiceDataModule { CanCreateCreditNote: true } Invoice)
        {
            await OpenTransformedDocument("SalesCreditNote", "Sales Credit Note", Invoice.CreateCreditNote);
        }
    }

    /// <summary>
    /// Opens a cancellation draft from the current invoice.
    /// </summary>
    async Task ExecuteCreateCancellation()
    {
        if (Module is SalesInvoiceDataModule { CanCreateCancellation: true } Invoice)
        {
            await OpenTransformedDocument("SalesCancellation", "Sales Cancellation", Invoice.CreateCancellation);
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
        btnCreateReceipt = ToolBar.AddButton("coins_add.png", "Create Customer Receipt", ExecuteCreateReceipt);
        ToolBar.PlaceControlAfter(btnPost, btnCreateReceipt);
        btnCreateCreditNote = ToolBar.AddButton("document_redirect.png", "Create Sales Credit Note", ExecuteCreateCreditNote);
        ToolBar.PlaceControlAfter(btnCreateReceipt, btnCreateCreditNote);
        btnCreateCancellation = ToolBar.AddButton("document_torn.png", "Create Sales Cancellation", ExecuteCreateCancellation);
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
        btnCreateReceipt.IsEnabled = CanTransform && Module is SalesInvoiceDataModule { CanCreateCustomerReceipt: true };
        btnCreateCreditNote.IsEnabled = CanTransform && Module is SalesInvoiceDataModule { CanCreateCreditNote: true };
        btnCreateCancellation.IsEnabled = CanTransform && Module is SalesInvoiceDataModule { CanCreateCancellation: true };
    }

    /// <summary>
    /// Gets the caption of the posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Sales Invoice";
}
