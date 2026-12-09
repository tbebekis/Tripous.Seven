namespace RemoteDesktopTemplateApp;

/// <summary>
/// Loads Avalonia resources and hands desktop startup to the application host.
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
    /// Starts the desktop shell when Avalonia is ready.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime Desktop)
        {
            AppHost.Start(Desktop);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
