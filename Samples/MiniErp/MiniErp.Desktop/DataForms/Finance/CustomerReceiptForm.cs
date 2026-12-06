namespace MiniErp.Desktop;

/// <summary>
/// Edits receipt drafts and displays posted customer receipts.
/// </summary>
public sealed class CustomerReceiptForm : DocumentDataForm
{
    Button btnCreateCancellation;

    /// <summary>
    /// Opens a cancellation draft for the posted receipt.
    /// </summary>
    async Task ExecuteCreateCancellation()
    {
        if (Module is PaymentDataModule { CanCreateCancellation: true } Receipt)
        {
            await OpenTransformedDocument("CustomerReceiptCancellation", "Customer Receipt Cancellation", Receipt.CreateCancellation);
        }
    }

    /// <summary>
    /// Places the cancellation action after Post.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnCreateCancellation = ToolBar.AddButton("document_torn.png", "Create Customer Receipt Cancellation", ExecuteCreateCancellation);
        ToolBar.PlaceControlAfter(btnPost, btnCreateCancellation);
        return true;
    }

    /// <summary>
    /// Enables cancellation while the selected receipt can still be reversed.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        btnCreateCancellation.IsEnabled = FormState == DataFormState.Edit && IsEditableForm &&
            Module is PaymentDataModule { CanCreateCancellation: true };
    }

    /// <summary>
    /// Gets the caption of the receipt posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Customer Receipt";
}
