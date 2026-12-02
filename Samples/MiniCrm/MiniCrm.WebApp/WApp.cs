namespace MiniCrm.WebApp;

/// <summary>
/// Coordinates startup for the direct MiniCrm web application.
/// </summary>
static internal class WApp
{
    // ● static public
    /// <summary>
    /// Builds the MVC host and serves the startup page and shared web assets.
    /// </summary>
    static public void Run(string[] Args)
    {
        WebApplicationBuilder Builder = WebApplication.CreateBuilder(Args);
        Builder.Services.AddControllersWithViews();

        WebApplication App = Builder.Build();
        App.MapStaticAssets();
        App.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Startup}/{id?}")
            .WithStaticAssets();
        App.Run();
    }
}
