namespace DesktopTemplateApp;

/// <summary>
/// Connects the Avalonia application lifecycle to the demo host.
/// </summary>
public partial class App : Application
{
    // ● overrides
    /// <summary>
    /// Loads the Fluent and Tripous styles.
    /// </summary>
    public override void Initialize() => AvaloniaXamlLoader.Load(this);
    /// <summary>
    /// Shows the startup window and delegates initialization to the host.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime Desktop)
        {
            StartupMainWindow Startup = new();
            Ui.MainWindow = Startup;
            Desktop.MainWindow = Startup;
            Startup.Opened += async (_, _) =>
                await Dispatcher.UIThread.InvokeAsync(() => AppHost.Start(Desktop), DispatcherPriority.Background);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
