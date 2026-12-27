using Tripous.Samples;
using Microsoft.Data.Sqlite;

namespace MiniErp.WebApi;

/// <summary>
/// Starts the MiniErp API and prepares its configured database.
/// </summary>
static internal class Program
{
    /// <summary>
    /// Prepares the database before the API starts accepting requests.
    /// </summary>
    static public void Main(string[] Args)
    {
        WebApplicationBuilder Builder = WebApplication.CreateBuilder(Args);
        bool UseLocalSample = Builder.Environment.IsDevelopment()
            && Builder.Configuration.GetValue<bool>("MiniErp:UseLocalSampleDatabase")
            && string.IsNullOrWhiteSpace(Builder.Configuration.GetConnectionString("MiniErp"));
        DbConnectionInfo Connection = PrepareDatabase(Builder.Configuration, UseLocalSample);
        AppUserAccounts Accounts = null;
        if (Connection != null)
        {
            Accounts = ConfigureServices(Builder, Connection);
        }

        WebApplication App = Builder.Build();
        App.Use(async (Context, Next) =>
        {
            if (!Context.Request.IsHttps && Context.Request.Path != "/health/ready")
            {
                Context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            Context.Response.Headers.CacheControl = "no-store";
            await Next(Context);
        });
        App.MapGet("/health/ready", () => Results.NoContent());
        WebApiSetup.Map(App, "MiniErp", "Mini ERP", () => Accounts, UseLocalSample);
        if (Connection != null)
        {
            ApiEndpoints.Map(App, UseLocalSample);
        }
        else
        {
            App.MapGet("/api/startup", () =>
            {
                StartupInfo Info = StartupInfo.Resolve(true, null, false);
                return Results.Json(Info, Json.CreateJsonOptions(Formatted: false));
            });
        }
        App.Run();
    }

    /// <summary>
    /// Configures authentication, key persistence, and remote operations.
    /// </summary>
    static AppUserAccounts ConfigureServices(WebApplicationBuilder Builder, DbConnectionInfo Connection)
    {
        RemOp.Initialize();
        ReadModelOperation.Register();
        RemoteOperations.Register(typeof(DocumentCalculateOperation));
        RemoteOperations.Register(typeof(DocumentPostOperation));
        RemoteOperations.Register(typeof(DocumentTransformOperation));
        RemoteOperations.Register(typeof(GetDesktopRegistryOperation));
        RemoteOperations.Register(typeof(ToggleLogSqlOperation));
        RemoteOperations.Register(typeof(LoadSettingsOperation));
        RemoteOperations.Register(typeof(SaveSettingsOperation));
        RemoteOperations.Register(typeof(GetConnectionInfoOperation));
        RemoteOperations.Register(typeof(GetStringResourcesOperation));
        RemoteOperations.Register(typeof(LoadResourceTranslationsOperation));
        RemoteOperations.Register(typeof(SaveResourceTranslationOperation));
        RemoteOperations.Register(typeof(DeleteResourceTranslationOperation));
        RemoteOperations.Register(typeof(CreateUserOperation));
        RemoteOperations.Register(typeof(ResetPasswordOperation));
        RemoteOperations.Register(typeof(ChangePasswordOperation));
        AppSettings.RegisterDesktopPreferences();
        AppUserAccounts Accounts = new(Connection);
        WebApiSetup.Bootstrap(Builder.Configuration, "MiniErp", Accounts);

        Builder.Services.AddSingleton(Connection);
        Builder.Services.AddSingleton(Accounts);
        Builder.Services.AddSingleton<ApiSessions>();
        Builder.Services.AddHostedService<SessionCleanupWorker>();
        Builder.Services.ConfigureHttpJsonOptions(Options =>
        {
            Options.SerializerOptions.PropertyNamingPolicy = null;
            Options.SerializerOptions.DictionaryKeyPolicy = null;
        });
        IDataProtectionBuilder Protection = Builder.Services.AddDataProtection().SetApplicationName("MiniErp.WebApi");
        Builder.Services.Configure<KeyManagementOptions>(Options => Options.XmlRepository = new DatabaseKeyRepository(Connection));
        string CertificatePath = Builder.Configuration["MiniErp:KeyCertificatePath"];
        if (!string.IsNullOrWhiteSpace(CertificatePath))
        {
            Protection.ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                CertificatePath, Builder.Configuration["MiniErp:KeyCertificatePassword"]));
        }
        return Accounts;
    }

    /// <summary>
    /// Connects to the configured database and applies the system and MiniErp schemas.
    /// </summary>
    static DbConnectionInfo PrepareDatabase(IConfiguration Configuration, bool UseLocalSample)
    {
        string ConnectionString = Configuration.GetConnectionString("MiniErp");
        if (UseLocalSample)
        {
            string LocalData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            string Folder = Path.Combine(LocalData, "MiniErp.WebApi");
            Directory.CreateDirectory(Folder);
            ConnectionString = new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(Folder, "mini-erp-sample.db3"),
                ForeignKeys = true,
            }.ToString();
        }
        else if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return null;
        }

        Sys.Initialize();
        Db.Initialize();
        MiniErpLib.Initialize();
        DbConnectionInfo Connection = new()
        {
            Name = DbConfig.DefaultConnectionName,
            DbServerType = UseLocalSample ? DbServerType.Sqlite : Configuration.GetValue("MiniErp:DbServerType", DbServerType.Sqlite),
            ConnectionString = ConnectionString,
        };
        Db.Connections.Add(Connection);
        SqlProvider Provider = Connection.GetSqlProvider();
        if (Provider.CanCreateDatabases && !Provider.DatabaseExists(Connection))
        {
            Provider.CreateDatabase(Connection);
        }

        Provider.EnsureConnection(Connection);
        SystemSchema.Register(Connection.Name).Execute();
        Registry.RegisterSchemas(Connection.Name, IncludeWebApi: true).Execute();
        Registry.RegisterDescriptors();
        return Connection;
    }
}
