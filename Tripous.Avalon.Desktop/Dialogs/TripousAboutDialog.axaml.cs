namespace Tripous.Avalon.Desktop;

/// <summary>
/// Shows information about an application built with Tripous.Seven.
/// </summary>
public partial class TripousAboutDialog : Window
{
    // ● private
    /// <summary>
    /// Closes the dialog.
    /// </summary>
    void CloseClick(object Sender, Avalonia.Interactivity.RoutedEventArgs Args)
    {
        Close();
    }

    // ● constructor
    /// <summary>
    /// Initializes the dialog controls.
    /// </summary>
    public TripousAboutDialog()
    {
        InitializeComponent();
    }

    // ● static public
    /// <summary>
    /// Opens an About dialog using the application’s assembly version.
    /// </summary>
    static public Task ShowAsync(Window Owner, string ApplicationName, string Description)
    {
        string Version = Sys.GetAssemblyReleaseVersion(System.Reflection.Assembly.GetEntryAssembly());
        TripousAboutDialog Dialog = new() { Title = $"About {ApplicationName}" };
        Dialog.lblApplication.Text = string.IsNullOrEmpty(Version) ? ApplicationName : $"{ApplicationName} v{Version}";
        Dialog.lblDescription.Text = Description;
        return Dialog.ShowDialog(Owner);
    }
}
