namespace MiniErp.Lib;

/// <summary>
/// Registers schemas and descriptors for this sample.
/// </summary>
static public partial class Registry
{
    // ● constants
    /// <summary>
    /// Identifies the MiniErp schema version history.
    /// </summary>
    public const string SchemaDomain = "MiniErp";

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
            new RegistryVersion1(),
            new RegistryVersion2()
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
        new SchemaVersion3(Db.GetConnectionInfo(ConnectionName).GetSqlProvider()).Register(Schema);
        return Schema;
    }
    /// <summary>
    /// Registers the data modules, lookups, locators and code providers.
    /// </summary>
    static public void RegisterDescriptors()
    {
        TypeStore.Register(typeof(ProductDataModule));
        foreach (RegistryVersion Version in fRegistryVersionList)
        {
            Version.RegisterCodeProviders();
            Version.RegisterLookups();
            Version.RegisterLookupSources();
            Version.RegisterLocators();
            Version.RegisterModules();
        }

        SystemDefs.RegisterAppUsersModule();
        SystemDefs.RegisterLanguagesModule();
        SystemDefs.RegisterSysLogModule();
        SystemDefs.RegisterNumberSeriesModule();
        AppSettings.RegisterCommercialSettings();
        DataRegistry.Locators.UpdateReferences();
        DataRegistry.Modules.UpdateReferences();
    }
}
