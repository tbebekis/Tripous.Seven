namespace TemplateLib;

/// <summary>
/// Registers the schema and data descriptors shared by the direct hosts and the API.
/// </summary>
static public class Registry
{
    // ● static public
    /// <summary>
    /// Registers the application schema versions for the configured connection.
    /// </summary>
    static public Schema RegisterSchemas(string ConnectionName)
    {
        Schema Schema = Schemas.FindOrAdd("TemplateApplication", ConnectionName);
        new SchemaVersion1().Register(Schema);
        return Schema;
    }
    /// <summary>
    /// Registers system modules and the application's data descriptors.
    /// </summary>
    static public void RegisterDescriptors()
    {
        SystemDefs.RegisterAppUsersModule();
        SystemDefs.RegisterLanguagesModule();
        SystemDefs.RegisterSysLogModule();
        SystemDefs.RegisterNumberSeriesModule();
        // Register application modules, lookups and locators before resolving their references.
        DataRegistry.Locators.UpdateReferences();
        DataRegistry.Modules.UpdateReferences();
    }
}
