namespace MiniCrm.Lib;

public partial class RegistryVersion1
{
    // ● public
    /// <summary>
    /// Registers the code providers used by MiniCrm modules.
    /// </summary>
    public override void RegisterCodeProviders()
    {
        DataRegistry.AddOrUpdateCodeProvider("CUSTOMER");
    }
}
