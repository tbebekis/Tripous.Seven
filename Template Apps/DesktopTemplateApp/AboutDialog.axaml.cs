namespace DesktopTemplateApp;

/// <summary>
/// Displays the demo version, project links, and credits.
/// </summary>
public partial class AboutDialog : Window
{
    // ● private
    void CloseClick(object Sender, Avalonia.Interactivity.RoutedEventArgs Args) => Close();

    // ● constructor
    /// <summary>
    /// Creates the dialog and reads the version from the running demo assembly.
    /// </summary>
    public AboutDialog()
    {
        InitializeComponent();
        string Version = typeof(AboutDialog).Assembly.GetName().Version.ToString(2);
        lblVersion.Text = $"Desktop Template App v{Version}";
    }
}
