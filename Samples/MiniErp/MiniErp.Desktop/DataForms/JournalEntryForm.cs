namespace MiniErp.Desktop;

/// <summary>
/// Edits manual journal entries and displays posted entries.
/// </summary>
public sealed class JournalEntryForm : DocumentDataForm
{
    /// <summary>
    /// Gets the title of the journal posting command.
    /// </summary>
    protected override string PostCommandTitle => "Post Journal Entry";
}
