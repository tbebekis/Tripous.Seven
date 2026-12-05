namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers the draft sales order and its line table.
    /// </summary>
    public override void RegisterModules()
    {
        string SqlText = $@"
select T.Id, T.Code, T.TradeDate, T.DeliveryDate, T.ExternalRef,
       P.Name as Customer, C.Code as Currency, T.LinesAmount
from Trade T
join Person P on P.Id = T.PersonId
join Currency C on C.Id = T.CurrencyId
where T.DocumentTypeId = '{SalesOrderDataModule.DocumentTypeId}'
  and T.TradeStatusId = {DocumentDataModule.DraftStatus}
order by T.TradeDate desc, T.Code";
        ModuleDef Module = DataRegistry.AddModule("SalesOrder", TitleKey: "Sales Orders",
            ClassName: typeof(SalesOrderDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = SalesOrderDataModule.DraftSeriesCode;
        TableDef Table = Module.Table;
        Table.Name = "Trade";
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("TradeStatusId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI);
        Table.AddDate("TradeDate", TitleKey: "Order Date", Flags: FieldFlags.Required);
        Table.AddDate("DeliveryDate");
        Table.AddString("PersonId", MaxLength: 40, TitleKey: "Customer", Flags: FieldFlags.Required).Locator = "Customer";
        TableDef Customer = Table.AddJoin("PersonId", "Person", "Customer", "Id");
        Customer.AddString("Code", MaxLength: 40);
        Customer.AddString("Name", MaxLength: 96);
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Currency";
        Table.AddString("WarehouseId", MaxLength: 40).LookupSource = "Warehouse";
        Table.AddString("PriceListTypeId", MaxLength: 40).LookupSource = "PriceListType";
        Table.AddString("PaymentMethodId", MaxLength: 40).LookupSource = "PaymentMethod";
        Table.AddString("PaymentTermId", MaxLength: 40).LookupSource = "PaymentTerm";
        Table.AddString("BranchId", MaxLength: 40).LookupSource = "CompanyBranch";
        Table.AddString("ProjectId", MaxLength: 40).LookupSource = "Project";
        Table.AddString("CostCenterId", MaxLength: 40).LookupSource = "CostCenter";
        Table.AddString("ExternalRef", MaxLength: 96, TitleKey: "Reference");
        Table.FieldGroups.AddRange(["Billing", "Shipping"]);
        foreach (string Group in new[] { "Billing", "Shipping" })
        {
            Table.AddString(Group + "Name", MaxLength: 96, Group: Group, TitleKey: "Name");
            Table.AddString(Group + "AddressLine1", MaxLength: 128, Group: Group, TitleKey: "Address Line 1");
            Table.AddString(Group + "AddressLine2", MaxLength: 128, Group: Group, TitleKey: "Address Line 2");
            Table.AddString(Group + "City", MaxLength: 64, Group: Group, TitleKey: "City");
            Table.AddString(Group + "Region", MaxLength: 64, Group: Group, TitleKey: "Region");
            Table.AddString(Group + "PostalCode", MaxLength: 20, Group: Group, TitleKey: "Postal Code");
            Table.AddString(Group + "CountryId", MaxLength: 40, Group: Group, TitleKey: "Country").LookupSource = "Country";
        }
        Table.AddDecimal("LinesAmount", Decimals: 4, TitleKey: "Subtotal", Flags: FieldFlags.ReadOnlyUI);
        Table.AddDecimal("DiscountPercent", Decimals: 4, TitleKey: "Discount %").SetDefaultValue("0");
        Table.AddDecimal("DiscountAmount", Decimals: 4).SetDefaultValue("0");
        Table.AddDecimal("NetAmount", Flags: FieldFlags.Hidden);
        Table.AddDecimal("TotalAmount", Decimals: 4, TitleKey: "Total Before Tax", Flags: FieldFlags.ReadOnlyUI);
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddDateTime("ModifiedAt", Flags: FieldFlags.Hidden);
        Table.AddString("ModifiedBy", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.Memo).SetLargeMemo();

        TableDef Lines = Table.AddDetail("TradeLine", "Id", "TradeId");
        Lines.AddId();
        Lines.AddString("TradeId", MaxLength: 40, Flags: FieldFlags.Required);
        Lines.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required).SetDefaultValue("0");
        Lines.AddInteger("LineTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required).SetDefaultValue("1");
        Lines.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).Locator = "Product";
        TableDef Product = Lines.AddJoin("ProductId", "Product", "Product", "Id");
        Product.AddString("Code", MaxLength: 40);
        Product.AddString("Name", MaxLength: 96);
        Lines.AddString("ProductCode", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddString("ProductName", MaxLength: 128, Flags: FieldFlags.Hidden);
        Lines.AddString("Description", MaxLength: 256);
        Lines.AddDecimal("Quantity", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("1");
        Lines.AddDecimal("UnitPrice", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("0");
        Lines.AddDecimal("GrossAmount", Decimals: 4, TitleKey: "Amount", Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("DiscountPercent", Decimals: 4, TitleKey: "Discount %").SetDefaultValue("0");
        Lines.AddDecimal("DiscountAmount", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("DocumentDiscountAmount", Flags: FieldFlags.Hidden);
        Lines.AddDecimal("NetAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("NetUnitPrice", Flags: FieldFlags.Hidden);
        Lines.AddDecimal("TotalAmount", Flags: FieldFlags.Hidden);

        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeDate", FieldName: "TradeDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("Customer", FieldName: "Customer", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["TradeDate"] = DataColumnType.Date;
        Select.ColumnTypes["DeliveryDate"] = DataColumnType.Date;
        Select.ColumnTypes["LinesAmount"] = DataColumnType.Decimal;
    }
}
