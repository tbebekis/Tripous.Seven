namespace MiniErp.Desktop;

/// <summary>
/// Edits stock transactions and creates cancellations from posted entries.
/// </summary>
public sealed class StockTradeForm : DocumentDataForm
{
    Button btnCreateCancellation;

    /// <summary>
    /// Displays the operation names in the document list.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        ShowListEnum<StockTradeOperation>("Operation");
    }

    /// <summary>
    /// Opens a cancellation draft from the current stock transaction.
    /// </summary>
    async Task ExecuteCreateCancellation()
    {
        if (Module is StockTradeDataModule { CanCreateCancellation: true } StockTrade)
        {
            await OpenTransformedDocument("StockTrade", "Stock Transaction Cancellation", StockTrade.CreateCancellation);
        }
    }

    /// <summary>
    /// Adds the cancellation command after Post.
    /// </summary>
    protected override bool CreateToolBar()
    {
        if (!base.CreateToolBar())
        {
            return false;
        }
        btnCreateCancellation = ToolBar.AddButton("document_torn.png", "Create Stock Transaction Cancellation", ExecuteCreateCancellation);
        ToolBar.PlaceControlAfter(btnPost, btnCreateCancellation);
        return true;
    }

    /// <summary>
    /// Enables cancellation while the selected stock transaction can be reversed.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        btnCreateCancellation.IsEnabled = FormState == DataFormState.Edit && IsEditableForm &&
            Module is StockTradeDataModule { CanCreateCancellation: true };
    }

    /// <summary>
    /// Gets the caption of the stock transaction posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Stock Transaction";
}
