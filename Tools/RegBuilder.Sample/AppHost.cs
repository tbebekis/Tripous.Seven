namespace RegBuilder.Sample;

/// <summary>
/// Prepares the sample database and opens the generated forms for the signed-in user.
/// </summary>
static internal partial class AppHost
{
    // ● private fields
    static readonly CommandRegistry fCommands = new();
    static UserContext fSession;
    static DesktopSessionRegistry fRegistry;
    static MainWindow fShell;
    static CommandDef[] fSidebarGroups;
    static CommandDef[] fToolbarCommands;

    // ● static public
    /// <summary>
    /// Writes Tripous messages to the shell log once the shell is open.
    /// </summary>
    static public void Log(string Text)
    {
        if (LogBox.IsInitialized)
        {
            LogBox.AppendLine(Text);
        }
    }
}
