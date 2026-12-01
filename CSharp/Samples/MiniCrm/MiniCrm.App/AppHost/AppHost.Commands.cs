using MiniCrm.Lib;

namespace MiniCrm.App;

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
    /// Changes the current user password.
    /// </summary>
    static async Task ChangePassword()
    {
        AppUser User = fCommandContext.CurrentUser;
        if (User?.IsActive != true)
            return;
        ChangePasswordDialog Dialog = await ChangePasswordDialog.ShowModal(User.UserName, MainWindow);
        if (!Dialog.Result)
            return;
        try
        {
            DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
            AppUserAccounts Accounts = new(Connection);
            CrmUserSessions Sessions = new(Connection);
            string CurrentPassword = Dialog.CurrentPassword;
            string NewPassword = Dialog.NewPassword;
            await Task.Run(() =>
            {
                Accounts.ChangePassword(fCommandContext, CurrentPassword, NewPassword, Sessions.RevokeForUser);
            });
            await MessageBox.Info("Password changed.", MainWindow);
        }
        catch (Exception e)
        {
            await MessageBox.Error(e.Message, MainWindow);
        }
    }
    /// <summary>
    /// Shows the common settings dialog with the local JSON handlers.
    /// </summary>
    static async Task ShowApplicationSettingsAsync(UserContext Context)
    {
        string Text = MiniCrmSettings.LoadJson(Context, IncludeLocalSettings: true);
        await ConfigDialog.ShowJsonModal(Text, Changes =>
        {
            MiniCrmSettings.SaveJson(Changes, Context, IncludeLocalSettings: true);
            MainWindow.SetThemeSelection(Ui.GetConfiguredTheme(Context));
            return Task.CompletedTask;
        }, MainWindow);
    }
    /// <summary>
    /// Registers toolbar and sidebar commands for the signed-in session.
    /// </summary>
    static void RegisterCommands()
    {
        CommandDef cmdAppFolder = fCommands.Register("ShowAppFolder", "Show App Folder", "folder.png", CommandPlace.TreeView | CommandPlace.ToolBar, () =>
        {
            MainWindow.ShowAppFolder();
        });
        CommandDef cmdApplicationSettings = fCommands.Register("Application Settings", "Application Settings", "setting_tools.png", CommandPlace.TreeView | CommandPlace.ToolBar, ShowApplicationSettingsAsync);
        CommandDef cmdChangePassword = new()
        {
            Name = "Change Password", TitleKey = "Change Password", ImageFileName = "change_password.png",
            PlaceIn = CommandPlace.TreeView, IsAsync = true,
        };
        fCommands.Register(new Command(cmdChangePassword)
        {
            CanExecuteFunc = (_, Context) => Context?.CurrentUser?.IsActive == true,
            ExecuteAsyncFunc = async (_, Context) =>
            {
                await ChangePassword();
                return null;
            },
        });
        CommandDef Resources = new()
        {
            Name = "ResourceStrings", TitleKey = "String Resources", ImageFileName = "language.png",
            PlaceIn = CommandPlace.TreeView, IsSync = true, SecurityLevel = UserLevel.Admin,
        };
        fCommands.Register(new Command(Resources)
        {
            ExecuteFunc = (_, Context) =>
            {
                FormContext Form = FormContext.Create(typeof(ResourceTranslationsForm), FormDisplayMode.TabItem,
                    Caller: MainWindow, Tag: DbConfig.DefaultConnectionName);
                Form.Title = Resources.Title;
                Form.UserContext = Context;
                return ContentHandler.ShowAppForm(Form);
            },
        });
        CommandDef cmdConnectionInfo = fCommands.Register("ConnectionInfo", "Connection Info", "database_edit.png",
            CommandPlace.TreeView, async Context => { await ShowDbConnectionEditDialog(); }, SecurityLevel: UserLevel.Admin);
        CommandDef cmdToggleLog = fCommands.Register("ToggleLog", "Toggle Log", "file_extension_log.png", CommandPlace.ToolBar, () => MainWindow.ToggleLog());
        CommandDef cmdClearLog = fCommands.Register("ClearLog", "Clear Log", "draw_eraser.png", CommandPlace.ToolBar, LogBox.Clear);
        CommandDef cmdToggleSidebar = fCommands.Register("ToggleLeftSidebar", "Toggle Left Sidebar", "layout_sidebar.png", CommandPlace.ToolBar, () => MainWindow.ToggleLeftSidebar());
        CommandDef cmdToggleLogSqlStatements = new()
        {
            Name = "Log Sql", TitleKey = "Log Sql", ImageFileName = "file_extension_log.png",
            PlaceIn = CommandPlace.ToolBar, IsSync = true, IsToggle = true, SecurityLevel = UserLevel.Admin,
        };
        fCommands.Register(new Command(cmdToggleLogSqlStatements)
        {
            ExecuteFunc = (_, _) =>
            {
                Db.Settings.LogSqlStatements = !Db.Settings.LogSqlStatements;
                string State = Db.Settings.LogSqlStatements ? "ON" : "OFF";
                LogBox.AppendLine($"SQL Statements Logging is now: {State}.");
                return null;
            },
        });
        CommandDef cmdExit = fCommands.Register("Exit", "Exit", "door_out.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.Close(); });

        CommandDef cmdGeneral = fCommands.CreateGroup("General", "General", CommandPlace.TreeView, fCommandContext,
            cmdAppFolder, cmdApplicationSettings, cmdChangePassword, cmdExit);

        List<CommandDef> SystemCommands = [Resources];
        List<CommandDef> SetupCommands = [cmdConnectionInfo];
        List<CommandDef> CrmCommands = [];

        foreach (FormDef Form in fSessionRegistry.Forms)
        {
            CommandDef Definition = fCommands.RegisterDataFormCommand(Form, Form.TitleKey, "book_open.png", CommandPlace.TreeView, ShowForm);
            if (Form.Group == "System")
                SystemCommands.Add(Definition);
            else if (Form.Group == "Setup")
                SetupCommands.Add(Definition);
            else
                CrmCommands.Add(Definition);
        }

        fMenuCommands =
        [
            cmdGeneral,
            fCommands.CreateGroup("System", "System", CommandPlace.TreeView, fCommandContext, SystemCommands.ToArray()),
            fCommands.CreateGroup("Setup", "Setup", CommandPlace.TreeView, fCommandContext, SetupCommands.ToArray()),
            fCommands.CreateGroup("CRM", "CRM", CommandPlace.TreeView, fCommandContext, CrmCommands.ToArray()),
        ];
        List<CommandDef> ToolBarDefinitions = [cmdAppFolder, cmdApplicationSettings, cmdToggleLog, cmdClearLog, cmdToggleSidebar];
        if (fCommands.CanAccess(cmdToggleLogSqlStatements.Name, fCommandContext.CurrentUser))
            ToolBarDefinitions.Add(cmdToggleLogSqlStatements);
        ToolBarDefinitions.Add(cmdExit);
        ToolBarCommands = ToolBarDefinitions.ToArray();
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
