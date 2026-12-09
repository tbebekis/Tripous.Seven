namespace RegBuilder.Sample;

/// <summary>
/// Provides the desktop shell for the resource reservations sample.
/// </summary>
public partial class App : Application
{
    // ● public
    /// <summary>
    /// Loads the application styles.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }
    /// <summary>
    /// Sets the main window for the classic desktop lifetime.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime Desktop)
        {
            StartupMainWindow Startup = new();
            Desktop.MainWindow = Startup;
            Startup.Opened += async (_, _) => await AppHost.Start(Desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
