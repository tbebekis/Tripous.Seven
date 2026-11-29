using MiniCrm.Data;

namespace MiniCrm;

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
    /// Opens the application folder.
    /// </summary>
    static void ShowAppFolder()
    {
        Directory.CreateDirectory(SysConfig.AppFolderPath);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SysConfig.AppFolderPath) { UseShellExecute = true });
    }
    /// <summary>
    /// Changes the current user password.
    /// </summary>
    static async Task ChangePassword()
    {
        AppUser User = fCommandContext.CurrentUser;
        if (User == null)
            return;
        ChangePasswordDialog Dialog = await ChangePasswordDialog.ShowModal(User.UserName, MainWindow);
        if (!Dialog.Result)
            return;
        try
        {
            AppUserAccounts Accounts = new(Db.GetDefaultConnectionInfo());
            if (Accounts.Authenticate(User.UserName, Dialog.CurrentPassword) == null)
                throw new InvalidOperationException("The current password is incorrect.");
            string Salt = Sec.CreateSalt();
            string Hash = Sec.HashPassword(Dialog.NewPassword, Salt, 600_000);
            SqlParams Params = new SqlParams().Add("Id", User.Id).Add("Hash", Hash).Add("Salt", Salt);
            Store.ExecSql($"update {DbConfig.SysAppUserTableName} set Password = :Hash, Salt = :Salt where Id = :Id", Params);
            await MessageBox.Info("Password changed.", MainWindow);
        }
        catch (Exception e)
        {
            await MessageBox.Error(e.Message, MainWindow);
        }
    }
    /// <summary>
    /// Registers toolbar commands.
    /// </summary>
    static void RegisterCommands()
    {
        CommandDef cmdCustomers = fCommands.Register("Customers", "Customers", "book_open.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => ShowForm(fCommands.Get("Customer"), fCommandContext));
        CommandDef cmdCustomerModal = fCommands.Register("Customer Modal", "Customer Modal", "application_go.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ShowCustomerModal(); });
        CommandDef cmdAppFolder = fCommands.Register("ShowAppFolder", "ShowAppFolder", "folder.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { ShowAppFolder(); });
        CommandDef cmdApplicationSettings = fCommands.Register("Application Settings", "Application Settings", "setting_tools.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ConfigDialog.ShowModal(Context, MainWindow); });
        CommandDef cmdChangePassword = fCommands.Register("Change Password", "Change Password", "change_password.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ChangePassword(); });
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
        CommandDef cmdConnectionInfo = fCommands.Register("ConnectionInfo", "ConnectionInfo", "database_edit.png", CommandPlace.TreeView | CommandPlace.ToolBar, async Context => { await ShowDbConnectionEditDialog(); });
        CommandDef cmdToggleLog = fCommands.Register("ToggleLog", "ToggleLog", "file_extension_log.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.ToggleLog(); });
        CommandDef cmdClearLog = fCommands.Register("ClearLog", "ClearLog", "draw_eraser.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { LogBox.Clear(); });
        CommandDef cmdToggleLogSqlStatements = fCommands.Register("Log Sql", "Log Sql", "file_extension_log.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.ToggleLogSqlStatements(); });
        cmdToggleLogSqlStatements.IsToggle = true;
        CommandDef cmdExit = fCommands.Register("Exit", "Exit", "door_out.png", CommandPlace.TreeView | CommandPlace.ToolBar, () => { MainWindow.Close(); });

        CommandDef cmdGeneral = fCommands.CreateGroup("General", "General", CommandPlace.TreeView, fCommandContext,
            cmdAppFolder, cmdChangePassword, cmdConnectionInfo, cmdToggleLog, cmdClearLog, cmdToggleLogSqlStatements, cmdExit);

        List<CommandDef> SystemCommands = [Resources];
        List<CommandDef> SetupCommands = [cmdApplicationSettings];
        List<CommandDef> CrmCommands = [];

        foreach (FormDef Form in DesktopRegistry.Forms)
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
        ToolBarCommands = [cmdCustomers, cmdCustomerModal, cmdAppFolder, cmdApplicationSettings, cmdChangePassword, cmdConnectionInfo, cmdToggleLog, cmdClearLog, cmdToggleLogSqlStatements, cmdExit];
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
