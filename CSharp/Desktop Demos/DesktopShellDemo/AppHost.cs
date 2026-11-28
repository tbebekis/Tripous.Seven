namespace DesktopShellDemo;

/// <summary>
/// Coordinates application startup, database connection setup, and the main window.
/// </summary>
static public partial class AppHost
{
    // ● private
    static async Task Start(IClassicDesktopStyleApplicationLifetime Desktop, StartupMainWindow Startup)
    {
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
            bool Create = await MessageBox.YesNo("Do you want to set up a database for the demo?", Startup);
            if (!Create || !await EditConnection(Startup))
            {
                Desktop.Shutdown();
                return;
            }
        }

        // Database initialization can take time, so leave the startup window responsive.
        Wait = new("Preparing the demo database and system forms.") { ShowActivated = false };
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
            Desktop.Shutdown();
            return;
        }
        Wait.CloseDialog();

        try
        {
            if (!await SignIn(Startup))
            {
                Desktop.Shutdown();
                return;
            }
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Startup);
            Desktop.Shutdown();
            return;
        }

        MainWindow Shell = new();
        Ui.MainWindow = Shell;
        Desktop.MainWindow = Shell;
        Shell.Show();
        Startup.Close();
    }

    /// <summary>
    /// Ensures the selected database exists and applies the system schema before sign-in.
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

        // Future demo schema versions will be applied here before loading their sample data.
        SampleData.Load();

        // The application chooses which system modules and forms to register.
        RegisterSettings();
        SystemForms.RegisterForms(Connection.Name);

        DbLogListener Listener = new(Connection.Name);
        Listener.Register();
        Logger.Info("DesktopShellDemo", "Startup", "The system schema is ready.");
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

    // ● static public
    /// <summary>
    /// Installs global exception handling and starts initialization when the startup window opens.
    /// </summary>
    static public void Initialize(IClassicDesktopStyleApplicationLifetime Desktop)
    {
        DesktopExceptionHandler.Initialize();
        Sys.UiLogProc = Log;
        Logger.Initialize();
        SysConfig.AppName = "Tripous.DesktopShellDemo";
        TypeStore.Register(typeof(CommandTreeViewForm));
        TypeStore.Register(typeof(DemoForm));

        StartupMainWindow Startup = new();
        Ui.MainWindow = Startup;
        Desktop.MainWindow = Startup;
        Startup.Opened += async (_, _) =>
        {
            await Dispatcher.UIThread.InvokeAsync(() => Start(Desktop, Startup), DispatcherPriority.Background);
        };
    }
    /// <summary>
    /// Writes an application message to the desktop log.
    /// </summary>
    static public void Log(string Text)
    {
        if (LogBox.IsInitialized)
            LogBox.AppendLine(Text);
        else
            System.Diagnostics.Trace.WriteLine(Text);
    }
}
