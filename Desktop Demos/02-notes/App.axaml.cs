namespace Notes;

/// <summary>
/// Represents the Avalonia application.
/// </summary>
public partial class App : Application
{
    // ● public
    /// <summary>
    /// Initializes application resources.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
    /// <summary>
    /// Completes application startup.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime Desktop)
        {
            Desktop.MainWindow = AppHost.StartupMainWindow;
            StartupMainWindow Startup = AppHost.StartupMainWindow;
            Startup.Opened += StartupOpened;

            async void StartupOpened(object Sender, EventArgs Args)
            {
                Startup.Opened -= StartupOpened;
                await Dispatcher.UIThread.InvokeAsync(() => AppHost.Start(Desktop), DispatcherPriority.Background);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}
