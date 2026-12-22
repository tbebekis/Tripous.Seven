namespace MiniErp.WebApp;

/// <summary>
/// Configures MiniErp database setup for the WebApp host.
/// </summary>
internal sealed class AppDb : AppDbBase
{
    // ● private fields
    readonly IConfiguration fConfiguration;
    readonly bool fDevelopment;
    readonly string fConnectionFile;
    readonly string fSuggestedPath;
    readonly string fLegacyPath;

    // ● constructor
    /// <summary>
    /// Stores the options for this host and its development database.
    /// </summary>
    public AppDb(IConfiguration Configuration, IWebHostEnvironment Environment, bool PreparingSnapshot = false)
        : base(!PreparingSnapshot && !Configuration.GetValue("PublicDemo:Enabled", false)
            && Configuration.GetValue("MiniErp:LoadSampleData", false))
    {
        fConfiguration = Configuration;
        fDevelopment = Environment.IsDevelopment();
        IsPublicDemo = PreparingSnapshot || Configuration.GetValue("PublicDemo:Enabled", false);
        fConnectionFile = Path.Combine(Environment.ContentRootPath, "bin", "mini-erp-webapp.db3.connections.json");
        fSuggestedPath = "[Data]/mini-erp-webapp.db3";
        fLegacyPath = Path.Combine(Environment.ContentRootPath, "bin", "mini-erp-webapp.db3");
    }

    // ● private
    /// <summary>
    /// Builds the connection string for a suggested development SQLite file.
    /// </summary>
    static DbConnectionInfo CreateSqliteConnection(string Path)
    {
        SqliteConnectionStringBuilder Builder = new() { DataSource = Path, ForeignKeys = true };
        return new DbConnectionInfo
        {
            Name = DbConfig.DefaultConnectionName,
            DbServerType = DbServerType.Sqlite,
            ConnectionString = Builder.ConnectionString,
        };
    }

    /// <summary>
    /// Creates a fresh release snapshot or opens an already provisioned demo database.
    /// </summary>
    void InitializeDemoDatabase(string SnapshotPath)
    {
        bool PreparingSnapshot = SnapshotPath != null;
        string Path = SnapshotPath ?? fConfiguration["PublicDemo:DatabasePath"];
        if (string.IsNullOrWhiteSpace(Path) || !System.IO.Path.IsPathFullyQualified(Path))
        {
            throw new InvalidOperationException("Set PublicDemo:DatabasePath to an absolute SQLite path.");
        }

        string Version = Sys.GetAssemblyReleaseVersion(typeof(AppDb).Assembly);
        DbConnectionInfo Connection = CreateSqliteConnection(Path);
        SqliteConnectionStringBuilder Settings = new(Connection.NativeConnectionString);
        if (PreparingSnapshot)
        {
            using (FileStream File = new(Path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
            }
        }
        else
        {
            if (fDevelopment || !File.Exists(Path))
            {
                throw new InvalidOperationException("The public demo needs a provisioned SQLite database and a non-Development environment.");
            }
            Settings.Mode = SqliteOpenMode.ReadWrite;
        }
        Connection.ConnectionString = Settings.ConnectionString;

        DbIni Ini = new(Connection);
        if (!PreparingSnapshot && Ini.ReadString(PublicDemo.SnapshotVersionKey, null) != Version)
        {
            throw new InvalidOperationException("The public demo SQLite database belongs to a different release.");
        }

        InitializeConnection(Connection);
        SqlStore Store = new(Connection);
        if (PreparingSnapshot)
        {
            AppUser Admin = GetAccounts().CreateFirstAdministrator(PublicDemo.UserName, "Public Demo", PublicDemo.Password);
            Store.ExecSql($"update {DbConfig.SysAppUserTableName} set UserLevelId = :UserLevelId where Id = :Id",
                new SqlParams().Add("UserLevelId", (int)UserLevel.User).Add("Id", Admin.Id));
            SampleData.Load(Connection, Admin.Id);
            Ini.WriteString(PublicDemo.SnapshotVersionKey, Version);
        }

        int AccountCount = Convert.ToInt32(Store.SelectResult($"select count(*) from {DbConfig.SysAppUserTableName}"));
        AppUser User = GetAccounts().Authenticate(PublicDemo.UserName, PublicDemo.Password);
        if (AccountCount != 1 || !PublicDemo.IsDemoUser(User))
        {
            throw new InvalidOperationException("The SQLite database needs exactly one active, non-admin public demo account.");
        }
    }

    // ● protected
    /// <inheritdoc />
    protected override void OnPrepared(AppUserAccounts Accounts)
    {
        string Password = fConfiguration["MiniErp:Bootstrap:Password"];
        if (!IsPublicDemo && !fDevelopment && !string.IsNullOrEmpty(Password) && !Accounts.HasUsers())
        {
            Accounts.CreateFirstAdministrator(fConfiguration["MiniErp:Bootstrap:UserName"],
                fConfiguration["MiniErp:Bootstrap:FullName"], Password);
        }

        Registry.RegisterDescriptors();
        AppHost.RegisterWebDesk(IsPublicDemo);
        WebDeskRegistry.Forms.CheckDescriptors();
    }

    // ● public
    /// <summary>
    /// Prepares a configured database or waits for local development setup.
    /// </summary>
    public void Initialize(string SnapshotPath = null)
    {
        Sys.Initialize();
        Db.Initialize();
        if (IsPublicDemo)
        {
            InitializeDemoDatabase(SnapshotPath);
            return;
        }

        string ConnectionString = fConfiguration.GetConnectionString("MiniErp");
        DbConnectionInfo Connection;
        if (!string.IsNullOrWhiteSpace(ConnectionString))
        {
            Connection = new()
            {
                Name = DbConfig.DefaultConnectionName,
                DbServerType = fConfiguration.GetValue("MiniErp:DbServerType", DbServerType.Sqlite),
                ConnectionString = ConnectionString,
            };
        }
        else if (fDevelopment)
        {
            Connection = LoadSavedConnection(fConnectionFile, CreateSqliteConnection(fSuggestedPath),
                CreateSqliteConnection(fLegacyPath));
        }
        else
        {
            throw new InvalidOperationException("Configure the MiniErp database in ConnectionStrings:MiniErp.");
        }

        InitializeConnection(Connection, fConnectionFile, WaitForMissingDatabase: fDevelopment);
    }
    /// <summary>
    /// Allows setup forms for the local development operator.
    /// </summary>
    public bool CanRunSetup(HttpContext Context)
    {
        return !IsPublicDemo && fDevelopment && Context.Request.IsHttps
            && Context.Connection.RemoteIpAddress is { } Address
            && IPAddress.IsLoopback(Address.IsIPv4MappedToIPv6 ? Address.MapToIPv4() : Address);
    }
    /// <summary>
    /// Adds the setup actions available to the current local development client.
    /// </summary>
    public StartupInfo GetSetupInfo(StartupInfo Info, HttpContext Context)
    {
        if (!CanRunSetup(Context))
        {
            return Info;
        }

        return Info with
        {
            CanCreateFirstAccount = Info.Step == StartupStep.RequiresFirstRun,
            CanSetUpDatabase = Info.Step == StartupStep.RequiresConnectionSetup,
            DefaultDatabasePath = Info.Step == StartupStep.RequiresConnectionSetup && GetConfiguredConnection() == null
                ? fSuggestedPath : null,
        };
    }

    // ● properties
    /// <summary>
    /// Indicates whether the public demo restrictions apply to this host.
    /// </summary>
    public bool IsPublicDemo { get; }
}
