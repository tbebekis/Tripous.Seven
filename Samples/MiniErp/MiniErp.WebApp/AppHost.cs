

namespace MiniErp.WebApp;

/// <summary>
/// Coordinates startup for the direct MiniErp web application.
/// </summary>
static internal class AppHost
{
    // ● private
    /// <summary>
    /// Registers the authentication cookie and request-scoped MiniErp session.
    /// </summary>
    static void ConfigureAuthentication(IServiceCollection Services)
    {
        Services.AddScoped<WebSession>();
        Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(Options =>
        {
            Options.LoginPath = "/";
            Options.Cookie.Name = "MiniErp.WebApp.Session";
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
        UserLevel SecurityLevel = UserLevel.None, bool IsReadOnly = false, string JsFormClassType = "app.ItemForm")
    {
        WebFormDef Form = WebDeskRegistry.AddForm(Name, TitleKey: Title, Module: Module, Group: Group,
            ViewName: "/Views/WebForms/WebDataForm.cshtml", IsReadOnly: IsReadOnly, SecurityLevel: SecurityLevel);
        Form.JsFormClassType = JsFormClassType;
        Form.JavaScriptFiles.Add("/js/item-page.js");
        return Form;
    }

    /// <summary>
    /// Registers the workspace forms and commands after the module descriptors are available.
    /// </summary>
    static internal void RegisterWebDesk()
    {
        foreach ((string Name, string Group, bool IsReadOnly) in MiniErpForms.Create())
        {
            ModuleDef Module = DataRegistry.Modules.Get(Name);
            WebFormDef Form = RegisterDataForm(Name, Module.TitleKey, Name, Group, Module.SecurityLevel, IsReadOnly);
            if (typeof(DocumentDataModule).IsAssignableFrom(TypeStore.Find(Module.ClassName)))
            {
                Form.JsFormClassType = "app.DocumentForm";
                Form.JavaScriptFiles.Add("/js/document-form.js");
            }

            if (Name == "SysAppUsers")
            {
                Form.JsFormClassType = "app.AppUsersForm";
                Form.JavaScriptFiles.Add("/js/app-users-form.js");
            }
        }

        WebFormDef Settings = WebDeskRegistry.AddForm("ApplicationSettingsDialog", TitleKey: "Application Settings",
            ViewName: "/Views/WebForms/ApplicationSettingsDialog.cshtml", Group: "System");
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
            ViewName: "/Views/WebForms/ConnectionInfoDialog.cshtml", Group: "System", SecurityLevel: UserLevel.Admin);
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

        foreach (CommandDef Command in MiniErpCommands.Create())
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
        Database.Initialize();
        AppSettings.RegisterDesktopPreferences();
        Tripous.RemoteOps.RemOp.Initialize();
        RemoteOperations.Register(typeof(MiniErp.WebApi.DocumentCalculateOperation));
        RemoteOperations.Register(typeof(MiniErp.WebApi.DocumentPostOperation));
        RemoteOperations.Register(typeof(MiniErp.WebApi.DocumentTransformOperation));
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
