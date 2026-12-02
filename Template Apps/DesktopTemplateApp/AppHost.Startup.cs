namespace DesktopTemplateApp;

static public partial class AppHost
{
    // ● private
    /// <summary>
    /// Ensures the selected database exists and applies the system and application schemas before sign-in.
    /// A provider that cannot create databases must connect to an existing database.
    /// </summary>
    static void PrepareDatabase()
    {
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        SqlProvider Provider = Connection.GetSqlProvider();
        if (Provider.CanCreateDatabases && !Provider.DatabaseExists(Connection))
            Provider.CreateDatabase(Connection);

        Provider.EnsureConnection(Connection);
        SystemSchema.Register(Connection.Name).Execute();

        ApplyApplicationSchema(Connection.Name);
        SampleData.Load(Connection);

        RegisterSettings();
        Ui.RegisterThemeSetting(ConfigScopeFlags.System | ConfigScopeFlags.User);

        DbLogListener Listener = new(Connection.Name);
        Listener.Register();
        Logger.Info("DesktopTemplateApp", "Startup", "The system and application schemas are ready.");
        Logger.Flush();
    }
    /// <summary>
    /// Registers and applies the application's own schema versions.
    /// </summary>
    static void ApplyApplicationSchema(string ConnectionName)
    {
        // Once SchemaVersion1 defines tables, register it on Schemas.FindOrAdd and execute that schema.
    }
    /// <summary>
    /// Saves the selected connection while preserving other configured connections.
    /// </summary>
    static void SaveConnection(DbConnectionInfo Connection)
    {
        string FilePath = Sys.GetAppFilePath(DbConfig.ConnectionsFileName);
        DbConnections Saved = new();
        Saved.Load(FilePath);
        Saved.Remove(Connection.Name);
        Saved.Add(Connection);
        Saved.Save(FilePath);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(FilePath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
    }
    /// <summary>
    /// Edits the demo connection. Startup saves the new connection after provisioning succeeds.
    /// </summary>
    static async Task<bool> EditConnection(Window Owner)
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
            Draft.ConnectionString = new SqliteConnectionStringBuilder { DataSource = Sys.GetAppFilePath("DesktopTemplateApp.db") }.ConnectionString;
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
    /// <summary>
    /// Registers setup options that can be edited through the standard configuration dialog.
    /// </summary>
    static void RegisterSettings()
    {
        ConfigPropertyDef FactBoxes = DataRegistry.AddConfigProperty(Config.SShowDataFormFactBoxPane);
        FactBoxes.TitleKey = "Show FactBox pane";
        FactBoxes.GroupName = "Desktop";
        FactBoxes.Kind = ConfigValueKind.Boolean;
        FactBoxes.DefaultValue = "true";
#if DEBUG
        ConfigPropertyDef UseUsers = DataRegistry.AddConfigProperty(fUseUsers);
        UseUsers.TitleKey = "Require login in Debug";
        UseUsers.GroupName = "Development";
        UseUsers.Kind = ConfigValueKind.Boolean;
        UseUsers.Scopes = ConfigScopeFlags.System;
        UseUsers.DefaultValue = "false";
#endif
    }
    /// <summary>
    /// Establishes the session from first-run setup, development sign-in, or the login dialog.
    /// </summary>
    static async Task<bool> SignIn(Window Owner)
    {
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        AppUserAccounts Accounts = new(Connection);
        AppUser User = null;
#if DEBUG
        string DebugUser = Environment.GetEnvironmentVariable("TRIPOUS_DESKTOP_TEMPLATE_DEBUG_USER");
#endif

        if (!await Task.Run(Accounts.HasUsers))
        {
            FirstRunBoxData FirstRun = await FirstRunDialog.ShowModal(Owner);
            if (!FirstRun.Result)
                return false;
            try
            {
                User = await Task.Run(() => Accounts.CreateFirstAdministrator(FirstRun.UserName, FirstRun.FullName, FirstRun.Password));
            }
            finally
            {
                FirstRun.Password = null;
            }
        }
#if DEBUG
        else if (string.Equals(Config.GetValue(fUseUsers), "false", StringComparison.OrdinalIgnoreCase))
        {
            // The same development sign-in rule applies to every configured database provider.
            User = await Task.Run(() => Accounts.SignInForDevelopment(DebugUser));
        }
#endif

        LoginBoxData Login = new();
        for (int Attempt = 0; User == null && Attempt < 3; Attempt++)
        {
            Login = await LoginDialog.ShowModal(Login, Owner);
            if (!Login.Result)
                return false;
            try
            {
                User = await Task.Run(() => Accounts.Authenticate(Login.UserName, Login.Password, Login.CultureCode));
            }
            finally
            {
                Login.Password = string.Empty;
            }
            Login.Message = "Invalid user name or password.";
        }

        if (User == null)
        {
            await MessageBox.Error("Sign-in failed after three attempts.", Owner);
            return false;
        }

        fUserContext = new(User) { CompanyId = SystemSchema.DefaultCompanyId };
        if (!string.IsNullOrWhiteSpace(User.CultureCode))
            System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo(User.CultureCode);
        return true;
    }
    /// <summary>
    /// Applies the current user's effective desktop configuration.
    /// </summary>
    static void ApplyUserSettings()
    {
        string Value = Config.GetValue(Config.SShowDataFormFactBoxPane, fUserContext);
        Ui.Settings.ShowDataFormFactBoxPane = !bool.TryParse(Value, out bool Enabled) || Enabled;
        Ui.SupportedThemes = Ui.StandardThemes;
        Ui.ApplyTheme(Ui.GetConfiguredTheme(fUserContext));
    }


    // ● static public
    /// <summary>
    /// Initializes the application and replaces the startup window after sign-in.
    /// </summary>
    static public async Task Start(IClassicDesktopStyleApplicationLifetime AvaloniaDesktop)
    {
        StartupMainWindow Startup = (StartupMainWindow)AvaloniaDesktop.MainWindow;
        DesktopExceptionHandler.Initialize();
        Sys.UiLogProc = Log;
        Logger.Initialize();
        SysConfig.AppName = "Tripous.DesktopTemplateApp";

        PleaseWaitDialog Wait = new("Loading desktop settings and database connections.")
        {
            ShowActivated = false,
        };
        Wait.Show(Startup);
        try
        {
            await Task.Run(() =>
            {
                if (OperatingSystem.IsWindows())
                    Directory.CreateDirectory(SysConfig.AppFolderPath);
                else
                    Directory.CreateDirectory(SysConfig.AppFolderPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                Db.Connections.Load();
            });
        }
        finally
        {
            Wait.CloseDialog();
        }

        DbConnectionInfo SavedConnection = Db.Connections.Find(DbConfig.DefaultConnectionName);
        bool NeedsConnection = string.IsNullOrWhiteSpace(SavedConnection?.ConnectionString);
        if (NeedsConnection)
        {
            // The operator chooses whether to provision a demo database before entering connection details.
            bool Create = await MessageBox.YesNo("Do you want to set up a database for the application?", Startup);
            if (!Create || !await EditConnection(Startup))
            {
                AvaloniaDesktop.Shutdown();
                return;
            }
        }

        // Database initialization can take time, so leave the startup window responsive.
        Wait = new("Preparing the application database and schemas.") { ShowActivated = false };
        Wait.Show(Startup);
        try
        {
            await Task.Run(() =>
            {
                PrepareDatabase();
                if (NeedsConnection)
                    SaveConnection(Db.GetDefaultConnectionInfo());
            });
        }
        catch (Exception Error)
        {
            Wait.CloseDialog();
            await MessageBox.Error(Error.Message, Startup);
            AvaloniaDesktop.Shutdown();
            return;
        }
        Wait.CloseDialog();

        try
        {
            Texts.Current = new SysStrResLocalizer(new SqlStore(Db.GetDefaultConnectionInfo()));
            TypeStore.RegisterLoadedAssemblies();
            RegisterDataDescriptors();
            RegisterForms();

            if (!await SignIn(Startup))
            {
                AvaloniaDesktop.Shutdown();
                return;
            }

            ApplyUserSettings();
            RegisterCommands();
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Startup);
            AvaloniaDesktop.Shutdown();
            return;
        }

        fMainWindow = new();
        Ui.MainWindow = fMainWindow;
        AvaloniaDesktop.MainWindow = fMainWindow;
        fMainWindow.Show();
        Startup.Close();
    }
}
