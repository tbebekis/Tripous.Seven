namespace MiniCrm.RemApp;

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
        btnExit.Click += (Sender, Args) => Close();
    }

    // ● public methods
    /// <summary>
    /// Shows the connection actions until the user retries or closes the window.
    /// </summary>
    internal async Task WaitForRetryAsync(CancellationToken Cancellation)
    {
        TaskCompletionSource Retry = new(TaskCreationOptions.RunContinuationsAsynchronously);
        void RetryClick(object Sender, Avalonia.Interactivity.RoutedEventArgs Args)
        {
            Retry.TrySetResult();
        }

        btnTryAgain.Click += RetryClick;
        pnlConnectionActions.IsVisible = true;
        btnTryAgain.Focus();
        try
        {
            await Retry.Task.WaitAsync(Cancellation);
        }
        finally
        {
            pnlConnectionActions.IsVisible = false;
            btnTryAgain.Click -= RetryClick;
        }
    }

    /// <summary>
    /// Updates the connection message displayed by the startup window.
    /// </summary>
    internal void SetStatus(string Text)
    {
        lblStatus.Text = Text;
    }
}
