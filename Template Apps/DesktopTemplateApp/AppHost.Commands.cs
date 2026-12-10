namespace DesktopTemplateApp;

static public partial class AppHost
{
    // ● private
    /// <summary>
    /// Registers commands specific to the application.
    /// </summary>
    static void RegisterApplicationCommands()
    {
        // Register application commands and place their definitions in the desired sidebar or toolbar groups.
    }

    // ● static public
    /// <summary>
    /// Registers the commands chosen by this application and builds their presentation groups.
    /// </summary>
    static public void RegisterCommands()
    {
        // General
        CommandDef About = fCommands.Register("Shell.About", "About", "information.png", CommandPlace.ToolBar,
            _ => new AboutDialog().ShowDialog(fMainWindow));
        CommandDef Exit = fCommands.Register("Shell.Exit", "Exit", "door_out.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => fMainWindow.Close());

        // Configuration
        CommandDef Config = fCommands.Register("Config", "Config", "setting_tools.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context =>
        {
            await ConfigDialog.ShowModal(Context, fMainWindow);
            ApplyUserSettings();
        }, UserLevel.Admin);

        fSidebarGroups =
        [
            fCommands.CreateGroup("Shell.General", "General", CommandPlace.TreeView, fUserContext, Exit),
        ];

        // ToolBar
        fToolbarCommands =
        [
            Config,
            fCommands.Register("Shell.ClearLog", "Clear Log", "bin.png", CommandPlace.ToolBar, LogBox.Clear),
            fCommands.Register("Shell.ToggleLog", "Show/Hide Log", "error_log.png", CommandPlace.ToolBar, () => fMainWindow.ToggleLog()),
            fCommands.Register("Shell.ToggleSidebar", "Show/Hide Sidebar", "layout_sidebar.png", CommandPlace.ToolBar, () => fMainWindow.ToggleSidebar()),
            About,
            Exit,
        ];
        fCommands.Register("Shell.Themes", "Themes", null, CommandPlace.ToolBar, () =>
        {
            if (cboTheme.SelectedItem is string ThemeName)
                Ui.SaveConfiguredTheme(ThemeName, fUserContext);
        });
        RegisterApplicationCommands();
    }
    /// <summary>
    /// Checks command availability for the current session.
    /// </summary>
    static public bool CanExecute(string Name) => fCommands.CanExecute(Name, fUserContext);
    /// <summary>
    /// Executes a synchronous command for the current session.
    /// </summary>
    static public object Execute(string Name) => fCommands.Execute(Name, fUserContext);
    /// <summary>
    /// Executes a command using its async handler or its synchronous fallback.
    /// </summary>
    static public Task<object> ExecuteAsync(string Name) => fCommands.ExecuteAsync(Name, fUserContext);
}
