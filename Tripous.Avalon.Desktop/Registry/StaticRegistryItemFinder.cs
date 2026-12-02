namespace Tripous.Avalon.Desktop;

/// <summary>
/// Resolves definitions from the registries used by direct desktop applications.
/// </summary>
internal sealed class StaticRegistryItemFinder : IRegistryItemFinder
{
    /// <inheritdoc />
    public FormDef FindForm(string Name)
    {
        return DesktopRegistry.Forms.Find(Name);
    }
    /// <inheritdoc />
    public ModuleDef FindModule(string Name)
    {
        return DataRegistry.Modules.Find(Name);
    }
    /// <inheritdoc />
    public LookupDef FindLookup(string Name)
    {
        return DataRegistry.Lookups.Find(Name);
    }
    /// <inheritdoc />
    public LocatorDef FindLocator(string Name)
    {
        return DataRegistry.Locators.Find(Name);
    }

    /// <summary>
    /// Gets the finder for the default desktop registries.
    /// </summary>
    internal static StaticRegistryItemFinder Instance { get; } = new();
}
