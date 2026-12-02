namespace Tripous.Avalon.Desktop;

/// <summary>
/// Carries the definitions used by a desktop session.
/// </summary>
public sealed class DesktopRegistryPacket
{
    /// <summary>
    /// Gets the form definitions.
    /// </summary>
    public FormDef[] Forms { get; init; } = [];
    /// <summary>
    /// Gets the module definitions.
    /// </summary>
    public ModuleDef[] Modules { get; init; } = [];
    /// <summary>
    /// Gets the lookup definitions.
    /// </summary>
    public LookupDef[] Lookups { get; init; } = [];
    /// <summary>
    /// Gets the locator definitions.
    /// </summary>
    public LocatorDef[] Locators { get; init; } = [];

    /// <summary>
    /// Exports the definitions registered during local application startup.
    /// </summary>
    static public string ExportLocalJson()
    {
        DesktopRegistryPacket Packet = new()
        {
            Forms = DesktopRegistry.Forms.ToArray(),
            Modules = DataRegistry.Modules.ToArray(),
            Lookups = DataRegistry.Lookups.ToArray(),
            Locators = DataRegistry.Locators.ToArray(),
        };
        return Json.Serialize(Packet);
    }
}
