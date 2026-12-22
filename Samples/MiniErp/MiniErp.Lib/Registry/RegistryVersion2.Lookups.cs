namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers lookups for this version.
    /// </summary>
    public override void RegisterLookups()
    {
        TypeStore.Register(typeof(TradeStatus));
        DataRegistry.AddLookup(nameof(TradeStatus)).EnumTypeName = typeof(TradeStatus).AssemblyQualifiedName;
        TypeStore.Register(typeof(TradeLineType));
        DataRegistry.AddLookup(nameof(TradeLineType)).EnumTypeName = typeof(TradeLineType).AssemblyQualifiedName;

        LookupDef AuditUsers = DataRegistry.AddLookup(DbConfig.SysAppUserTableName);
        AuditUsers.TableName = DbConfig.SysAppUserTableName;
        AuditUsers.ValueField = "Id";
        AuditUsers.DisplayField = "UserName";

        TypeStore.Register(typeof(StockTradeOperation));
        DataRegistry.AddLookup(nameof(StockTradeOperation)).EnumTypeName = typeof(StockTradeOperation).AssemblyQualifiedName;

        TypeStore.Register(typeof(AccountType));
        DataRegistry.AddLookup(nameof(AccountType)).EnumTypeName = typeof(AccountType).AssemblyQualifiedName;
        TypeStore.Register(typeof(NormalBalance));
        DataRegistry.AddLookup(nameof(NormalBalance)).EnumTypeName = typeof(NormalBalance).AssemblyQualifiedName;

        LookupDef DocumentTypes = DataRegistry.AddLookup("DocumentType");
        DocumentTypes.TableName = "DocumentType";
        DocumentTypes.Form = "DocumentType";
        DocumentTypes.ValueField = "Id";
        DocumentTypes.DisplayField = "Name";

        LookupDef NumberSeries = DataRegistry.AddLookup(DbConfig.SysNumberSeriesTableName);
        NumberSeries.TableName = DbConfig.SysNumberSeriesTableName;
        NumberSeries.Form = "SysNumberSeries";
        NumberSeries.ValueField = "Id";
        NumberSeries.DisplayField = "Name";

        DataRegistry.AddLookup("ModuleName").ClassName = typeof(DocumentModuleLookupSource).FullName;

        TypeStore.Register(typeof(AssetStatus));
        DataRegistry.AddLookup(nameof(AssetStatus)).EnumTypeName = typeof(AssetStatus).AssemblyQualifiedName;

        LookupDef AssetSuppliers = DataRegistry.AddLookup("AssetProductSupplier");
        AssetSuppliers.SqlText = @"
select S.Id, coalesce(S.SupplierCode, Product.Name) as DisplayName
from ProductSupplier S
join Person P on P.Id = S.SupplierId
join Product on Product.Id = S.ProductId
order by P.Name, Product.Name";
        AssetSuppliers.ValueField = "Id";
        AssetSuppliers.DisplayField = "DisplayName";

        LookupDef JournalEntries = DataRegistry.AddLookup("JournalEntry");
        JournalEntries.TableName = "JournalEntry";
        JournalEntries.Form = "JournalEntry";
        JournalEntries.ValueField = "Id";
        JournalEntries.DisplayField = "Code";

        LookupDef Parents = DataRegistry.AddLookup("AccountParent");
        Parents.SqlText = "select Id, Name from Account order by Code";
        Parents.ValueField = "Id";
        Parents.DisplayField = "Name";
        Parents.Form = "Account";

        LookupDef Accounts = DataRegistry.AddLookup("Account");
        Accounts.SqlText = @"
select Id, Code, Name
from Account
where (IsActive is not null and IsActive <> 0)
    and (IsPosting is not null and IsPosting <> 0)
order by Code";
        Accounts.ValueField = "Id";
        Accounts.DisplayField = "Name";

        LookupDef Cash = DataRegistry.AddLookup("CashAccount");
        Cash.SqlText = @"
select Id, Name
from CashAccount
where (IsActive is not null and IsActive <> 0)
order by Name";
        Cash.ValueField = "Id";
        Cash.Form = "CashAccount";
        Cash.DisplayField = "Name";

        LookupDef Bank = DataRegistry.AddLookup("CompanyBankAccount");
        Bank.SqlText = @"
select Id, Name
from CompanyBankAccount
where (IsActive is not null and IsActive <> 0)
order by Name";
        Bank.ValueField = "Id";
        Bank.DisplayField = "Name";
    }
}
