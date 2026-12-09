using Avalonia;
using RegBuilder.Lib;

namespace RegBuilder;

static internal class Program
{
    /// <summary>
    /// Opens the Avalonia UI or runs the settings file in the terminal.
    /// </summary>
    [STAThread]
    static public int Main(string[] Args)
    {
        if (Args.Length == 0)
        {
            return AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(Args);
        }

        if (Args.Length == 1 && Args[0] is "--help" or "-h")
        {
            Console.WriteLine("Usage: RegBuilder [settings.json]");
            return 0;
        }

        if (Args.Length != 1)
        {
            Console.Error.WriteLine("Usage: RegBuilder [settings.json]");
            return 2;
        }

        try
        {
            foreach (string Path in SettingsGeneration.Run(Args[0]).Keys)
            {
                Console.WriteLine(Path);
            }
            return 0;
        }
        catch (Exception Error)
        {
            Console.Error.WriteLine(Error.Message);
            return 1;
        }
    }
}
