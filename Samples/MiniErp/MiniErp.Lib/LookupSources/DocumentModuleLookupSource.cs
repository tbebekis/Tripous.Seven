namespace MiniErp.Lib;

/// <summary>
/// Lists the registered data modules that can handle documents.
/// </summary>
public sealed class DocumentModuleLookupSource : LookupSource
{
    /// <summary>
    /// Returns document module names for document type configuration.
    /// </summary>
    public override List<LookupItem> GetList()
    {
        return DataRegistry.Modules
            .Where(Module => typeof(DocumentDataModule).IsAssignableFrom(TypeStore.Find(Module.ClassName)))
            .OrderBy(Module => Module.Name, StringComparer.OrdinalIgnoreCase)
            .Select(Module => new LookupItem(Module.Name, Module.Name))
            .ToList();
    }
}
