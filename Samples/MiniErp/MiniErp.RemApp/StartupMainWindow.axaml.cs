namespace MiniErp.RemApp;

/// <summary>
/// Shows the application title and connection status before sign-in.
/// </summary>
public partial class StartupMainWindow : Window
{
    /// <summary>
    /// Loads the startup layout.
    /// </summary>
    public StartupMainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Displays the current startup step.
    /// </summary>
    internal void SetStatus(string Text)
    {
        lblStatus.Text = Text;
    }
}
