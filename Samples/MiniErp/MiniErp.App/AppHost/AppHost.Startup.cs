namespace MiniErp.App;

/// <summary>
/// Contains application startup logic.
/// </summary>
static public partial class AppHost
{
    // ● private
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
    }
    /// <summary>
    /// Ensures the selected database exists and applies the system and demo schemas before sign-in.
    /// A provider that cannot create databases must connect to an existing database.
    /// </summary>
    static void PrepareDatabase(bool DesktopDemo)
    {
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        SqlProvider Provider = Connection.GetSqlProvider();
        if (Provider.CanCreateDatabases && !Provider.DatabaseExists(Connection))
        {
            Provider.CreateDatabase(Connection);
        }

        Provider.EnsureConnection(Connection);
        SystemSchema.Register(Connection.Name).Execute();
        Registry.RegisterSchemas(Connection.Name).Execute();
        if (DesktopDemo)
        {
            PrepareDemoData(Connection);
        }

        DbLogListener Listener = new(Connection.Name);
        Listener.Register();
        Logger.Info("MiniErp", "Startup", "The system and demo schemas are ready.");
        Logger.Flush();
    }
    /// <summary>
    /// Creates the demo administrator and resumes any unfinished sample data installation.
    /// </summary>
    static void PrepareDemoData(DbConnectionInfo Connection)
    {
        if (!SampleData.IsPending(Connection))
        {
            return;
        }

        AppUserAccounts Accounts = new(Connection);
        string UserId;
        if (!Accounts.HasUsers())
        {
            UserId = Accounts.CreateFirstAdministrator("admin", "Demo Administrator", "tripous").Id;
        }
        else
        {
            SqlStore Store = new(Connection);
            UserId = Convert.ToString(Store.SelectResult($@"
select Id
from {DbConfig.SysAppUserTableName}
where UserLevelId = :UserLevelId and (IsActive is not null and IsActive <> 0)
order by UserName", null, new SqlParams().Add("UserLevelId", (int)UserLevel.God)));
            if (string.IsNullOrWhiteSpace(UserId))
            {
                throw new InvalidOperationException("The demo database needs an active administrator to install its sample data.");
            }
        }

        SampleData.Load(Connection, UserId);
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
            Draft.ConnectionString = new SqliteConnectionStringBuilder { DataSource = Sys.GetAppFilePath("mini-erp.db3") }.ConnectionString;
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
        AppUserAccounts Accounts = new(Db.GetDefaultConnectionInfo());
        AppUser User = null;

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
        else if (!DesktopDemo && string.Equals(Config.GetValue(AppSettings.UseUsers), "false", StringComparison.OrdinalIgnoreCase))
        {
            string DebugUser = Environment.GetEnvironmentVariable("TRIPOUS_MINI_ERP_DEBUG_USER");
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
    /// <summary>
    /// Offers the pending sample data versions and closes the application after installation.
    /// </summary>
    static async Task OfferSampleData(DbConnectionInfo Connection, AppUser User)
    {
        try
        {
            int[] Pending = await Task.Run(() => SampleData.GetPendingVersions(Connection));
            if (Pending.Length == 0 || !MainWindow.IsVisible)
            {
                return;
            }

            string Versions = string.Join(Environment.NewLine, Pending);
            string Missing = Texts.L("MissingSampleDataVersions", "The following versions of sample data are not added to the database yet.");
            string Confirm = Texts.L("ConfirmAddSampleDataVersions", "Do you want to add those versions of sample data to the database?");
            string Prompt = $@"{Missing}

{Versions}

{Confirm}";
            if (!await MessageBox.YesNo(Prompt, MainWindow))
            {
                return;
            }

            string Progress = Texts.L("AddingSampleDataPleaseWait", "Adding sample data. Please wait...");
            LogBox.AppendLine(Progress);
            PleaseWaitDialog Wait = new(Progress);
            Task WaitClosed = Wait.ShowDialog(MainWindow);
            try
            {
                await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
                await Task.Run(() => SampleData.Load(Connection, User.Id));
            }
            finally
            {
                Wait.CloseDialog();
                await WaitClosed;
            }
            string Done = Texts.L("Done", "DONE");
            string Restart = Texts.L("ApplicationWillTerminateRestart", "The application will now terminate. Please restart the application.");
            string Message = $@"{Done}.

{Restart}";
            LogBox.AppendLine(Message);
            await MessageBox.Info(Message, MainWindow);
            MainWindow.Close();
        }
        catch (Exception Error)
        {
            LogBox.AppendLine(Error.ToString());
            if (MainWindow.IsVisible)
            {
                await MessageBox.Error(Error.Message, MainWindow);
            }
        }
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
        Sys.Initialize();
        Db.Initialize();
        MiniErpLib.Initialize();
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

        SysConfig.AppName = DesktopDemo ? "Tripous.MiniErp.Demo" : "Tripous.MiniErp";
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

        string LocalDatabasePath = DesktopDemo
            ? Sys.GetAppFilePath("mini-erp.db3")
            : Environment.GetEnvironmentVariable("TRIPOUS_MINI_ERP_CONNECTION");
        if (!string.IsNullOrWhiteSpace(LocalDatabasePath))
        {
            Db.Connections.Remove(DbConfig.DefaultConnectionName);
            Db.Connections.Add(new DbConnectionInfo
            {
                Name = DbConfig.DefaultConnectionName,
                DbServerType = DbServerType.Sqlite,
                ConnectionString = new SqliteConnectionStringBuilder { DataSource = LocalDatabasePath, ForeignKeys = true }.ConnectionString,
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
            MiniErp.Desktop.DesktopFormRegistry.RegisterForms();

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
        if (!DesktopDemo)
        {
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
            await OfferSampleData(Connection, User);
        }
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
            if (bool.TryParse(Config.GetValue(AppSettings.OpenDashboardOnStartup, fCommandContext), out bool OpenDashboard) && OpenDashboard)
            {
                Dispatcher.UIThread.Post(async () => await ExecuteAsync("Dashboard"));
            }
        }
    }
}
