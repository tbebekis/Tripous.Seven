namespace DesktopShellDemo;

static public partial class AppHost
{
    // ● private fields
    static AppFormPagerHandler fSideBarHandler;
    static AppFormPagerHandler fContentHandler;

    // ● private
    static CommandDef RegisterCommand(string Name, string Title, string ImageFileName, Func<Task> Execute, CommandPlace PlaceIn)
    {
        CommandDef Definition = new()
        {
            Name = Name,
            TitleKey = Title,
            ImageFileName = ImageFileName,
            IsAsync = true,
            PlaceIn = PlaceIn,
        };
        Commands.Register(new Command(Definition)
        {
            ExecuteAsyncFunc = async (_, _) =>
            {
                await Execute();
                return null;
            },
        });
        return Definition;
    }
    static FormContext CreateDemoContext(FormDisplayMode Mode)
    {
        FormContext Result = FormContext.Create(typeof(DemoForm), Mode, Caller: Ui.MainWindow);
        Result.Title = "Demo form";
        Result.UserContext = fUserContext;
        return Result;
    }
    static Task OpenDemoTab()
    {
        fContentHandler.ShowAppForm(CreateDemoContext(FormDisplayMode.TabItem));
        Sys.UiLog("Opened the demo form in a tab.");
        return Task.CompletedTask;
    }
    static async Task OpenDemoModal()
    {
        await AppFormDialog.ShowModal(CreateDemoContext(FormDisplayMode.Dialog));
        Sys.UiLog("Closed the modal demo form.");
    }

    static CommandDef RegisterAction(string Name, string Title, string Icon, Action Execute, CommandPlace PlaceIn)
        => RegisterCommand(Name, Title, Icon, () =>
        {
            Execute();
            return Task.CompletedTask;
        }, PlaceIn);
    static void AddAllowedCommands(CommandDef Group, params CommandDef[] Definitions)
    {
        foreach (CommandDef Definition in Definitions)
        {
            if (Commands.CanAccess(Definition.Name, fUserContext.CurrentUser))
                Group.Children.Add(Definition);
        }
    }

