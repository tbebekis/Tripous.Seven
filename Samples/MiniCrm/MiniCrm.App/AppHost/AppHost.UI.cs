namespace MiniCrm.App;

/// <summary>
/// Contains application UI helpers.
/// </summary>
static public partial class AppHost
{
    // ● static public
    /// <summary>
    /// Shows sidebar pages.
    /// </summary>
    static public void ShowSideBarPages()
    {
        SideBarHandler.ShowAppForm(CommandTreeViewForm.CreateFormContext(fMenuCommands, CanExecute, ExecuteAsync));
    }
    /// <summary>
    /// Connects the toolbar theme selector to the signed-in user's preferences.
    /// </summary>
    static public void InitializeThemeSelector(ComboBox Selector)
        => Ui.InitializeConfiguredThemeSelector(Selector, fCommandContext);
}
