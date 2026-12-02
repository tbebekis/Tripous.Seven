namespace DesktopTemplateApp;

/// <summary>
/// Defines the first schema version for the application tables in Schema.sql.
/// </summary>
public class SchemaVersion1 : SchemaVersionDef
{
    // ● overridables
    /// <summary>
    /// Registers application tables in dependency order.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        // Add one registration method per table defined in Schema.sql.
    }

    // ● properties
    /// <summary>
    /// Gets the first application schema version number.
    /// </summary>
    public override int VersionNumber => 1;
}
