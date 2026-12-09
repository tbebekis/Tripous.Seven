namespace RegBuilder.Sample;

/// <summary>
/// Starts the RegBuilder sample application.
/// </summary>
static public class Program
{
    // ● static public
    /// <summary>
    /// Opens the Avalonia desktop application.
    /// </summary>
    [STAThread]
    static public void Main(string[] Args)
    {
        AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(Args);
    }
}
