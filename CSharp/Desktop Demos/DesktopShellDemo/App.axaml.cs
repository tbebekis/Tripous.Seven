namespace DesktopShellDemo;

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
    /// Sets up global exception handling and the initial desktop window.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime Desktop)
            AppHost.Initialize(Desktop);

        base.OnFrameworkInitializationCompleted();
    }
}
