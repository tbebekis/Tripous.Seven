namespace RegBuilder.Sample;

static internal partial class AppHost
{
    // ● private
    /// <summary>
    /// Applies the existing system schema followed by the generated application schema.
    /// </summary>
    static AppUserAccounts PrepareDatabase()
    {
        Sys.Initialize();
        Db.Initialize();
        string Folder = SysConfig.AppFolderPath;
        Directory.CreateDirectory(Folder);
        SqliteConnectionStringBuilder Builder = new()
        {
            DataSource = Path.Combine(Folder, "reservations.db3"),
            ForeignKeys = true,
        };
        DbConnectionInfo Connection = new()
        {
            Name = DbConfig.DefaultConnectionName,
            DbServerType = DbServerType.Sqlite,
            ConnectionString = Builder.ConnectionString,
        };
        Db.Connections.Add(Connection);
        SqlProvider Provider = Connection.GetSqlProvider();
        if (!Provider.DatabaseExists(Connection))
        {
            Provider.CreateDatabase(Connection);
        }
        Provider.EnsureConnection(Connection);
        SystemSchema.Register(Connection.Name).Execute();
        ApplyApplicationSchema(Connection.Name);
        SampleData.Load(Connection);
        DbLogListener Listener = new(Connection.Name);
        Listener.Register();
        Logger.Info("RegBuilder.Sample", "Startup", "The system and reservation schemas are ready.");
        return new AppUserAccounts(Connection);
    }
    /// <summary>
    /// Applies the generated application schema to the selected connection.
    /// </summary>
    static void ApplyApplicationSchema(string ConnectionName)
    {
        Schema Schema = Schemas.FindOrAdd("RegBuilder.Sample", ConnectionName);
        new SchemaVersion1().Register(Schema);
        Schema.Execute();
    }
    /// <summary>
    /// Registers the settings used by the desktop sample.
    /// </summary>
    static void RegisterSettings()
    {
        Ui.RegisterThemeSetting(ConfigScopeFlags.System | ConfigScopeFlags.User);
    }
    /// <summary>
    /// Uses the shared first-run or login dialog for local sample accounts.
    /// </summary>
    static async Task<AppUser> SignIn(Window Owner, AppUserAccounts Accounts)
    {
        if (!await Task.Run(Accounts.HasUsers))
        {
            FirstRunBoxData FirstRun = await FirstRunDialog.ShowModal(Owner);
            if (!FirstRun.Result)
            {
                return null;
            }

            try
            {
                return await Task.Run(() => Accounts.CreateFirstAdministrator(FirstRun.UserName, FirstRun.FullName, FirstRun.Password));
            }
            finally
            {
                FirstRun.Password = null;
            }
        }

        LoginBoxData Login = new() { SupportedCultures = ["en-US", "el-GR"] };
        while (true)
        {
            Login = await LoginDialog.ShowModal(Login, Owner);
            if (!Login.Result)
            {
                return null;
            }

            AppUser User;
            try
            {
                User = await Task.Run(() => Accounts.Authenticate(Login.UserName, Login.Password, Login.CultureCode));
            }
            finally
            {
                Login.Password = null;
            }

            if (User != null)
            {
                return User;
            }
            await MessageBox.Error("Invalid user name or password.", Owner);
        }
    }
    /// <summary>
    /// Applies the signed-in user’s language and theme before opening the workspace.
    /// </summary>
    static void ApplyUserSettings()
    {
        AppUser User = fSession.CurrentUser;
        if (!string.IsNullOrWhiteSpace(User.CultureCode))
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(User.CultureCode);
        }

        Ui.ApplyTheme(Ui.GetConfiguredTheme(fSession));
    }

    // ● static internal
    /// <summary>
    /// Initializes the sample after its owner window has opened.
    /// </summary>
    static internal async Task Start(IClassicDesktopStyleApplicationLifetime Desktop)
    {
        StartupMainWindow Startup = (StartupMainWindow)Desktop.MainWindow;
        Ui.MainWindow = Startup;
        try
        {
            DesktopExceptionHandler.Initialize();
            Logger.Initialize();
            SysConfig.AppName = "RegBuilder.Sample";
            SysConfig.AppFolderPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), SysConfig.AppName);
            Sys.UiLogProc = Log;

            AppUserAccounts Accounts = await Task.Run(PrepareDatabase);
            Texts.Current = new SysStrResLocalizer(new SqlStore(Db.GetDefaultConnectionInfo()));
            TypeStore.RegisterLoadedAssemblies();
            RegisterDataDescriptors();
            RegisterSettings();
            RegisterForms();

            AppUser User = await SignIn(Startup, Accounts);
            if (User == null)
            {
                Desktop.Shutdown();
                return;
            }

            fSession = new UserContext(User) { CompanyId = SystemSchema.DefaultCompanyId };
            ApplyUserSettings();
            fRegistry = DesktopSessionRegistry.LoadJson(DesktopRegistryPacket.ExportLocalJson());
            fShell = new MainWindow();
            Ui.MainWindow = fShell;
            Desktop.MainWindow = fShell;
            RegisterCommands();
            fShell.Show();
            InitializeUi();
            Startup.Close();
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Startup);
            Desktop.Shutdown(1);
        }
    }
}
