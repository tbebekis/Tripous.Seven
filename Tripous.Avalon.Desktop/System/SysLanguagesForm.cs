namespace Tripous.Avalon.Desktop;

/// <summary>
/// Maintains system languages and applies the item field edit rules.
/// </summary>
public sealed class SysLanguagesForm : DataForm
{
    // ● protected
    /// <summary>
    /// Reapplies field edit rules after switching between insert and edit.
    /// </summary>
    protected override void FormStateChanged()
    {
        base.FormStateChanged();
        if (FormState is DataFormState.Insert or DataFormState.Edit)
        {
            ItemPage?.SetReadOnly(IsReadOnlyForm);
        }
    }
}
