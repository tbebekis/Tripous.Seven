namespace DesktopTemplateApp;

/// <summary>
/// Coordinates application startup, database connection setup, and the main window.
/// </summary>
static public partial class AppHost
{
    // ● private fields
#if DEBUG
    const string fUseUsers = "UseUsers";
#endif
    static readonly CommandRegistry fCommands = new();
    static UserContext fUserContext;
    static MainWindow fMainWindow;
    static AppFormPagerHandler fContentHandler;
    static ComboBox cboTheme;
    static CommandDef[] fSidebarGroups;
    static CommandDef[] fToolbarCommands;

    // ● static public
    /// <summary>
    /// Writes an application message to the desktop log.
    /// </summary>
    static public void Log(string Text)
    {
        if (LogBox.IsInitialized)
            LogBox.AppendLine(Text);
        else
            System.Diagnostics.Trace.WriteLine(Text);
    }
}
