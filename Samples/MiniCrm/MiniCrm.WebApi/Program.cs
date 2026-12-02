namespace MiniCrm.WebApi;

/// <summary>
/// Provides the entry point for the MiniCrm Web API.
/// </summary>
static internal class Program
{
    // ● static public
    /// <summary>
    /// Starts the application host.
    /// </summary>
    static public void Main(string[] Args)
    {
        AppHost.Run(Args);
    }
}
