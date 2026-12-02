using Tripous.Web;

namespace MiniCrm.WebApp;

/// <summary>
/// Coordinates startup for the direct MiniCrm web application.
/// </summary>
static internal class AppHost
{
    // ● private
    /// <summary>
    /// Registers the authentication cookie and request-scoped MiniCrm session.
    /// </summary>
    static void ConfigureAuthentication(IServiceCollection Services)
    {
        Services.AddScoped<WebSession>();
        Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(Options =>
        {
            Options.LoginPath = "/";
            Options.Cookie.Name = "MiniCrm.WebApp.Session";
            Options.Cookie.HttpOnly = true;
            Options.Cookie.SameSite = SameSiteMode.Lax;
            Options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            Options.ExpireTimeSpan = TimeSpan.FromHours(8);
            Options.SlidingExpiration = false;
            Options.Events.OnValidatePrincipal = WebSession.ValidatePrincipalAsync;
        });
        Services.AddAuthorization();
        Services.AddAntiforgery(Options =>
        {
            Options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
    }

    // ● static public
    /// <summary>
    /// Resolves the next startup step for the current browser.
    /// </summary>
    static internal StartupInfo GetStartupInfo(AppDb Database, bool SignedIn)
    {
        AppUserAccounts Accounts = Database.GetAccounts();
        StartupInfo Info = StartupInfo.Resolve(Accounts == null, Accounts?.HasUsers(), SignedIn);
        if (Info.Step == StartupStep.RequiresLogin)
        {
            Info = Info with { SupportedCultures = AppDb.LoadLoginCultures() };
        }

        return Info;
    }

    /// <summary>
    /// Builds the MVC host and serves the startup page and shared web assets.
    /// </summary>
    static public void Run(string[] Args)
    {
        WebApplicationBuilder Builder = WebApplication.CreateBuilder(Args);
        AppDb Database = new(Builder.Configuration, Builder.Environment);
        Database.Initialize();
        Tripous.RemoteOps.RemOp.Initialize();
        Tripous.WebDesk.WebDeskRegistry.AddForm("Customers", TitleKey: "Customers", Module: "Customer",
            ViewName: "/Views/WebForms/WebDataForm.cshtml", Group: "CRM");
        Tripous.WebDesk.WebDeskRegistry.AddForm("Contacts", TitleKey: "Contacts", Module: "Contact",
            ViewName: "/Views/WebForms/WebDataForm.cshtml", Group: "CRM");
        Tripous.WebDesk.AjaxOperations AjaxRegistry = new();
        AjaxRegistry.Register(typeof(Tripous.WebDesk.AjaxOperations).Assembly);
        AjaxRegistry.Register(typeof(AppHost).Assembly);
        Builder.Services.AddSingleton(AjaxRegistry);
        Builder.Services.AddSingleton(Database);
        Builder.Services.AddControllersWithViews();
        ConfigureAuthentication(Builder.Services);

        WebApplication App = Builder.Build();
        App.UseHttpsRedirection();
        App.UseAuthentication();
        App.UseAuthorization();
        App.MapStaticAssets();
        App.MapTripousImages();
        App.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Startup}/{id?}")
            .WithStaticAssets();
        App.Run();
    }
}
