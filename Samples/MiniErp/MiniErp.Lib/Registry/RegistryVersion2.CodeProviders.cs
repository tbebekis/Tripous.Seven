namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers codeproviders for this version.
    /// </summary>
    public override void RegisterCodeProviders()
    {
        DataRegistry.AddOrUpdateCodeProvider(SalesOrderDataModule.DraftSeriesCode);
        SalesOrderDataModule.RegisterFinalCodeProvider();
    }
}
