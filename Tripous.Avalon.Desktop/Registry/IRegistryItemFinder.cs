namespace Tripous.Avalon.Desktop;

/// <summary>
/// Resolves the definitions used by a desktop data form.
/// </summary>
public interface IRegistryItemFinder
{
    /// <summary>
    /// Finds a form by name, or returns null.
    /// </summary>
    FormDef FindForm(string Name);
    /// <summary>
    /// Finds a module by name, or returns null.
    /// </summary>
    ModuleDef FindModule(string Name);
    /// <summary>
    /// Finds a lookup by name, or returns null.
    /// </summary>
    LookupDef FindLookup(string Name);
    /// <summary>
    /// Finds a locator by name, or returns null.
    /// </summary>
    LocatorDef FindLocator(string Name);
}
