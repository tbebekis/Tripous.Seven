namespace DesktopTemplateApp;

/// <summary>
/// Starts the desktop shell demo.
/// </summary>
static public class Program
{
    // ● static public
    /// <summary>
    /// Starts Avalonia with the classic desktop lifetime.
    /// </summary>
    [STAThread]
    static public void Main(string[] Args)
        => AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace().StartWithClassicDesktopLifetime(Args);
}
