namespace MiniErp.Desktop;

/// <summary>
/// Edits and displays supplier payment cancellations.
/// </summary>
public sealed class SupplierPaymentCancellationForm : DocumentDataForm
{
    /// <summary>
    /// Prevents adding settlement lines to a cancellation.
    /// </summary>
    public override bool CanExecuteGridCommand(GridCommandContext Context)
    {
        return !(Context?.Command?.ActionType == GridActionType.Add && Context.Table?.TableName == "PaymentSettlement")
            && base.CanExecuteGridCommand(Context);
    }

    /// <summary>
    /// Gets the caption of the cancellation posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Supplier Payment Cancellation";
}
