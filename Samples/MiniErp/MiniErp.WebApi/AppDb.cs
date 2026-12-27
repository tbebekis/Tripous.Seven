using Samples.SharedLib;
using Microsoft.Data.Sqlite;

namespace MiniErp.WebApi;

/// <summary>
/// Configures MiniErp database setup for the WebApi host.
/// </summary>
internal sealed class AppDb : AppDbBase
{
    // ● private fields
    readonly IConfiguration fConfiguration;
    readonly string fConnectionFile;
    readonly string fSuggestedPath;

    // ● constructor
    /// <summary>
    /// Stores the options for this host and its database.
    /// </summary>
    public AppDb(IConfiguration Configuration)
        : base(Configuration.GetValue("MiniErp:LoadSampleData", false))
    {
        fConfiguration = Configuration;
        string Folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify), "MiniErp.WebApi");
        fConnectionFile = Path.Combine(Folder, "mini-erp-sample.db3.connections.json");
        fSuggestedPath = Path.Combine(Folder, "mini-erp-sample.db3");
    }

    // ● private
    /// <summary>
    /// Builds the connection string for a suggested SQLite file.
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
    /// <summary>
    /// Includes API session and key storage in the application schema.
    /// </summary>
    protected override void RegisterSchemas(string ConnectionName)
    {
        Registry.RegisterSchemas(ConnectionName, IncludeWebApi: true).Execute();
    }
    /// <inheritdoc />
    protected override void OnPrepared(AppUserAccounts Accounts)
    {
        FirstAccount.Bootstrap(fConfiguration, "MiniErp", Accounts);
        Registry.RegisterDescriptors();
    }

    // ● public
    /// <summary>
    /// Prepares a configured database or waits for local setup.
    /// </summary>
    public void Initialize()
    {
        Sys.Initialize();
        Db.Initialize();
        MiniErpLib.Initialize();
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
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fSuggestedPath));
            Connection = LoadSavedConnection(fConnectionFile, CreateSqliteConnection(fSuggestedPath),
                null);
        }

        InitializeConnection(Connection, fConnectionFile,
            WaitForMissingDatabase: !FirstAccount.HasCredentials(fConfiguration, "MiniErp"));
    }
    /// <summary>
    /// Allows setup forms for the local operator.
    /// </summary>
    public bool CanRunSetup(HttpContext Context)
    {
        return LocalSetup.IsAllowed(Context);
    }
    /// <summary>
    /// Adds the setup actions available to the current local client.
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
