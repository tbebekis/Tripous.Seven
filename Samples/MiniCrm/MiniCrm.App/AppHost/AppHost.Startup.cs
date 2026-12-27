using MiniCrm.Lib;

namespace MiniCrm.App;

/// <summary>
/// Contains application startup logic.
/// </summary>
static public partial class AppHost
{
    // ● private
    static readonly AppDb Database = new();

    /// <summary>
    /// Reads the desktop demo flag from the published application folder.
    /// </summary>
    static bool IsDesktopDemo()
    {
        string FilePath = System.IO.Path.Combine(AppContext.BaseDirectory, "desktop-demo.json");
        if (!File.Exists(FilePath))
        {
            return false;
        }

        using (JsonDocument Document = JsonDocument.Parse(File.ReadAllText(FilePath)))
        {
            return Document.RootElement.TryGetProperty("DesktopDemo", out JsonElement Demo)
                && Demo.TryGetProperty("Enabled", out JsonElement Enabled)
                && Enabled.ValueKind == JsonValueKind.True;
        }
    }
    /// <summary>
    /// Registers settings used for desktop startup, sign-in and appearance.
    /// </summary>
    static void RegisterDesktopSettings()
    {
        AppSettings.RegisterDesktopPreferences();
#if DEBUG
        // Startup reads this setting before sign-in. Only administrators can edit System settings.
        ConfigPropertyDef Property = DataRegistry.AddConfigProperty("UseUsers");
        Property.TitleKey = "Use Users";
        Property.GroupName = "Mini CRM";
        Property.Kind = ConfigValueKind.Boolean;
        Property.DefaultValue = "false";
        Property.Scopes = ConfigScopeFlags.System;
#endif
    }
    /// <summary>
    /// Ensures the selected database exists and applies the system and demo schemas before sign-in.
    /// A provider that cannot create databases must connect to an existing database.
    /// </summary>
    static void PrepareDatabase(bool DesktopDemo)
    {
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        Database.Initialize(Connection);
        if (DesktopDemo)
        {
            Database.CreateFirstAccount("admin", "Demo Administrator", "tripous");
        }

        DbLogListener Listener = new(Connection.Name);
        Listener.Register();
        Logger.Info("MiniCrm", "Startup", "The system and demo schemas are ready.");
        Logger.Flush();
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
            Draft.ConnectionString = new SqliteConnectionStringBuilder { DataSource = Sys.GetAppFilePath("mini-crm.db3") }.ConnectionString;
        if (!await DbConnectionEditDialog.ShowModal(Draft, Owner))
            return false;

        Draft.Name = Name;
        // Startup keeps the connection in memory until the database and schema are ready.
        Db.Connections.Remove(Name);
        Db.Connections.Add(Draft);
        return true;
    }
    /// <summary>
    /// Resolves the next startup step after a connection, schema or account change.
    /// </summary>
    static StartupInfo GetStartupInfo(AppUserAccounts Accounts = null, AppUser User = null)
    {
        DbConnectionInfo Connection = Db.Connections.Find(DbConfig.DefaultConnectionName);
        bool RequiresConnectionSetup = string.IsNullOrWhiteSpace(Connection?.ConnectionString);
        if (!RequiresConnectionSetup && Accounts == null)
        {
            SqlProvider Provider = Connection.GetSqlProvider();
            RequiresConnectionSetup = Provider.CanCreateDatabases && !Provider.DatabaseExists(Connection);
        }

        return StartupInfo.Resolve(RequiresConnectionSetup, Accounts?.HasUsers(), User != null);
    }
    /// <summary>
    /// Establishes the session from first-run setup, development sign-in, or the login dialog.
    /// </summary>
    static async Task<bool> SignIn(Window Owner, bool DesktopDemo)
    {
        AppUserAccounts Accounts = Database.GetAccounts();
        AppUser User = null;
#if DEBUG
        string DebugUser = Environment.GetEnvironmentVariable("TRIPOUS_MINI_CRM_DEBUG_USER");
#endif

        StartupInfo Info = await Task.Run(() => GetStartupInfo(Accounts));
        if (Info.Step == StartupStep.RequiresFirstRun)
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
        else if (!DesktopDemo && string.Equals(Config.GetValue("UseUsers"), "false", StringComparison.OrdinalIgnoreCase))
        {
            // The same development sign-in rule applies to every configured database provider.
            User = await Task.Run(() => Accounts.SignInForDevelopment(DebugUser));
        }
#endif

        Info = await Task.Run(() => GetStartupInfo(Accounts, User));
        LoginBoxData Login = new() { SupportedCultures = ["en-US", "el-GR"] };
        for (int Attempt = 0; Info.Step == StartupStep.RequiresLogin && Attempt < 3; Attempt++)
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
            Info = await Task.Run(() => GetStartupInfo(Accounts, User));
            Login.Message = "Invalid user name or password.";
        }

        if (Info.Step != StartupStep.Ready)
        {
            await MessageBox.Error("Sign-in failed after three attempts.", Owner);
            return false;
        }

