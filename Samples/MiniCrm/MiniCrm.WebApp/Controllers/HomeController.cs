namespace MiniCrm.WebApp;

/// <summary>
/// Serves the browser's first page when it opens MiniCrm.
/// </summary>
public sealed class HomeController : Controller
{
    // ● public
    /// <summary>
    /// Displays the startup page that precedes the signed-in workspace.
    /// </summary>
    [HttpGet]
    public IActionResult Startup()
    {
        return View();
    }
}
