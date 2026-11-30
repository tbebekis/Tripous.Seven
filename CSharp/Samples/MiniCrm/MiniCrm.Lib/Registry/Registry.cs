namespace MiniCrm.Lib;

/// <summary>
/// Registers schemas and descriptors for this sample.
/// </summary>
static public partial class Registry
{
    // ● constants
    /// <summary>
    /// Identifies the schema version history retained from the original Mini CRM.
    /// </summary>
    public const string SchemaDomain = "MiniCrm.Data";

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
            new SchemaVersion1(),
            new SchemaVersion2()
        ]);
        fRegistryVersionList.AddRange([
            new RegistryVersion1()
        ]);
    }

    // ● static public
    /// <summary>
    /// Registers database schema versions.
    /// </summary>
    static public Schema RegisterSchemas(string ConnectionName)
    {
        Schema Schema = Schemas.FindOrAdd(SchemaDomain, ConnectionName);
        foreach (SchemaVersionDef Version in fSchemaVersionList)
            Version.Register(Schema);
        return Schema;
    }
    /// <summary>
    /// Registers the Customer, Contact and Activity Type definitions for the remote desktop client.
    /// </summary>
    static public ModuleDef RegisterRemoteCustomer()
    {
        RegistryVersion1 Version = new();
        Version.RegisterLookupSources();
        Version.RegisterLocators();
        Version.RegisterCustomerModule();
        Version.RegisterActivityTypeModule();
        Version.RegisterContactModule();
        DataRegistry.Locators.UpdateReferences();
        DataRegistry.Modules.UpdateReferences();

        ModuleDef Customer = DataRegistry.Modules.Get("Customer");
        return Customer;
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
}
