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
    public AppDb(IConfiguration Configuration, IWebHostEnvironment Environment)
        : base(Configuration.GetValue("MiniErp:LoadSampleData", false))
    {
        fConfiguration = Configuration;
        fDevelopment = Environment.IsDevelopment();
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

    // ● protected
    /// <inheritdoc />
    protected override void OnPrepared(AppUserAccounts Accounts)
    {
        string Password = fConfiguration["MiniErp:Bootstrap:Password"];
        if (!fDevelopment && !string.IsNullOrEmpty(Password) && !Accounts.HasUsers())
        {
            Accounts.CreateFirstAdministrator(fConfiguration["MiniErp:Bootstrap:UserName"],
                fConfiguration["MiniErp:Bootstrap:FullName"], Password);
        }

        Registry.RegisterDescriptors();
        AppHost.RegisterWebDesk();
        WebDeskRegistry.Forms.CheckDescriptors();
    }

    // ● public
    /// <summary>
    /// Prepares a configured database or waits for local development setup.
    /// </summary>
    public void Initialize()
    {
        Sys.Initialize();
        Db.Initialize();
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
        return fDevelopment && Context.Request.IsHttps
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
}
