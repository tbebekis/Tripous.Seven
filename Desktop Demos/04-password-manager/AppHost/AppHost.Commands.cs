using Avalonia.Input.Platform;

namespace PasswordManager;

/// <summary>
/// Registers application commands.
/// </summary>
static public partial class AppHost
{
    // ● private fields
    static readonly CommandRegistry fCommands = new();
    static readonly UserContext fCommandContext = new(null);
    static CommandDef[] fMenuCommands;

    // ● private
    /// <summary>
    /// Shows a registered data form in the content area.
    /// </summary>
    static object ShowForm(Command Cmd, UserContext Context)
    {
        return ContentHandler.ShowDataForm(Cmd.Definition.Form);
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
    /// Exports encrypted credential rows.
    /// </summary>
    static async Task<object> ExportCredentials()
    {
        try
        {
            string FilePath = CredentialTransferService.Export(Store);
            await MessageBox.Info($"Encrypted credentials exported to:{Environment.NewLine}{FilePath}", MainWindow);
        }
        catch (Exception e)
        {
            await MessageBox.Error(e.Message, MainWindow);
        }
        return null;
    }
    /// <summary>
    /// Imports encrypted credential rows.
    /// </summary>
    static async Task<object> ImportCredentials()
    {
        try
        {
            bool Flag = await MessageBox.YesNo("Import replaces all current credentials. Continue?", MainWindow);
            if (!Flag)
                return null;
            int Count = CredentialTransferService.Import(Store);
            await MessageBox.Info($"Encrypted credentials imported: {Count}", MainWindow);
        }
        catch (Exception e)
        {
            await MessageBox.Error(e.Message, MainWindow);
        }
        return null;
    }
    /// <summary>
    /// Generates a password and copies it to the clipboard when possible.
    /// </summary>
    static async Task<object> GeneratePassword()
    {
        string Password = VaultService.GeneratePassword();
        var Clipboard = TopLevel.GetTopLevel(MainWindow)?.Clipboard;
        if (Clipboard != null)
            await Clipboard.SetTextAsync(Password);
        await MessageBox.Info($"Generated password copied to clipboard:{Environment.NewLine}{Password}", MainWindow);
        return null;
    }
    /// <summary>
    /// Locks the vault and returns to the unlock dialog.
    /// </summary>
    static async Task<object> LockVault()
    {
        VaultService.Lock();
        // Restore the startup window so it can own the unlock dialog.
        AvaloniaDesktop.MainWindow = StartupMainWindow;
        StartupMainWindow.Show();
        MainWindow.CloseStartupOnClosed = false;
        MainWindow.Close();
        MainWindow = null;
        SideBarHandler = null;
        ContentHandler = null;
        Ui.MainWindow = StartupMainWindow;

        bool Flag = await UnlockVault();
        if (!Flag)
        {
            StartupMainWindow.Close();
            return null;
        }

        MainWindow = new MainWindow();
        Ui.MainWindow = MainWindow;
        AvaloniaDesktop.MainWindow = MainWindow;
        MainWindow.Show();
        StartupMainWindow.Hide();
        return null;
    }
    /// <summary>
    /// Registers toolbar commands.
    /// </summary>
    static void RegisterCommands()
    {
        CommandDef cmdCredentials = fCommands.Register("Credentials", "Credentials", "book_open.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => ContentHandler.ShowDataForm("Credential"));
        CommandDef cmdCategories = fCommands.Register("Categories", "Categories", "folder.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => ContentHandler.ShowDataForm("Category"));
        CommandDef cmdGeneratePassword = fCommands.Register("Generate Password", "Generate Password", "generate_ssl_certificate.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await GeneratePassword(); });
        CommandDef cmdExport = fCommands.Register("Export", "Export", "table_export.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ExportCredentials(); });
        CommandDef cmdImport = fCommands.Register("Import", "Import", "table_import.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ImportCredentials(); });
        CommandDef cmdAppFolder = fCommands.Register("ShowAppFolder", "ShowAppFolder", "folder.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { ShowAppFolder(); });
        CommandDef cmdApplicationSettings = fCommands.Register("Application Settings", "Application Settings", "setting_tools.png", CommandPlace.TreeView | CommandPlace.ToolBar, _ => ConfigDialog.ShowApplicationSettings(MainWindow));
        CommandDef cmdConnectionInfo = fCommands.Register("ConnectionInfo", "ConnectionInfo", "database_edit.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ShowDbConnectionEditDialog(Db.GetDefaultConnectionInfo()); });
        CommandDef cmdToggleLog = fCommands.Register("ToggleLog", "ToggleLog", "file_extension_log.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.ToggleLog(); });
        CommandDef cmdClearLog = fCommands.Register("ClearLog", "ClearLog", "draw_eraser.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { LogBox.Clear(); });
        CommandDef cmdToggleLogSqlStatements = fCommands.Register("Log Sql", "Log Sql", "file_extension_log.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.ToggleLogSqlStatements(); });
        cmdToggleLogSqlStatements.IsToggle = true;
        CommandDef cmdLock = fCommands.Register("Lock", "Lock", "lock.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await LockVault(); });
        CommandDef cmdExit = fCommands.Register("Exit", "Exit", "door_out.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.Close(); });

        CommandDef cmdGeneral = fCommands.CreateGroup("General", "General", CommandPlace.TreeView, fCommandContext, cmdAppFolder, cmdApplicationSettings, cmdConnectionInfo, cmdToggleLog, cmdClearLog, cmdToggleLogSqlStatements, cmdLock, cmdExit);
        CommandDef cmdVault = fCommands.CreateGroup("Vault", "Vault", CommandPlace.TreeView, fCommandContext, cmdCredentials, cmdCategories, cmdGeneratePassword, cmdExport, cmdImport);
        List<CommandDef> Modules = new();
        foreach (FormDef FormDef in DesktopRegistry.Forms)
        {
            CommandDef Definition = fCommands.RegisterDataFormCommand(FormDef, FormDef.TitleKey, "book_open.png", CommandPlace.TreeView, ShowForm);
            Modules.Add(Definition);
        }

        CommandDef cmdModules = fCommands.CreateGroup("Modules", "Modules", CommandPlace.TreeView, fCommandContext, Modules.ToArray());
        fMenuCommands = [cmdGeneral, cmdVault, cmdModules];
        ToolBarCommands = [cmdCredentials, cmdCategories, cmdGeneratePassword, cmdExport, cmdImport, cmdAppFolder, cmdApplicationSettings, cmdConnectionInfo, cmdToggleLog, cmdClearLog, cmdToggleLogSqlStatements, cmdLock, cmdExit];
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
