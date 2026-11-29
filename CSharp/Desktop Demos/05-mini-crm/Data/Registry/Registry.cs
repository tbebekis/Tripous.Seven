namespace MiniCrm.Data;

/// <summary>
/// Registers schemas and descriptors for this sample.
/// </summary>
static public partial class Registry
{
    // ● private fields
    static readonly List<SchemaVersionDef> fSchemaVersionList = [];
    static readonly List<RegistryVersion> fRegistryVersionList = [];

    // ● constructor
    /// <summary>
    /// Initializes registry versions.
    /// </summary>
    static Registry()
    {
        fSchemaVersionList.AddRange([
            new SchemaVersion1()
        ]);
        fRegistryVersionList.AddRange([
            new RegistryVersion1()
        ]);
    }

    // ● static public
    /// <summary>
    /// Registers database schema versions.
    /// </summary>
    static public void RegisterSchemas()
    {
        Schema Schema = Schemas.FindOrAdd(typeof(Registry).Namespace, DbConfig.DefaultConnectionName);
        foreach (SchemaVersionDef Version in fSchemaVersionList)
            Version.Register(Schema);
    }
    /// <summary>
    /// Registers the data modules, lookups, locators and application settings.
    /// </summary>
    static public void RegisterDescriptors()
    {
        foreach (RegistryVersion Version in fRegistryVersionList)
        {
            Version.RegisterLookupSources();
            Version.RegisterLocators();
            Version.RegisterModules();
            Version.RegisterConfigProperties();
        }

        DataRegistry.Locators.UpdateReferences();
        DataRegistry.Modules.UpdateReferences();
    }
    /// <summary>
    /// Registers desktop forms after the data descriptors are available.
    /// </summary>
    static public void RegisterForms()
    {
        foreach (RegistryVersion Version in fRegistryVersionList)
            Version.RegisterForms();

        DesktopRegistry.Forms.UpdateReferences();
    }
}
