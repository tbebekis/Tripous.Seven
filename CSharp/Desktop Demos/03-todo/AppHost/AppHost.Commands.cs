namespace ToDo;

/// <summary>
/// Registers application commands.
/// </summary>
static public partial class AppHost
{
    // ● private fields
    static readonly CommandRegistry fCommands = new();
    // These local samples have no user accounts. The operator can edit this app profile.
    static readonly UserContext fCommandContext = new(new AppUser { UserLevel = UserLevel.Admin });
    static CommandDef[] fMenuCommands;

    // ● private
    /// <summary>
    /// Shows a registered data form in the content area.
    /// </summary>
    /// <param name="Cmd">The command.</param>
    /// <returns>The shown form.</returns>
    static object ShowForm(Command Cmd, UserContext Context)
    {
        return ContentHandler.ShowDataForm(Cmd.Definition.Form);
    }
    /// <summary>
    /// Shows the ToDo form in a modal dialog.
    /// </summary>
    static async Task<object> ShowToDoModal()
    {
        await DataFormContext.ShowFormModal("TodoTask", Caller: MainWindow);
        return null;
    }
    /// <summary>
    /// Opens the application folder.
    /// </summary>
    static void ShowAppFolder()
    {
        Directory.CreateDirectory(SysConfig.AppFolderPath);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SysConfig.AppFolderPath) { UseShellExecute = true });
    }
    /// <summary>
    /// Registers toolbar commands.
    /// </summary>
    static void RegisterCommands()
    {
        CommandDef cmdToDo = fCommands.Register("ToDo", "ToDo", "book_open.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => ContentHandler.ShowDataForm("TodoTask"));
        CommandDef cmdToDoModal = fCommands.Register("ToDo Modal", "ToDo Modal", "application_go.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ShowToDoModal(); });
        CommandDef cmdAppFolder = fCommands.Register("ShowAppFolder", "ShowAppFolder", "folder.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { ShowAppFolder(); });
        CommandDef cmdApplicationSettings = fCommands.Register("Application Settings", "Application Settings", "setting_tools.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ConfigDialog.ShowModal(Context, MainWindow); });
        CommandDef cmdConnectionInfo = fCommands.Register("ConnectionInfo", "ConnectionInfo", "database_edit.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ShowDbConnectionEditDialog(Db.GetDefaultConnectionInfo()); });
        CommandDef cmdToggleLog = fCommands.Register("ToggleLog", "ToggleLog", "file_extension_log.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.ToggleLog(); });
        CommandDef cmdClearLog = fCommands.Register("ClearLog", "ClearLog", "draw_eraser.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { LogBox.Clear(); });
        CommandDef cmdToggleLogSqlStatements = fCommands.Register("Log Sql", "Log Sql", "file_extension_log.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.ToggleLogSqlStatements(); });
        cmdToggleLogSqlStatements.IsToggle = true;
        CommandDef cmdExit = fCommands.Register("Exit", "Exit", "door_out.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.Close(); });

        CommandDef cmdGeneral = fCommands.CreateGroup("General", "General", CommandPlace.TreeView, fCommandContext, cmdAppFolder, cmdApplicationSettings, cmdConnectionInfo, cmdToggleLog, cmdClearLog, cmdToggleLogSqlStatements, cmdExit);

        List<CommandDef> Modules = new();
        foreach (FormDef FormDef in DesktopRegistry.Forms)
        {
            CommandDef Definition = fCommands.RegisterDataFormCommand(FormDef, FormDef.TitleKey, "book_open.png", CommandPlace.TreeView, ShowForm);
            Modules.Add(Definition);
        }

        CommandDef cmdModules = fCommands.CreateGroup("Modules", "Modules", CommandPlace.TreeView, fCommandContext, Modules.ToArray());
        fMenuCommands = [cmdGeneral, cmdModules];
        ToolBarCommands = [cmdToDo, cmdToDoModal, cmdAppFolder, cmdApplicationSettings, cmdConnectionInfo, cmdToggleLog, cmdClearLog, cmdToggleLogSqlStatements, cmdExit];
    }
    /// <summary>
    /// Checks whether the current session can execute a registered command.
    /// </summary>
    static public bool CanExecute(string Name) => fCommands.CanExecute(Name, fCommandContext);
    /// <summary>
    /// Executes a registered command for the current session.
    /// </summary>
    static public Task ExecuteAsync(string Name) => fCommands.ExecuteAsync(Name, fCommandContext);

    // ● properties
    /// <summary>
    /// Gets the commands shown in the main window toolbar.
    /// </summary>
    static public CommandDef[] ToolBarCommands { get; private set; }
}
