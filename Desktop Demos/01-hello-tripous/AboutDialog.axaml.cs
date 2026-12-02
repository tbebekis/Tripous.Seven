using Avalonia.Input;
using Avalonia.Threading;
using Tripous.Avalon.Desktop;

namespace HelloTripous;

/// <summary>
/// Displays basic information about the sample application.
/// </summary>
public partial class AboutDialog : DialogWindow
{
    // ● protected
    /// <summary>
    /// Handles the window opened event.
    /// </summary>
    /// <param name="e">The event arguments.</param>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        // ● Focus the close button so Enter and Escape work immediately.
        Dispatcher.UIThread.Post(() => btnClose.Focus(NavigationMethod.Tab, KeyModifiers.None), DispatcherPriority.Input);
    }

    // ● constructor
    /// <summary>
    /// Initializes a new instance of the <see cref="AboutDialog"/> class.
    /// </summary>
    public AboutDialog()
    {
        InitializeComponent();
        btnClose.Click += (_, _) => ModalResult = ModalResult.Ok;
    }
}
