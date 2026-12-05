namespace MiniCrm.Lib;

/// <summary>
/// Base class for manual registry version classes.
/// </summary>
public class RegistryVersion
{
    // ● constructor
    /// <summary>
    /// Initializes a new instance of the <see cref="RegistryVersion"/> class.
    /// </summary>
    public RegistryVersion()
    {
    }

    // ● public
    /// <summary>
    /// Registers modules.
    /// </summary>
    public virtual void RegisterModules()
    {
    }
    /// <summary>
    /// Registers lookup definitions.
    /// </summary>
    public virtual void RegisterLookups()
    {
    }
    /// <summary>
    /// Registers custom lookup sources.
    /// </summary>
    public virtual void RegisterLookupSources()
    {
    }
    /// <summary>
    /// Registers code provider definitions.
    /// </summary>
    public virtual void RegisterCodeProviders()
    {
    }
    /// <summary>
    /// Registers locators.
    /// </summary>
    public virtual void RegisterLocators()
    {
    }
    /// <summary>
    /// Registers configuration property definitions.
    /// </summary>
    public virtual void RegisterConfigProperties()
    {
    }

    // ● properties
    /// <summary>
    /// Gets the registry version number.
    /// </summary>
    public virtual int VersionNumber => -1;
}
