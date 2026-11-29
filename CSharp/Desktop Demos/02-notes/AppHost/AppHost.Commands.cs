namespace Notes;

/// <summary>
/// Registers application commands.
/// </summary>
static public partial class AppHost
{
    // ● private fields
    static readonly CommandRegistry fCommands = new();
    static UserContext fCommandContext = new(null);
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
    /// Shows the Notes form in a modal dialog.
    /// </summary>
    static async Task<object> ShowNotesModal()
    {
        await DataFormContext.ShowFormModal("Note", Caller: MainWindow);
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
        CommandDef cmdNotes = fCommands.Register("Notes", "Notes", "book_open.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => ContentHandler.ShowDataForm("Note"));
        CommandDef cmdNotesModal = fCommands.Register("Notes Modal", "Notes Modal", "application_go.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ShowNotesModal(); });
        CommandDef cmdAppFolder = fCommands.Register("ShowAppFolder", "ShowAppFolder", "folder.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { ShowAppFolder(); });
        CommandDef cmdToggleLog = fCommands.Register("ToggleLog", "ToggleLog", "file_extension_log.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.ToggleLog(); });
        CommandDef cmdClearLog = fCommands.Register("ClearLog", "ClearLog", "draw_eraser.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { LogBox.Clear(); });
        CommandDef cmdExit = fCommands.Register("Exit", "Exit", "door_out.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.Close(); });

        CommandDef cmdGeneral = fCommands.CreateGroup("General", "General", CommandPlace.TreeView, fCommandContext, cmdAppFolder, cmdToggleLog, cmdClearLog, cmdExit);

        List<CommandDef> Modules = new();
        foreach (FormDef FormDef in DesktopRegistry.Forms)
        {
            CommandDef Definition = fCommands.RegisterDataFormCommand(FormDef, FormDef.TitleKey, "book_open.png", CommandPlace.TreeView, ShowForm);
            Modules.Add(Definition);
        }

        CommandDef cmdModules = fCommands.CreateGroup("Modules", "Modules", CommandPlace.TreeView, fCommandContext, Modules.ToArray());
        fMenuCommands = [cmdGeneral, cmdModules];
        ToolBarCommands = [cmdNotes, cmdNotesModal, cmdAppFolder, cmdToggleLog, cmdClearLog, cmdExit];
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
