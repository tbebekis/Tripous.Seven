namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    /// <summary>Registers sales price list entries and their references.</summary>
    static void RegisterPriceList()
    {
        string SqlText = @"
select
   PriceList.Id,
   PriceList.PriceListTypeId,
   PriceList.DiscountCategoryId,
   PriceList.CustomerId,
   PriceList.ProductId,
   PriceList.UnitOfMeasureId,
   PriceList.MinQuantity,
   PriceList.UnitPrice,
   PriceList.ValidFrom,
   PriceList.ValidTo,
   PriceList.IsActive,
   PriceListType.Code as PriceListType__Code,
   PriceListType.Name as PriceListType__Name,
   DiscountCategory.Name as DiscountCategory__Name,
   Customer.Code as Customer__Code,
   Customer.Name as Customer__Name,
   Customer.Title as Customer__Title,
   Product.Code as Product__Code,
   Product.Name as Product__Name,
   UnitOfMeasure.Code as UnitOfMeasure__Code,
   UnitOfMeasure.Name as UnitOfMeasure__Name
from
  PriceList
    left join PriceListType PriceListType on PriceListType.Id = PriceList.PriceListTypeId
    left join DiscountCategory DiscountCategory on DiscountCategory.Id = PriceList.DiscountCategoryId
    left join Person Customer on Customer.Id = PriceList.CustomerId
    left join Product Product on Product.Id = PriceList.ProductId
    left join UnitOfMeasure UnitOfMeasure on UnitOfMeasure.Id = PriceList.UnitOfMeasureId
";
        ModuleDef Module = DataRegistry.AddModule("PriceList", TitleKey: "Price Lists", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "PriceList";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("PriceListTypeId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "PriceListType";
        tblTop.AddString("DiscountCategoryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "DiscountCategory";
        tblTop.AddString("CustomerId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("UnitOfMeasureId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "UnitOfMeasure";
        tblTop.AddDecimal("MinQuantity", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDecimal("UnitPrice", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddDate("ValidFrom", Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddDate("ValidTo", Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        TableDef tblCustomer = tblTop.AddJoin("CustomerId", "Person", "Customer", "Id");
        tblTop.Fields.Get("CustomerId").Locator = "Customer";
        tblCustomer.AddId("Id").SetNullable(false);
        tblCustomer.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblCustomer.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblCustomer.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        tblCustomer.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        TableDef tblProduct = tblTop.AddJoin("ProductId", "Product", "Product", "Id");
        tblTop.Fields.Get("ProductId").Locator = "Product";
        tblProduct.AddId("Id").SetNullable(false);
        tblProduct.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblProduct.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblProduct.AddString("Barcode", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        tblProduct.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Customer__Code", FieldName: "Customer__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Customer__Name", FieldName: "Customer__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Customer__Title", FieldName: "Customer__Title", FilterDataType: DataFieldType.String);
        Select.AddFilter("DiscountCategory__Name", FieldName: "DiscountCategory__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("MinQuantity", FieldName: "MinQuantity", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("PriceListType__Code", FieldName: "PriceListType__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("PriceListType__Name", FieldName: "PriceListType__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Product__Code", FieldName: "Product__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Product__Name", FieldName: "Product__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("UnitOfMeasure__Code", FieldName: "UnitOfMeasure__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("UnitOfMeasure__Name", FieldName: "UnitOfMeasure__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("UnitPrice", FieldName: "UnitPrice", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("ValidFrom", FieldName: "ValidFrom", FilterDataType: DataFieldType.Date);
        Select.AddFilter("ValidTo", FieldName: "ValidTo", FilterDataType: DataFieldType.Date);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["PriceListTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["DiscountCategoryId"] = DataColumnType.Text;
        Select.ColumnTypes["CustomerId"] = DataColumnType.Text;
        Select.ColumnTypes["ProductId"] = DataColumnType.Text;
        Select.ColumnTypes["UnitOfMeasureId"] = DataColumnType.Text;
        Select.ColumnTypes["MinQuantity"] = DataColumnType.Decimal;
        Select.ColumnTypes["UnitPrice"] = DataColumnType.Currency;
        Select.ColumnTypes["ValidFrom"] = DataColumnType.Date;
        Select.ColumnTypes["ValidTo"] = DataColumnType.Date;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.ColumnTypes["PriceListType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["PriceListType__Name"] = DataColumnType.Text;
        Select.ColumnTypes["DiscountCategory__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Customer__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Customer__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Customer__Title"] = DataColumnType.Text;
        Select.ColumnTypes["Product__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Product__Name"] = DataColumnType.Text;
        Select.ColumnTypes["UnitOfMeasure__Code"] = DataColumnType.Text;
        Select.ColumnTypes["UnitOfMeasure__Name"] = DataColumnType.Text;
    }
}
