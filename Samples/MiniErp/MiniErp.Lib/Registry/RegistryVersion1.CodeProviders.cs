namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    // ● public
    /// <summary>
    /// Registers code providers for this version.
    /// </summary>
    public override void RegisterCodeProviders()
    {
        DataRegistry.AddOrUpdateCodeProvider("FixedAsset");
        DataRegistry.AddOrUpdateCodeProvider("SalesPerson");
        DataRegistry.AddOrUpdateCodeProvider("CashAccount");
        DataRegistry.AddOrUpdateCodeProvider("Product");
        DataRegistry.AddOrUpdateCodeProvider("Company");
        DataRegistry.AddOrUpdateCodeProvider("Warehouse");
        DataRegistry.AddOrUpdateCodeProvider("Project");
    }
}
