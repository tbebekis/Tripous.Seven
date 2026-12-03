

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

    /// <summary>
    /// Registers a browser form independently of database provisioning.
    /// </summary>
    static WebFormDef RegisterDataForm(string Name, string Title, string Module, string Group,
        UserLevel SecurityLevel = UserLevel.None, bool IsReadOnly = false, string JsFormClassType = "tp.WebDataForm")
    {
        WebFormDef Form = WebDeskRegistry.AddForm(Name, TitleKey: Title, Module: Module, Group: Group,
            ViewName: "/Views/WebForms/WebDataForm.cshtml", IsReadOnly: IsReadOnly, SecurityLevel: SecurityLevel);
        Form.JsFormClassType = JsFormClassType;
        return Form;
    }

    /// <summary>
    /// Registers the workspace forms and commands before the database is prepared.
    /// </summary>
    static void RegisterWebDesk()
    {
        WebFormDef Users = RegisterDataForm("SysAppUsers", "Application users", "SysAppUsers", "System", UserLevel.Admin, JsFormClassType: "app.AppUsersForm");
        Users.JavaScriptFiles.Add("/js/app-users-form.js");
        RegisterDataForm("SysLang", "Languages", "SysLang", "System", UserLevel.Admin);
        RegisterDataForm("SysLog", "System log", "SysLog", "System", UserLevel.Admin, IsReadOnly: true);
        RegisterDataForm("SysNumberSeries", "Number Series", "SysNumberSeries", "Setup", UserLevel.Admin);
        RegisterDataForm("ActivityTypes", "Activity Types", "ActivityType", "Setup");
        RegisterDataForm("Customers", "Customers", "Customer", "CRM");
        RegisterDataForm("Contacts", "Contacts", "Contact", "CRM");
        RegisterDataForm("Activities", "Activities", "Activity", "CRM");

        WebFormDef Settings = WebDeskRegistry.AddForm("ApplicationSettingsDialog", TitleKey: "Application Settings",
            ViewName: "/Views/WebForms/ApplicationSettingsDialog.cshtml", Group: "General");
        Settings.IsCustom = true;
        Settings.JsFormClassType = "app.AppSettingsDialog";
        Settings.DefaultDisplayMode = CommandDisplayMode.Dialog;
        Settings.JavaScriptFiles.Add("/js/application-settings.js");
        Settings.CssFiles.Add("/css/application-settings.css");

        WebFormDef Password = WebDeskRegistry.AddForm("ChangePasswordDialog", TitleKey: "Change Password",
            ViewName: "/Views/WebForms/ChangePasswordDialog.cshtml", Group: "General");
        Password.IsCustom = true;
        Password.JsFormClassType = "app.ChangePasswordDialog";
        Password.DefaultDisplayMode = CommandDisplayMode.Dialog;
        Password.JavaScriptFiles.Add("/js/change-password.js");
        Password.CssFiles.Add("/css/change-password.css");

        WebFormDef Connection = WebDeskRegistry.AddForm("ConnectionInfoDialog", TitleKey: "Connection Info",
            ViewName: "/Views/WebForms/ConnectionInfoDialog.cshtml", Group: "Setup", SecurityLevel: UserLevel.Admin);
        Connection.IsCustom = true;
        Connection.JsFormClassType = "app.ConnectionInfoDialog";
        Connection.DefaultDisplayMode = CommandDisplayMode.Dialog;
        Connection.JavaScriptFiles.Add("/js/connection-info.js");
        Connection.CssFiles.Add("/css/connection-info.css");

        WebFormDef Resources = WebDeskRegistry.AddForm("StringResources", TitleKey: "String Resources",
            ViewName: "/Views/WebForms/StringResources.cshtml", Group: "System", SecurityLevel: UserLevel.Admin);
        Resources.IsCustom = true;
        Resources.JsFormClassType = "app.StringResourcesForm";
        Resources.JavaScriptFiles.Add("/js/string-resources.js");
        Resources.CssFiles.Add("/css/string-resources.css");

        foreach (CommandDef Command in MiniCrmCommands.Create())
        {
            WebDeskRegistry.Commands.Add(Command);
        }
        WebDeskRegistry.AddFormCommands();
        WebDeskRegistry.CheckCommands();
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
        RegisterWebDesk();
        Database.Initialize();
        MiniCrmSettings.RegisterDesktopPreferences();
        Tripous.RemoteOps.RemOp.Initialize();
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
