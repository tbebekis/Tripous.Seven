namespace MiniCrm.Lib;

/// <summary>
/// Registers version 1 descriptors.
/// </summary>
public partial class RegistryVersion1 : RegistryVersion
{
    // ● public
    /// <summary>
    /// Registers sample configuration property definitions.
    /// </summary>
    public override void RegisterConfigProperties()
    {
        ConfigPropertyDef Property = DataRegistry.AddConfigProperty("MiniCrm.DefaultActivityTypeId");
        Property.TitleKey = "Default Activity Type";
        Property.GroupName = "Mini CRM";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Lookup;
        Property.TypeName = "ActivityType";
        Property.DefaultValue = "1";
    }

    // ● properties
    /// <summary>
    /// Gets the registry version number.
    /// </summary>
    public override int VersionNumber => 1;
}
