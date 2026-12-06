namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers lookupsources for this version.
    /// </summary>
    public override void RegisterLookupSources()
    {
        TypeStore.Register(typeof(DocumentModuleLookupSource));
    }
}
