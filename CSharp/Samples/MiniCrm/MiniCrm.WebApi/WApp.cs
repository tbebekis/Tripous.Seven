namespace MiniCrm.WebApi;

/// <summary>
/// Coordinates startup and configuration for the MiniCrm Web API.
/// </summary>
static internal class WApp
{
    // ● private
    /// <summary>
    /// Applies the schemas and optionally provisions the first administrator at startup.
    /// </summary>
    static DbConnectionInfo PrepareDatabase(IConfiguration Configuration)
    {
        string ConnectionString = Configuration.GetConnectionString("MiniCrm");
        if (string.IsNullOrWhiteSpace(ConnectionString))
            throw new InvalidOperationException("Configure the MiniCrm database in ConnectionStrings:MiniCrm.");

        Sys.Initialize();
        Db.Initialize();
        RemOp.Initialize();
        RemoteOperations.Register(typeof(ChangePasswordOperation));
        RemoteOperations.Register(typeof(ResetPasswordOperation));
        RemoteOperations.Register(typeof(CreateUserOperation));
        RemoteOperations.Register(typeof(ToggleLogSqlOperation));
        RemoteOperations.Register(typeof(LoadSettingsOperation));
        RemoteOperations.Register(typeof(SaveSettingsOperation));
        RemoteOperations.Register(typeof(GetDesktopRegistryOperation));
        RemoteOperations.Register(typeof(GetStringResourcesOperation));
        RemoteOperations.Register(typeof(LoadResourceTranslationsOperation));
        RemoteOperations.Register(typeof(SaveResourceTranslationOperation));
        RemoteOperations.Register(typeof(DeleteResourceTranslationOperation));
        DbConnectionInfo Connection = new()
        {
            Name = DbConfig.DefaultConnectionName,
            ConnectionString = ConnectionString,
            DbServerType = Configuration.GetValue("MiniCrm:DbServerType", DbServerType.Sqlite),
        };
        Db.Connections.Add(Connection);
        SqlProvider Provider = Connection.GetSqlProvider();
        if (Provider.CanCreateDatabases && !Provider.DatabaseExists(Connection))
            Provider.CreateDatabase(Connection);

        Provider.EnsureConnection(Connection);
        SystemSchema.Register(Connection.Name).Execute();
        Registry.RegisterSchemas(Connection.Name).Execute();
        if (Configuration.GetValue("MiniCrm:LoadSampleData", false))
        {
            SampleData.Load(Connection);
        }

        Registry.RegisterDescriptors();
        MiniCrmSettings.RegisterDesktopPreferences();

        string FirstPassword = Configuration["MiniCrm:Bootstrap:Password"];
        AppUserAccounts Accounts = new(Connection);
        if (!string.IsNullOrEmpty(FirstPassword) && !Accounts.HasUsers())
            Accounts.CreateFirstAdministrator(Configuration["MiniCrm:Bootstrap:UserName"],
                Configuration["MiniCrm:Bootstrap:FullName"], FirstPassword);

        return Connection;
    }
    /// <summary>
    /// Registers the API services and configures the shared Data Protection key ring.
    /// </summary>
    static void ConfigureServices(WebApplicationBuilder Builder)
    {
        DbConnectionInfo Connection = PrepareDatabase(Builder.Configuration);
        Builder.Services.AddSingleton(Connection);
        Builder.Services.AddSingleton(new AppUserAccounts(Connection));
        Builder.Services.AddSingleton<ApiSessions>();
        Builder.Services.AddHostedService<SessionCleanupWorker>();
        Builder.Services.ConfigureHttpJsonOptions(Options =>
        {
            Options.SerializerOptions.PropertyNamingPolicy = null;
            Options.SerializerOptions.DictionaryKeyPolicy = null;
        });
        IDataProtectionBuilder Protection = Builder.Services.AddDataProtection().SetApplicationName("MiniCrm.WebApi");
        Builder.Services.Configure<KeyManagementOptions>(Options => Options.XmlRepository = new DatabaseKeyRepository(Connection));

        string CertificatePath = Builder.Configuration["MiniCrm:KeyCertificatePath"];
        if (!string.IsNullOrWhiteSpace(CertificatePath))
        {
            Protection.ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                CertificatePath, Builder.Configuration["MiniCrm:KeyCertificatePassword"]));
        }
    }
    /// <summary>
    /// Configures HTTPS enforcement and maps the API routes.
    /// </summary>
    static void Configure(WebApplication App)
    {
        App.Use(async (Context, Next) =>
        {
            if (!Context.Request.IsHttps)
            {
                Context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            Context.Response.Headers.CacheControl = "no-store";
            await Next(Context);
        });
        App.MapGet("/health/ready", () =>
        {
            return Results.NoContent();
        });
        ApiEndpoints.Map(App);
    }

    // ● static public
    /// <summary>
    /// Builds and runs the MiniCrm Web API host.
    /// </summary>
    static public void Run(string[] Args)
    {
        Logger.Initialize();
        FileLogListener LogListener = new(DefaultFileName: "MiniCrm.WebApi");
        try
        {
            WebApplicationBuilder Builder = WebApplication.CreateBuilder(Args);
            ConfigureServices(Builder);
            WebApplication App = Builder.Build();
            Configure(App);
            App.Run();
        }
        finally
        {
            LogListener.Unregister();
            Logger.Flush();
        }
    }
}
