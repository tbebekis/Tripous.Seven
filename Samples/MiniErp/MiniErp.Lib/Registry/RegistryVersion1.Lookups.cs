namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    // ● private
    /// <summary>
    /// Registers a lookup backed by its matching table and desktop form.
    /// </summary>
    static void RegisterTableLookup(string Name, string Form = null)
    {
        LookupDef Lookup = DataRegistry.AddLookup(Name);
        Lookup.TableName = Name;
        Lookup.Form = Form ?? Name;
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "Name";
    }

    // ● public
    /// <summary>
    /// Registers the initial MiniErp lookups.
    /// </summary>
    public override void RegisterLookups()
    {
        RegisterTableLookup("Country");
        RegisterTableLookup("Currency");
        RegisterTableLookup("ProductDimension");
        RegisterTableLookup("TaxClause");
        RegisterTableLookup("TaxRate");
        RegisterTableLookup("TaxRule");
        TypeStore.Register(typeof(TradeType));
        DataRegistry.AddLookup(nameof(TradeType)).EnumTypeName = typeof(TradeType).AssemblyQualifiedName;
        TypeStore.Register(typeof(TaxType));
        DataRegistry.AddLookup(nameof(TaxType)).EnumTypeName = typeof(TaxType).AssemblyQualifiedName;
        TypeStore.Register(typeof(TaxCalculationType));
        DataRegistry.AddLookup(nameof(TaxCalculationType)).EnumTypeName = typeof(TaxCalculationType).AssemblyQualifiedName;
        RegisterTableLookup("Carrier");
        RegisterTableLookup("DiscountCategory");
        RegisterTableLookup("ExpenseCategory");
        RegisterTableLookup("ProductBrand");
        RegisterTableLookup("SalesPerson");
        RegisterTableLookup("SupplierCategory");
        RegisterTableLookup("AssetCategory");
        RegisterTableLookup("AssetLocation");
        RegisterTableLookup("AssetDepreciationMethod");
        RegisterTableLookup("CustomerCategory");
        RegisterTableLookup("TaxProductGroup");
        RegisterTableLookup("Category");
        RegisterTableLookup("UnitOfMeasure");
        DataRegistry.AddLookup(nameof(ProductType)).EnumTypeName = typeof(ProductType).AssemblyQualifiedName;
        RegisterTableLookup("TaxOffice");
        RegisterTableLookup("TaxBusinessGroup");
        RegisterTableLookup("PersonRoleType");
        RegisterTableLookup("ContactType");
        RegisterTableLookup("Person");
        RegisterTableLookup(DbConfig.SysLangTableName, "SysLang");
        DataRegistry.AddLookup(nameof(AddressType)).EnumTypeName = typeof(AddressType).AssemblyQualifiedName;
        RegisterTableLookup("Bank");
        RegisterTableLookup("ProductGroup");
        RegisterTableLookup("ProductAttributeGroup");
        DataRegistry.AddLookup(nameof(ProductAttributeType)).EnumTypeName = typeof(ProductAttributeType).AssemblyQualifiedName;
        RegisterTableLookup("Company");
        RegisterTableLookup("CompanyBranch", string.Empty);
        RegisterTableLookup("Warehouse");
        RegisterTableLookup("PaymentTerm");
        RegisterTableLookup("PaymentMethod");
        RegisterTableLookup("CostCenter");
        RegisterTableLookup("Project");
        RegisterTableLookup("PriceListType");
        RegisterTableLookup("TaxJurisdiction");
        DataRegistry.AddLookup(nameof(ProjectStatus)).EnumTypeName = typeof(ProjectStatus).AssemblyQualifiedName;
        DataRegistry.AddLookup(nameof(TaxJurisdictionType)).EnumTypeName = typeof(TaxJurisdictionType).AssemblyQualifiedName;
        DataRegistry.AddLookup(nameof(WarehouseType)).EnumTypeName = typeof(WarehouseType).AssemblyQualifiedName;
    }
}
