namespace MiniErp.App;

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
            string CurrentPassword = Dialog.CurrentPassword;
            string NewPassword = Dialog.NewPassword;
            await Task.Run(() =>
            {
                Accounts.ChangePassword(fCommandContext, CurrentPassword, NewPassword);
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
        string Text = AppSettings.LoadJson(Context);
        await ConfigDialog.ShowJsonModal(Text, Changes =>
        {
            AppSettings.SaveJson(Changes, Context);
            MainWindow.SetThemeSelection(Ui.GetConfiguredTheme(Context));
            return Task.CompletedTask;
        }, MainWindow);
    }
    /// <summary>
    /// Registers toolbar and sidebar commands for the signed-in session.
    /// </summary>
    static void RegisterCommands()
    {
        DefList<CommandDef> Definitions = MiniErpCommands.Create(Desktop: true);
        CommandDef About = fCommands.Register("About", "About", "emotion_question.png", CommandPlace.ToolBar,
            _ => TripousAboutDialog.ShowAsync(MainWindow, "Mini ERP", "Explore sales, purchases, inventory and accounting workflows."));
        About.Group = "General";
        Definitions.InsertBefore("Logout", About);
        fCommands.Register(Definitions.Get("ShowAppFolder"), () => MainWindow.ShowAppFolder());
        fCommands.Register(Definitions.Get("ApplicationSettings"), ShowApplicationSettingsAsync);
        CommandDef cmdChangePassword = Definitions.Get("ChangePassword");
        fCommands.Register(new Command(cmdChangePassword)
        {
            CanExecuteFunc = (_, Context) => Context?.CurrentUser?.IsActive == true,
            ExecuteAsyncFunc = async (_, Context) =>
            {
                await ChangePassword();
                return null;
            },
        });
        CommandDef Resources = Definitions.Get("StringResources");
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
        fCommands.Register(Definitions.Get("ConnectionInfo"), _ => ShowConnectionInfo());
        fCommands.Register(Definitions.Get("ToggleLog"), () => MainWindow.ToggleLog());
        fCommands.Register(Definitions.Get("ClearLog"), LogBox.Clear);
        fCommands.Register(Definitions.Get("ToggleCommands"), () => MainWindow.ToggleLeftSidebar());
        fCommands.Register(Definitions.Get("LogSql"), _ =>
        {
            Db.Settings.LogSqlStatements = !Db.Settings.LogSqlStatements;
            string State = Db.Settings.LogSqlStatements ? "ON" : "OFF";
            LogBox.AppendLine($"SQL Statements Logging is now: {State}.");
            return Task.CompletedTask;
        });
        fCommands.Register(Definitions.Get("Logout"), () => MainWindow.Close());

        TypeStore.Register(typeof(MiniErp.Desktop.SelectViewForm));
        TypeStore.Register(typeof(MiniErp.Desktop.AppDashboardForm));
        Func<Task<IReadOnlyList<DataTable>>> LoadDashboard = () => Task.Run(() => new AppDashboard().Load());
        CommandDef Dashboard = fCommands.Register("Dashboard", "Dashboard", "book_open.png",
            CommandPlace.TreeView, Context => ShowQueryTab("Dashboard", "Dashboard", typeof(MiniErp.Desktop.AppDashboardForm), LoadDashboard, Context));
        Dashboard.Group = "General";
        Definitions.Add(Dashboard);
        foreach (SelectViewDef View in DataRegistry.SelectViews)
        {
            CommandDef Definition = fCommands.Register(View.Name, View.TitleKey, "book_open.png",
                CommandPlace.TreeView, Context =>
                {
                    Func<JsonSelectFilters, Task<DataTable>> Load = Values =>
                        Task.Run(() => DataRegistry.CreateSelectView(View.Name, Context).ExecuteFiltered(Values));
                    return ShowQueryTab(View.Name, View.Title, typeof(MiniErp.Desktop.SelectViewForm), (View, Load), Context);
                }, SecurityLevel: View.SecurityLevel);
            Definition.Group = "Views";
            Definitions.Add(Definition);
        }

        foreach (FormDef Form in fSessionRegistry.Forms)
        {
            CommandDef Definition = fCommands.RegisterDataFormCommand(Form, Form.TitleKey, "book_open.png", CommandPlace.TreeView, ShowForm);
            Definition.Group = Form.Group;
            Definitions.Add(Definition);
        }

        CommandDef[] Available = Definitions.Where(Definition => fCommands.CanAccess(Definition.Name, fCommandContext.CurrentUser)).ToArray();
        fMenuCommands = Available.Where(Definition => Definition.PlaceIn.HasFlag(CommandPlace.TreeView))
            .GroupBy(Definition => Definition.Group, StringComparer.OrdinalIgnoreCase)
            .OrderBy(Group => Group.Key?.ToUpperInvariant() switch
            {
                "GENERAL" => 0,
                "SYSTEM" => 1,
                "SETUP" => 2,
                _ => 3,
            })
            .ThenBy(Group => Group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(Group => fCommands.CreateGroup(Group.Key, Group.Key, CommandPlace.TreeView, fCommandContext,
                Group.OrderBy(Definition => Definition.Name == "Logout" ? 0 : 1).ToArray()))
            .ToArray();
        ToolBarCommands = Available.Where(Definition => Definition.PlaceIn.HasFlag(CommandPlace.ToolBar)).ToArray();
    }
    /// <summary>
    /// Opens a standalone query or dashboard tab.
    /// </summary>
    static Task ShowQueryTab(string Name, string Title, Type FormType, object Tag, UserContext Context)
    {
        FormContext Form = FormContext.Create(Name, FormType.FullName, FormDisplayMode.TabItem, MainWindow, Tag);
        Form.Title = Title;
        Form.UserContext = Context;
        ContentHandler.ShowAppForm(Form);
        return Task.CompletedTask;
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
