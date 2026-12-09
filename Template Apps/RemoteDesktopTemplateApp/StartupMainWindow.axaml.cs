namespace RemoteDesktopTemplateApp;

/// <summary>
/// Shows the application title and API connection status at startup.
/// </summary>
public partial class StartupMainWindow : Window
{
    // ● constructor
    /// <summary>
    /// Loads the startup window and its connection message.
    /// </summary>
    public StartupMainWindow()
    {
        InitializeComponent();
    }

    // ● public methods
    /// <summary>
    /// Updates the connection message displayed by the startup window.
    /// </summary>
    internal void SetStatus(string Text)
    {
        lblStatus.Text = Text;
    }
}
