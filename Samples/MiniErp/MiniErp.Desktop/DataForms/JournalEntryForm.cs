namespace MiniErp.Desktop;

/// <summary>
/// Edits manual journal entries and displays posted entries.
/// </summary>
public sealed class JournalEntryForm : DocumentDataForm
{
    /// <summary>
    /// Displays trade type names alongside document statuses.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        ShowListEnum<TradeType>("TradeType");
    }

    /// <summary>
    /// Gets the title of the journal posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Journal Entry";
}
