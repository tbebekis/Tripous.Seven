using Samples.SharedWebLib;

namespace MiniErp.WebApi;

/// <summary>
/// Starts the MiniErp API and prepares its configured database.
/// </summary>
static internal class Program
{
    /// <summary>
    /// Starts the API with a configured database or offers local setup.
    /// </summary>
    static public void Main(string[] Args)
    {
        WebApplicationBuilder Builder = WebApplication.CreateBuilder(Args);
        AppDb Database = new(Builder.Configuration);
        Database.Initialize();
        ConfigureServices(Builder, Database);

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
        WebApiSetup.Map(App, "MiniErp", "Mini ERP", Database.GetAccounts);
        ApiEndpoints.Map(App);
        App.Run();
    }

    /// <summary>
    /// Configures authentication, key persistence, and remote operations.
    /// </summary>
    static void ConfigureServices(WebApplicationBuilder Builder, AppDb Database)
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
        Builder.Services.AddSingleton(Database);
        Builder.Services.AddSingleton(_ => Database.GetReadyConnection()
            ?? throw new InvalidOperationException("The Mini ERP database is not ready."));
        Builder.Services.AddSingleton(_ => Database.GetAccounts()
            ?? throw new InvalidOperationException("The Mini ERP database is not ready."));
        Builder.Services.AddSingleton(Services => new ApiSessions(
            Services.GetRequiredService<DbConnectionInfo>(),
            Services.GetRequiredService<IDataProtectionProvider>(), "MiniErp"));
        Builder.Services.AddHostedService<SessionCleanupWorker>();
        Builder.Services.ConfigureHttpJsonOptions(Options =>
        {
            Options.SerializerOptions.PropertyNamingPolicy = null;
            Options.SerializerOptions.DictionaryKeyPolicy = null;
        });
        IDataProtectionBuilder Protection = Builder.Services.AddDataProtection().SetApplicationName("MiniErp.WebApi");
        Builder.Services.Configure<KeyManagementOptions>(Options => Options.XmlRepository = new DatabaseKeyRepository(Database.GetReadyConnection));

        if (Database.GetReadyConnection() == null)
        {
            // During first run, the first session loads the key ring after the database schema is ready.
            ServiceDescriptor Preload = Builder.Services.FirstOrDefault(Service =>
                Service.ServiceType == typeof(IHostedService)
                && Service.ImplementationType?.FullName == "Microsoft.AspNetCore.DataProtection.Internal.DataProtectionHostedService");
            if (Preload != null)
            {
                Builder.Services.Remove(Preload);
            }
        }

        string CertificatePath = Builder.Configuration["MiniErp:KeyCertificatePath"];
        if (!string.IsNullOrWhiteSpace(CertificatePath))
        {
            Protection.ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                CertificatePath, Builder.Configuration["MiniErp:KeyCertificatePassword"]));
        }
    }
}
