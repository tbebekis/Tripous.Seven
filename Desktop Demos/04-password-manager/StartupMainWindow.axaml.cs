namespace PasswordManager;

/// <summary>
/// Shows the application title while the host initializes.
/// Owns the startup dialogs until the main window is available.
/// </summary>
public partial class StartupMainWindow : Window
{
    // ● constructor
    /// <summary>
    /// Creates the maximized startup window.
    /// </summary>
    public StartupMainWindow()
    {
        InitializeComponent();
    }
}