        fCommandContext = new(User) { CompanyId = SystemSchema.DefaultCompanyId };
        if (!string.IsNullOrWhiteSpace(User.CultureCode))
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(User.CultureCode);
        return true;
    }

    /// <summary>
    /// Displays the active database connection without editing its configuration.
    /// </summary>
    static Task ShowConnectionInfo()
    {
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        return DbConnectionEditDialog.ShowInfo(Connection.Name, Connection.DbServerType, Connection.CommandTimeoutSeconds, MainWindow);
    }

    /// <summary>
    /// Centers the wait dialog on the screen of the maximized startup window.
    /// </summary>
    static PleaseWaitDialog ShowStartupWait(Window Startup, string Message)
    {
        PleaseWaitDialog Wait = new(Message)
        {
            ShowActivated = false,
            // The screen geometry is available before the window manager reports the owner's maximized bounds.
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        Wait.Show(Startup);
        return Wait;
    }

    // ● static public
    /// <summary>
    /// Initializes the application and replaces the startup window after sign-in.
    /// </summary>
    static public async Task Start(IClassicDesktopStyleApplicationLifetime AvaloniaDesktop)
    {
        Window Startup = StartupMainWindow;
        AppHost.AvaloniaDesktop = AvaloniaDesktop;
        Ui.MainWindow = Startup;
        DesktopExceptionHandler.Initialize();
        Sys.UiLogProc = Log;
        bool DesktopDemo;
        try
        {
            DesktopDemo = IsDesktopDemo();
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Startup);
            AvaloniaDesktop.Shutdown();
            return;
        }

        SysConfig.AppName = DesktopDemo ? "Tripous.MiniCrm.Demo" : "Tripous.MiniCrm";
        Logger.Initialize();

        PleaseWaitDialog Wait = ShowStartupWait(Startup, "Loading desktop settings and database connections.");

        // create a folder for application files
        try
        {
            await Task.Run(() =>
            {
                if (OperatingSystem.IsWindows())
                    Directory.CreateDirectory(SysConfig.AppFolderPath);
                else
                    Directory.CreateDirectory(SysConfig.AppFolderPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
                if (!DesktopDemo)
                {
                    Db.Connections.Load();
                }
            });
        }
        finally
        {
            Wait.CloseDialog();
        }

        string DatabasePath = DesktopDemo
            ? Sys.GetAppFilePath("mini-crm.db3")
            : Environment.GetEnvironmentVariable("TRIPOUS_MINI_CRM_CONNECTION");
        if (!string.IsNullOrWhiteSpace(DatabasePath))
        {
            Db.Connections.Remove(DbConfig.DefaultConnectionName);
            Db.Connections.Add(new DbConnectionInfo
            {
                Name = DbConfig.DefaultConnectionName,
                DbServerType = DbServerType.Sqlite,
                ConnectionString = new SqliteConnectionStringBuilder { DataSource = DatabasePath, ForeignKeys = true }.ConnectionString,
            });
        }
        bool NeedsConnection;
        try
        {
            StartupInfo Info = await Task.Run(() => GetStartupInfo());
            NeedsConnection = !DesktopDemo && Info.Step == StartupStep.RequiresConnectionSetup;
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Startup);
            AvaloniaDesktop.Shutdown();
            return;
        }
        if (NeedsConnection)
        {
            if (!await EditConnection(Startup))
            {
                AvaloniaDesktop.Shutdown();
                return;
            }
        }

        // Database initialization can take time, so leave the startup window responsive.
        Wait = ShowStartupWait(Startup, "Preparing the demo database and schemas.");

        // ensure a database exists and apply system and application schema, i.e. create tables
        try
        {
            await Task.Run(() =>
            {
                PrepareDatabase(DesktopDemo);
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
            Store = SqlStores.CreateDefaultSqlStore();
            Texts.Current = new SysStrResLocalizer(Store);
            TypeStore.RegisterLoadedAssemblies();
            Registry.RegisterDescriptors();
            RegisterDesktopSettings();
            RegisterForms();

            if (!await SignIn(Startup, DesktopDemo))
            {
                AvaloniaDesktop.Shutdown();
                return;
            }

            Ui.SupportedThemes = Ui.StandardThemes;
            Ui.ApplyTheme(Ui.GetConfiguredTheme(fCommandContext));

            // load definitions from the static registries
            fSessionRegistry = DesktopSessionRegistry.LoadJson(DesktopRegistryPacket.ExportLocalJson());
            RegisterCommands();
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Startup);
            AvaloniaDesktop.Shutdown();
            return;
        }

        // display the real main window
        MainWindow = new();
        AppUser User = fCommandContext.CurrentUser;
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        MainWindow.UpdateSessionStatus(Sys.GetAssemblyReleaseVersion(typeof(AppHost).Assembly),
            $"{Connection.Name} · {Connection.DbServerType}", User.UserName, User.UserLevel.ToString(), User.CultureCode);
        MainWindow.ConfigureUi(ToolBarCommands, CanExecute, ExecuteAsync, InitializeThemeSelector, InitializeUi);
        MainWindow.Closed += (Sender, Args) => Dispatcher.UIThread.Post(() => StartupMainWindow.Close(), DispatcherPriority.Background);
        Ui.MainWindow = MainWindow;
        AvaloniaDesktop.MainWindow = MainWindow;
        MainWindow.Show();
        Startup.Close();
    }
    /// <summary>
    /// Initializes application UI handlers.
    /// </summary>
    /// <param name="SideBarHandler">The side bar handler.</param>
    /// <param name="ContentHandler">The content handler.</param>
    static public void InitializeUi(AppFormPagerHandler SideBarHandler, AppFormPagerHandler ContentHandler)
    {
        if (AppHost.SideBarHandler == null)
        {
            AppHost.SideBarHandler = SideBarHandler;
            AppHost.ContentHandler = ContentHandler;
            ShowSideBarPages();
        }
    }
}
