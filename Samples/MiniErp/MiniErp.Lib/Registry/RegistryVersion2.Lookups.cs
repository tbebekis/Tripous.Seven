namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers lookups for this version.
    /// </summary>
    public override void RegisterLookups()
    {
        TypeStore.Register(typeof(StockTradeOperation));
        DataRegistry.AddLookup(nameof(StockTradeOperation)).EnumTypeName = typeof(StockTradeOperation).FullName;

        LookupDef Cash = DataRegistry.AddLookup("CashAccount");
        Cash.SqlText = "select Id, Name from CashAccount where IsActive = 1 order by Name";
        Cash.ValueField = "Id";
        Cash.DisplayField = "Name";

        LookupDef Bank = DataRegistry.AddLookup("CompanyBankAccount");
        Bank.SqlText = "select Id, Name from CompanyBankAccount where IsActive = 1 order by Name";
        Bank.ValueField = "Id";
        Bank.DisplayField = "Name";
    }
}
