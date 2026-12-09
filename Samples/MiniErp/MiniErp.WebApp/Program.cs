namespace MiniErp.WebApp;

/// <summary>
/// Provides the entry point for the direct MiniErp web application.
/// </summary>
static internal class Program
{
    // ● static public
    /// <summary>
    /// Starts the web application host.
    /// </summary>
    static public void Main(string[] Args)
    {
        AppHost.Run(Args);
    }
}
