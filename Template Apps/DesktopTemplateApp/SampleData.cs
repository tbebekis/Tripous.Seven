namespace DesktopTemplateApp;

/// <summary>
/// Provides an entry point for optionally installing application sample data.
/// </summary>
static public class SampleData
{
    // ● static public
    /// <summary>
    /// Runs after the application schema is ready.
    /// </summary>
    static public void Load(DbConnectionInfo Connection)
    {
        // Add initial rows and an installation marker in one transaction when needed.
    }
}