    // ● static public
    /// <summary>
    /// Places application and standard system commands in the configured sidebar and toolbars.
    /// </summary>
    static public void InitializeUi(MainWindow Shell, AppFormPagerHandler SideBarHandler, AppFormPagerHandler ContentHandler,
        ToolBar Bar, ToolBar Themes)
    {
        fSideBarHandler = SideBarHandler;
        fContentHandler = ContentHandler;

        CommandDef About = RegisterCommand("Demo.About", "About", "information.png",
            () => new AboutDialog().ShowDialog(Shell), CommandPlace.TreeView | CommandPlace.ToolBar);
        CommandDef Exit = RegisterAction("Demo.Exit", "Exit", "door_out.png", Shell.Close, CommandPlace.TreeView);
        CommandDef OpenTab = RegisterCommand("Demo.OpenTab", "Open Tab", "application_view_columns.png", OpenDemoTab, CommandPlace.TreeView);
        CommandDef OpenModal = RegisterCommand("Demo.OpenModal", "Open Modal", "open_folder.png", OpenDemoModal, CommandPlace.TreeView);

        CommandDef General = new() { Name = "Demo.General", TitleKey = "General", PlaceIn = CommandPlace.TreeView };
        AddAllowedCommands(General, About, Exit);

        string ConnectionName = DbConfig.DefaultConnectionName;
        CommandDef System = new() { Name = "Demo.System", TitleKey = "System", PlaceIn = CommandPlace.TreeView };
        AddAllowedCommands(System,
            SystemCommands.RegisterTable("SysAppUsers", "AppUsers", "table.png", ContentHandler),
            SystemCommands.RegisterTable("SysLang", "Languages", "table.png", ContentHandler),
            SystemCommands.RegisterResourceStrings(ConnectionName, ContentHandler),
            SystemCommands.RegisterTable("SysCompany", "Company", "table.png", ContentHandler),
            SystemCommands.RegisterTable("SysLog", "Log", "table.png", ContentHandler));

        CommandDef Setup = new() { Name = "Demo.Setup", TitleKey = "Setup", PlaceIn = CommandPlace.TreeView };
        AddAllowedCommands(Setup,
            SystemCommands.RegisterTable("SysConfig", "SYS_CONFIG", "table.png", ContentHandler),
            SystemCommands.RegisterTable("SysNumberSeries", "SYS_NUMBER_SERIES", "table.png", ContentHandler));

        CommandDef Demo = new() { Name = "Demo.Forms", TitleKey = "Demo", PlaceIn = CommandPlace.TreeView };
        AddAllowedCommands(Demo, OpenTab, OpenModal);
        CommandDef[] Groups = [General, System, Setup, Demo];
        fSideBarHandler.ShowAppForm(CommandTreeViewForm.CreateFormContext(Groups.Where(Group => Group.Children.Count > 0), fUserContext));

        CommandDef Configure = SystemCommands.RegisterConfig(ApplyUserSettings);
        if (Commands.CanAccess(Configure.Name, fUserContext.CurrentUser))
            Bar.Add(Configure, fUserContext);
        Bar.Add(RegisterAction("Demo.ClearLog", "Clear Log", "bin.png", LogBox.Clear, CommandPlace.ToolBar), fUserContext);
        Bar.Add(RegisterAction("Demo.ToggleLog", "Show/Hide Log", "error_log.png", Shell.ToggleLog, CommandPlace.ToolBar), fUserContext);
        Bar.Add(RegisterAction("Demo.ToggleSidebar", "Show/Hide Sidebar", "layout_sidebar.png", Shell.ToggleSidebar, CommandPlace.ToolBar), fUserContext);
        Bar.Add(About, fUserContext);

        Ui.SupportedThemes = [Ui.SDefaultTheme, Ui.SLightTheme, Ui.SDarkTheme];
        ComboBox ThemeSelector = Themes.AddComboBox(Ui.SupportedThemes, ItemIndex: Array.IndexOf(Ui.SupportedThemes, Ui.SDarkTheme), Width: 110);
        CommandDef Theme = RegisterAction("Demo.Themes", "Themes", null, () =>
        {
            if (ThemeSelector.SelectedItem is string ThemeName)
                Ui.ApplyTheme(ThemeName);
        }, CommandPlace.ToolBar);
        ToolTip.SetTip(ThemeSelector, Theme.Title);
        ThemeSelector.SelectionChanged += async (_, _) => await Commands.ExecuteAsync(Theme.Name, fUserContext);

        Shell.UpdateStatus(fUserContext.CurrentUser);
        Sys.UiLog("Desktop is ready.");
    }
    /// <summary>
    /// Edits the demo connection. Startup saves the new connection after provisioning succeeds.
    /// </summary>
    static public async Task<bool> EditConnection(Window Owner)
    {
        string Name = DbConfig.DefaultConnectionName;
        DbConnectionInfo Existing = Db.Connections.Find(Name);
        DbConnectionInfo Draft = new()
        {
            Name = Name,
            DbServerType = Existing?.DbServerType ?? DbServerType.Sqlite,
            ConnectionString = Existing?.ConnectionString,
            CommandTimeoutSeconds = Existing?.CommandTimeoutSeconds ?? Db.Settings.DefaultCommandTimeoutSeconds,
            TransactionIsolationLevel = Existing?.TransactionIsolationLevel ?? System.Data.IsolationLevel.Unspecified,
        };
        if (string.IsNullOrWhiteSpace(Draft.ConnectionString) && Draft.DbServerType == DbServerType.Sqlite)
            Draft.ConnectionString = new SqliteConnectionStringBuilder { DataSource = Sys.GetAppFilePath("DesktopShellDemo.db") }.ConnectionString;
        if (!await DbConnectionEditDialog.ShowModal(Draft, Owner))
            return false;

        Draft.Name = Name;
        if (Owner is StartupMainWindow)
        {
            // Startup keeps the connection in memory until the database and schema are ready.
            Db.Connections.Remove(Name);
            Db.Connections.Add(Draft);
        }
        else
        {
            // Active modules and the log listener retain their current database until restart.
            SaveConnection(Draft);
        }
        return true;
    }
}
