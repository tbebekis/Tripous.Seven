namespace Tripous.Avalon.Desktop;

/// <summary>
/// Holds the definitions available to the signed-in desktop session.
/// Intended for use by both local and remote desktop client applications.
/// </summary>
public sealed class DesktopSessionRegistry : IRegistryItemFinder
{
    // ● private fields
    readonly Dictionary<string, FormDef> fForms;
    readonly Dictionary<string, ModuleDef> fModules;
    readonly Dictionary<string, LookupDef> fLookups;
    readonly Dictionary<string, LocatorDef> fLocators;

    // ● constructor
    /// <summary>
    /// Indexes the independently loaded definitions.
    /// </summary>
    DesktopSessionRegistry(DesktopRegistryPacket Packet)
    {
        fForms = Packet.Forms.ToDictionary(Item => Item.Name, StringComparer.OrdinalIgnoreCase);
        fModules = Packet.Modules.ToDictionary(Item => Item.Name, StringComparer.OrdinalIgnoreCase);
        fLookups = Packet.Lookups.ToDictionary(Item => Item.Name, StringComparer.OrdinalIgnoreCase);
        fLocators = Packet.Locators.ToDictionary(Item => Item.Name, StringComparer.OrdinalIgnoreCase);
        foreach (ModuleDef Module in Packet.Modules)
        {
            Module.UpdateReferences();
        }
        foreach (LocatorDef Locator in Packet.Locators)
        {
            Locator.UpdateReferences();
        }
        foreach (FormDef Form in Packet.Forms)
        {
            Form.UpdateReferences();
            if (!string.IsNullOrWhiteSpace(Form.Module) && FindModule(Form.Module) == null)
            {
                throw new InvalidOperationException($"Module '{Form.Module}' was not found for form '{Form.Name}'.");
            }
        }
    }

    // ● static public
    /// <summary>
    /// Loads the session definitions from a JSON packet.
    /// </summary>
    static public DesktopSessionRegistry LoadJson(string Text)
    {
        DesktopRegistryPacket Packet = Json.Deserialize<DesktopRegistryPacket>(Text)
            ?? throw new InvalidOperationException("The desktop registry packet is empty.");
        return new DesktopSessionRegistry(Packet);
    }

    // ● public
    /// <inheritdoc />
    public FormDef FindForm(string Name)
    {
        return string.IsNullOrWhiteSpace(Name) ? null : fForms.GetValueOrDefault(Name);
    }
    /// <inheritdoc />
    public ModuleDef FindModule(string Name)
    {
        return string.IsNullOrWhiteSpace(Name) ? null : fModules.GetValueOrDefault(Name);
    }
    /// <inheritdoc />
    public LookupDef FindLookup(string Name)
    {
        return string.IsNullOrWhiteSpace(Name) ? null : fLookups.GetValueOrDefault(Name);
    }
    /// <inheritdoc />
    public LocatorDef FindLocator(string Name)
    {
        return string.IsNullOrWhiteSpace(Name) ? null : fLocators.GetValueOrDefault(Name);
    }

    // ● properties
    /// <summary>
    /// Gets the forms in registration order.
    /// </summary>
    public IEnumerable<FormDef> Forms
    {
        get { return fForms.Values; }
    }
}
