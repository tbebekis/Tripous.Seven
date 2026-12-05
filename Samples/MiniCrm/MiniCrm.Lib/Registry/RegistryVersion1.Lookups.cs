namespace MiniCrm.Lib;

public partial class RegistryVersion1
{
    // ● public
    /// <summary>
    /// Registers lookup definitions.
    /// </summary>
    public override void RegisterLookups()
    {
        LookupDef Lookup = DataRegistry.AddLookup("SYS_APP_USER");
        Lookup.TableName = "SYS_APP_USER";
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "UserName";
        Lookup = DataRegistry.AddLookup("ActivityType");
        Lookup.TableName = "ActivityType";
        Lookup.Form = "ActivityType";
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "Name";
    }
}
