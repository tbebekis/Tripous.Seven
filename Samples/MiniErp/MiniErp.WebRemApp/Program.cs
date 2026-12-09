namespace MiniErp.WebRemApp;

/// <summary>
/// Starts the remote MiniErp web client.
/// </summary>
static internal class Program
{
    /// <summary>
    /// Configures the browser session and the HTTPS client used to reach MiniErp.WebApi.
    /// </summary>
    static public void Main(string[] Args)
    {
        WebApplicationBuilder Builder = WebApplication.CreateBuilder(Args);
        string Address = Builder.Configuration["MiniErpApi:BaseUrl"];
        if (!Uri.TryCreate(Address, UriKind.Absolute, out Uri ApiAddress) || ApiAddress.Scheme != Uri.UriSchemeHttps ||
            string.IsNullOrEmpty(ApiAddress.Host) || !string.IsNullOrEmpty(ApiAddress.UserInfo) ||
            !string.IsNullOrEmpty(ApiAddress.Query) || !string.IsNullOrEmpty(ApiAddress.Fragment))
        {
            throw new InvalidOperationException("Configure an HTTPS address for MiniErpApi:BaseUrl in appsettings.json.");
        }

        Builder.Services.AddHttpClient("MiniErp", Http =>
        {
            Http.BaseAddress = new Uri(ApiAddress.AbsoluteUri.TrimEnd('/') + "/");
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
        });

        Builder.Services.AddControllersWithViews();
        Builder.Services.AddMemoryCache();
        Builder.Services.AddAntiforgery(Options => Options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
        Builder.Services.AddScoped<WebSession>();
        Builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(Options =>
        {
            Options.Cookie.Name = "__Host-MiniErpWebRemApp";
            Options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            Options.Cookie.SameSite = SameSiteMode.Lax;
            Options.LoginPath = "/";
            Options.ExpireTimeSpan = WebSession.Lifetime;
            Options.SlidingExpiration = false;
        });
        AjaxOperations Operations = new();
        Operations.Register(typeof(Program).Assembly);
        Builder.Services.AddSingleton(Operations);

        WebApplication App = Builder.Build();
        App.UseHttpsRedirection();
        App.UseAuthentication();
        App.UseAuthorization();
        App.MapStaticAssets();
        App.MapTripousImages();
        App.MapControllerRoute("default", "{controller=Home}/{action=Startup}/{id?}").WithStaticAssets();
        App.Run();
    }
}
