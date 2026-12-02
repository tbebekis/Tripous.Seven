namespace MiniCrm.WebApp;

/// <summary>
/// Provides the entry point for the direct MiniCrm web application.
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
