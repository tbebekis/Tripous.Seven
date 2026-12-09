namespace TemplateWebApi;

/// <summary>
/// Coordinates startup and configuration for the TemplateApplication Web API.
/// </summary>
static internal class AppHost
{
    // ● private
    /// <summary>
    /// Registers TemplateApplication remote operations.
    /// </summary>
    static void RegisterOperations()
    {
        RemOp.Initialize();
        RemoteOperations.Register(typeof(ChangePasswordOperation));
        RemoteOperations.Register(typeof(ResetPasswordOperation));
        RemoteOperations.Register(typeof(CreateUserOperation));
        RemoteOperations.Register(typeof(ToggleLogSqlOperation));
        RemoteOperations.Register(typeof(LoadSettingsOperation));
        RemoteOperations.Register(typeof(SaveSettingsOperation));
        RemoteOperations.Register(typeof(GetDesktopRegistryOperation));
        RemoteOperations.Register(typeof(GetConnectionInfoOperation));
        RemoteOperations.Register(typeof(GetStringResourcesOperation));
        RemoteOperations.Register(typeof(LoadResourceTranslationsOperation));
        RemoteOperations.Register(typeof(SaveResourceTranslationOperation));
        RemoteOperations.Register(typeof(DeleteResourceTranslationOperation));
    }
    /// <summary>
    /// Registers the API services and configures the shared Data Protection key ring.
    /// </summary>
    static void ConfigureServices(WebApplicationBuilder Builder)
    {
        RegisterOperations();
        AppSettings.RegisterDesktopPreferences();
        AppDb Database = new(Builder.Configuration, Builder.Environment);
        Database.Initialize();
        Builder.Services.AddSingleton(Database);
        Builder.Services.AddSingleton(_ => Database.GetReadyConnection()
            ?? throw new InvalidOperationException("The application database is not ready."));
        Builder.Services.AddSingleton(_ => Database.GetAccounts()
            ?? throw new InvalidOperationException("The application database is not ready."));
        Builder.Services.AddSingleton<ApiSessions>();
        Builder.Services.AddHostedService<SessionCleanupWorker>();
        Builder.Services.ConfigureHttpJsonOptions(Options =>
        {
            Options.SerializerOptions.PropertyNamingPolicy = null;
            Options.SerializerOptions.DictionaryKeyPolicy = null;
        });
        IDataProtectionBuilder Protection = Builder.Services.AddDataProtection().SetApplicationName("TemplateWebApi");
        Builder.Services.Configure<KeyManagementOptions>(Options => Options.XmlRepository = new DatabaseKeyRepository(Database));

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

        string CertificatePath = Builder.Configuration["TemplateApplication:KeyCertificatePath"];
        if (!string.IsNullOrWhiteSpace(CertificatePath))
        {
            Protection.ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12FromFile(
                CertificatePath, Builder.Configuration["TemplateApplication:KeyCertificatePassword"]));
        }
    }
    /// <summary>
    /// Configures HTTPS enforcement and maps the API routes.
    /// </summary>
    static void Configure(WebApplication App)
    {
        AppDb Database = App.Services.GetRequiredService<AppDb>();
        App.Use(async (Context, Next) =>
        {
            if (!Context.Request.IsHttps)
            {
                Context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            Context.Response.Headers.CacheControl = "no-store";
            PathString Path = Context.Request.Path;
            if (Path.StartsWithSegments("/api") && !Path.StartsWithSegments("/api/startup")
                && Database.GetReadyConnection() == null)
            {
                Context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return;
            }

            await Next(Context);
        });
        App.MapGet("/", ApiHomePage.Show);
        App.MapGet("/health/ready", () =>
        {
            return Results.NoContent();
        });
        ApiEndpoints.Map(App);
    }

    // ● static internal
    /// <summary>
    /// Resolves startup after the API has prepared its database.
    /// </summary>
    static internal StartupInfo GetStartupInfo(AppUserAccounts Accounts, UserContext Context)
    {
        StartupInfo Info = StartupInfo.Resolve(Accounts == null, Accounts?.HasUsers(), Context != null);
        if (Info.Step == StartupStep.RequiresLogin)
        {
            return Info with { SupportedCultures = AppDb.LoadLoginCultures() };
        }

        return Info;
    }

    // ● static public
    /// <summary>
    /// Builds and runs the TemplateApplication Web API host.
    /// </summary>
    static public void Run(string[] Args)
    {
        Logger.Initialize();
        FileLogListener LogListener = new(DefaultFileName: "TemplateWebApi");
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
