namespace MiniErp.Desktop;

/// <summary>
/// Edits payment drafts and displays posted supplier payments.
/// </summary>
public sealed class SupplierPaymentForm : DocumentDataForm
{
    Button btnCreateCancellation;

    /// <summary>
    /// Opens a cancellation draft for the posted payment.
    /// </summary>
    async Task ExecuteCreateCancellation()
    {
        if (Module is PaymentDataModule { CanCreateCancellation: true } Receipt)
        {
            await OpenTransformedDocument("SupplierPaymentCancellation", "Supplier Payment Cancellation", Receipt.CreateCancellation);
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
        btnCreateCancellation = ToolBar.AddButton("document_torn.png", "Create Supplier Payment Cancellation", ExecuteCreateCancellation);
        ToolBar.PlaceControlAfter(btnPost, btnCreateCancellation);
        return true;
    }

    /// <summary>
    /// Enables cancellation while the selected payment can still be reversed.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        btnCreateCancellation.IsEnabled = FormState == DataFormState.Edit && IsEditableForm &&
            Module is PaymentDataModule { CanCreateCancellation: true };
    }

    /// <summary>
    /// Gets the caption of the payment posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Supplier Payment";
}
