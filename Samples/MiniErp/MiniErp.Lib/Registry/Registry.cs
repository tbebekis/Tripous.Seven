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
    static readonly List<RegistryVersion> fRegistryVersionList = [];

    // ● constructor
    /// <summary>
    /// Initializes registry versions.
    /// </summary>
    static Registry()
    {
        fRegistryVersionList.AddRange([
            new RegistryVersion1(),
            new RegistryVersion2()
        ]);
    }

    // ● static public
    /// <summary>
    /// Registers the application schemas and, for the API host, its session schema.
    /// </summary>
    static public Schema RegisterSchemas(string ConnectionName, bool IncludeWebApi = false)
    {
        Schema Schema = Schemas.FindOrAdd(SchemaDomain, ConnectionName);
        new SchemaVersion1().Register(Schema);
        new SchemaVersion2(Db.GetConnectionInfo(ConnectionName).GetSqlProvider()).Register(Schema);
        if (IncludeWebApi)
        {
            new SchemaVersion3().Register(Schema);
        }
        return Schema;
    }
    /// <summary>
    /// Registers the data modules, lookups, locators and code providers.
    /// </summary>
    static public void RegisterDescriptors()
    {
        TypeStore.Register(typeof(ProductDataModule));
        RegisterSelectViews();
        foreach (RegistryVersion Version in fRegistryVersionList)
        {
            Version.RegisterCodeProviders();
            Version.RegisterLookups();
            Version.RegisterLookupSources();
            Version.RegisterLocators();
            Version.RegisterModules();
        }

        // Web clients use this provider to render the same Structure section as the desktop Info tab.
        TypeStore.Register(typeof(DataModuleStructureFactBoxProvider));
        foreach (ModuleDef Module in DataRegistry.Modules)
        {
            if (Module.FactBoxes.Find("Structure") == null)
            {
                Module.FactBoxes.Add(new ItemFactBoxDef
                {
                    Name = "Structure",
                    TitleKey = "Structure",
                    ProviderClassName = typeof(DataModuleStructureFactBoxProvider).FullName
                });
            }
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
