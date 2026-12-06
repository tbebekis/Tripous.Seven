namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    // ● private
    /// <summary>
    /// Registers the country module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Country()
    {
        string SqlText = @"
select
   Country.Id,
   Country.Code,
   Country.Iso2,
   Country.Iso3,
   Country.Name
from
  Country
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Country", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "Country";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Iso2", MaxLength: 2, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("Iso3", MaxLength: 3, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Iso2", FieldName: "Iso2", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Iso3", FieldName: "Iso3", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Iso2"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Iso3"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the Currency module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Currency()
    {
        string SqlText = @"
select
   Currency.Id,
   Currency.Code,
   Currency.Name,
   Currency.Symbol,
   Currency.Decimals
from
  Currency
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Currency", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "Currency";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("Symbol", MaxLength: 8, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddInteger("Decimals", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("2");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Decimals", FieldName: "Decimals", FilterDataType: DataFieldType.Integer);
        SelectDef.AddFilter("Symbol", FieldName: "Symbol", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Symbol"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Decimals"] = DataColumnType.Integer;
    }
    /// <summary>
    /// Registers the CustomerCategory module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_CustomerCategory()
    {
        string SqlText = @"
select
   CustomerCategory.Id,
   CustomerCategory.Name
from
  CustomerCategory
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("CustomerCategory", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "CustomerCategory";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the TaxProductGroup module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_TaxProductGroup()
    {
        string SqlText = @"
select
   TaxProductGroup.Id,
   TaxProductGroup.Code,
   TaxProductGroup.Name,
   TaxProductGroup.IsActive
from
  TaxProductGroup
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("TaxProductGroup", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "TaxProductGroup";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }
    /// <summary>
    /// Registers the Category module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Category()
    {
        string SqlText = @"
select
   Category.Id,
   Category.ParentId,
   Category.Code,
   Category.Name,
   Category.LevelNo,
   Category.SortNo,
   Category.TaxProductGroupId,
   Category.RevenueAccount,
   Category.ExpenseAccount,
   Category.IsSystem,
   Category.IsActive,
   Category.Color,
   Category.IconName,
   COALESCE(TaxProductGroup.Code, '') as TaxProductGroup__Code,
   COALESCE(TaxProductGroup.Name, '') as TaxProductGroup__Name
from
  Category
    left join TaxProductGroup TaxProductGroup on TaxProductGroup.Id = Category.TaxProductGroupId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Category", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "Category";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("ParentId", MaxLength: 40).SetNullable(true).LookupSource = "Category";
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddInteger("LevelNo", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        Table.AddInteger("SortNo", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        Table.AddString("TaxProductGroupId", MaxLength: 40).SetNullable(true).LookupSource = "TaxProductGroup";
        Table.AddString("RevenueAccount", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("ExpenseAccount", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddBoolean("IsSystem", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ExpenseAccount", FieldName: "ExpenseAccount", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("IsSystem", FieldName: "IsSystem", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("LevelNo", FieldName: "LevelNo", FilterDataType: DataFieldType.Integer);
        SelectDef.AddFilter("RevenueAccount", FieldName: "RevenueAccount", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("SortNo", FieldName: "SortNo", FilterDataType: DataFieldType.Integer);
        SelectDef.AddFilter("TaxProductGroup__Code", FieldName: "TaxProductGroup__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxProductGroup__Name", FieldName: "TaxProductGroup__Name", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ParentId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["LevelNo"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["SortNo"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["TaxProductGroupId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["RevenueAccount"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ExpenseAccount"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsSystem"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxProductGroup__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxProductGroup__Name"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the UnitOfMeasure module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_UnitOfMeasure()
    {
        string SqlText = @"
select
   UnitOfMeasure.Id,
   UnitOfMeasure.Code,
   UnitOfMeasure.Name
from
  UnitOfMeasure
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("UnitOfMeasure", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "UnitOfMeasure";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the product master and its initial detail tables.
    /// </summary>
    static void RegisterModule_Product()
    {
        string SqlText = @"
select
   Product.Id,
   Product.Code,
   Product.Name,
   Product.ProductTypeId,
   case
      when Product.ProductTypeId = 0 then 'None'
      when Product.ProductTypeId = 1 then 'Goods'
      when Product.ProductTypeId = 2 then 'Service'
      when Product.ProductTypeId = 3 then 'RawMaterial'
      else ''
   end as ProductType,
   Product.CategoryId,
   Product.TaxProductGroupId,
   Product.PrimaryUnitOfMeasureId,
   Product.Barcode,
   Product.Weight,
   Product.Volume,
   Product.IsActive,
   Product.Color,
   Product.IconName,
   COALESCE(Category.Code, '') as Category__Code,
   COALESCE(Category.Name, '') as Category__Name,
   COALESCE(TaxProductGroup.Code, '') as TaxProductGroup__Code,
   COALESCE(TaxProductGroup.Name, '') as TaxProductGroup__Name,
   COALESCE(PrimaryUnitOfMeasure.Code, '') as PrimaryUnitOfMeasure__Code,
   COALESCE(PrimaryUnitOfMeasure.Name, '') as PrimaryUnitOfMeasure__Name
from
  Product
    left join Category Category on Category.Id = Product.CategoryId
    left join TaxProductGroup TaxProductGroup on TaxProductGroup.Id = Product.TaxProductGroupId
    left join UnitOfMeasure PrimaryUnitOfMeasure on PrimaryUnitOfMeasure.Id = Product.PrimaryUnitOfMeasureId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Product", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        Module.CodeProvider = "Product";
        Module.CodeFieldName = "Code";
        TableDef Table = Module.Table;
        Table.Name = "Product";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddInteger("ProductTypeId", Flags: FieldFlags.Required).SetNullable(false).LookupSource = nameof(ProductType);
        Table.AddString("CategoryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "Category";
        Table.AddString("TaxProductGroupId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "TaxProductGroup";
        Table.AddString("PrimaryUnitOfMeasureId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "UnitOfMeasure";
        Table.AddString("Barcode", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        Table.AddDecimal("Weight", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        Table.AddDecimal("Volume", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Barcode", FieldName: "Barcode", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Category__Code", FieldName: "Category__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Category__Name", FieldName: "Category__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("PrimaryUnitOfMeasure__Code", FieldName: "PrimaryUnitOfMeasure__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("PrimaryUnitOfMeasure__Name", FieldName: "PrimaryUnitOfMeasure__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ProductType", FieldName: "ProductType", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxProductGroup__Code", FieldName: "TaxProductGroup__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxProductGroup__Name", FieldName: "TaxProductGroup__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Volume", FieldName: "Volume", FilterDataType: DataFieldType.Decimal);
        SelectDef.AddFilter("Weight", FieldName: "Weight", FilterDataType: DataFieldType.Decimal);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ProductTypeId"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["ProductType"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CategoryId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxProductGroupId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["PrimaryUnitOfMeasureId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Barcode"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Weight"] = DataColumnType.Decimal;
        SelectDef.ColumnTypes["Volume"] = DataColumnType.Decimal;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Category__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Category__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxProductGroup__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxProductGroup__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["PrimaryUnitOfMeasure__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["PrimaryUnitOfMeasure__Name"] = DataColumnType.Text;
        TableDef tblProductCategory = Table.AddDetail("ProductCategory", "Id", "ProductId");
        tblProductCategory.KeyField = "Id";
        tblProductCategory.AddId("Id").SetNullable(false);
        tblProductCategory.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductCategory.AddString("CategoryId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Category";
        tblProductCategory.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        TableDef tblProductUnitOfMeasure = Table.AddDetail("ProductUnitOfMeasure", "Id", "ProductId");
        tblProductUnitOfMeasure.KeyField = "Id";
        tblProductUnitOfMeasure.AddId("Id").SetNullable(false);
        tblProductUnitOfMeasure.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductUnitOfMeasure.AddString("UnitId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "UnitOfMeasure";
        tblProductUnitOfMeasure.AddDecimal("Ratio", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false);
        tblProductUnitOfMeasure.AddString("Barcode", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        tblProductUnitOfMeasure.AddBoolean("IsSalesDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblProductUnitOfMeasure.AddBoolean("IsPurchaseDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblProductUnitOfMeasure.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblProductUnitOfMeasure.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        TableDef tblProductBarcode = Table.AddDetail("ProductBarcode", "Id", "ProductId");
        tblProductBarcode.KeyField = "Id";
        tblProductBarcode.AddId("Id").SetNullable(false);
        tblProductBarcode.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductBarcode.AddString("Barcode", MaxLength: 512, Flags: FieldFlags.Required).SetNullable(false);
        tblProductBarcode.AddString("Name", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblProductBarcode.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblProductBarcode.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblProductBarcode.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblProductGroups = Table.AddDetail("ProductGroups", "Id", "ProductId");
        tblProductGroups.KeyField = "Id";
        tblProductGroups.AddId("Id").SetNullable(false);
        tblProductGroups.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductGroups.AddString("GroupId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "ProductGroup";
        tblProductGroups.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        TableDef tblProductSupplier = Table.AddDetail("ProductSupplier", "Id", "ProductId");
        tblProductSupplier.KeyField = "Id";
        tblProductSupplier.AddId("Id").SetNullable(false);
        tblProductSupplier.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductSupplier.AddString("SupplierId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductSupplier.AddString("SupplierCode", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetTitleKey("Supplier Product Code");
        tblProductSupplier.AddInteger("LeadDays", Flags: FieldFlags.None).SetNullable(true);
        tblProductSupplier.AddDecimal("LastCost", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblProductSupplier.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblProductSupplier.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblProductSupplier.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblSupplier = tblProductSupplier.AddJoin("SupplierId", "Person", "Supplier", "Id");
        tblProductSupplier.Fields.Get("SupplierId").Locator = "Supplier";
        tblSupplier.AddId("Id").SetNullable(false);
        tblSupplier.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblSupplier.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblSupplier.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        tblSupplier.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        TableDef tblProductWarehouse = Table.AddDetail("ProductWarehouse", "Id", "ProductId");
        tblProductWarehouse.KeyField = "Id";
        tblProductWarehouse.AddId("Id").SetNullable(false);
        tblProductWarehouse.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductWarehouse.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Warehouse";
        tblProductWarehouse.AddDecimal("MinStock", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblProductWarehouse.AddDecimal("MaxStock", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblProductWarehouse.AddDecimal("ReorderPoint", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblProductWarehouse.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblProductWarehouse.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblProductWarehouse.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblBillOfMaterial = Table.AddDetail("BillOfMaterial", "Id", "ProductId");
        tblBillOfMaterial.KeyField = "Id";
        tblBillOfMaterial.AddId("Id").SetNullable(false);
        tblBillOfMaterial.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblBillOfMaterial.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblBillOfMaterial.AddDecimal("Quantity", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false);
        tblBillOfMaterial.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblBillOfMaterial.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblBillOfMaterial.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblBillOfMaterialLine = tblBillOfMaterial.AddDetail("BillOfMaterialLine", "Id", "BillOfMaterialId");
        tblBillOfMaterialLine.KeyField = "Id";
        tblBillOfMaterialLine.AddId("Id").SetNullable(false);
        tblBillOfMaterialLine.AddString("BillOfMaterialId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblBillOfMaterialLine.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblBillOfMaterialLine.AddDecimal("Quantity", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false);
        tblBillOfMaterialLine.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblProduct = tblBillOfMaterialLine.AddJoin("ProductId", "Product", "Product", "Id");
        tblBillOfMaterialLine.Fields.Get("ProductId").Locator = "Product";
        tblProduct.AddId("Id").SetNullable(false);
        tblProduct.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblProduct.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblProduct.AddString("Barcode", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        tblProduct.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        TableDef tblProductImage = Table.AddDetail("ProductImage", "Id", "ProductId");
        tblProductImage.KeyField = "Id";
        tblProductImage.AddId("Id").SetNullable(false);
        tblProductImage.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductImage.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblProductImage.AddBlob("ImageBlob", Flags: FieldFlags.Hidden).SetNullable(true);
        tblProductImage.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblProductImage.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblProductImage.AddInteger("DisplayOrder", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblProductImage.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        TableDef tblProductAttribute = Table.AddDetail("ProductAttribute", "Id", "ProductId");
        tblProductAttribute.KeyField = "Id";
        tblProductAttribute.AddId("Id").SetNullable(false);
        tblProductAttribute.AddString("ProductId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblProductAttribute.AddString("ProductAttributeGroupId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "ProductAttributeGroup";
        tblProductAttribute.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblProductAttribute.AddInteger("TypeId", Flags: FieldFlags.Required).SetNullable(false).LookupSource = nameof(ProductAttributeType);
        tblProductAttribute.AddString("TextValue", MaxLength: 512, Flags: FieldFlags.Required).SetNullable(false);
        tblProductAttribute.AddString("UnitOfMeasure", MaxLength: 30, Flags: FieldFlags.None).SetNullable(true);
        tblProductAttribute.AddInteger("DisplayOrder", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblProductAttribute.AddBoolean("IsSpec", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblProductAttribute.AddBoolean("IsFilter", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblProductAttribute.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
    }
    /// <summary>
    /// Registers the TaxOffice module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_TaxOffice()
    {
        string SqlText = @"
select
   TaxOffice.Id,
   TaxOffice.Code,
   TaxOffice.Name
from
  TaxOffice
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("TaxOffice", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "TaxOffice";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the TaxBusinessGroup module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_TaxBusinessGroup()
    {
        string SqlText = @"
select
   TaxBusinessGroup.Id,
   TaxBusinessGroup.Code,
   TaxBusinessGroup.Name,
   TaxBusinessGroup.IsActive
from
  TaxBusinessGroup
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("TaxBusinessGroup", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "TaxBusinessGroup";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }
    /// <summary>
    /// Registers the PersonRoleType module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_PersonRoleType()
    {
        string SqlText = @"
select
   PersonRoleType.Id,
   PersonRoleType.Code,
   PersonRoleType.Name,
   PersonRoleType.Color,
   PersonRoleType.IconName
from
  PersonRoleType
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("PersonRoleType", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "PersonRoleType";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the ContactType module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_ContactType()
    {
        string SqlText = @"
select
   ContactType.Id,
   ContactType.Name,
   ContactType.IsActive
from
  ContactType
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("ContactType", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "ContactType";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }
    /// <summary>
    /// Registers the Person module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Person()
    {
        string SqlText = $@"
select
   Person.Id,
   Person.Code,
   Person.Name,
   Person.Title,
   Person.TaxNumber,
   Person.TaxOfficeId,
   Person.TaxBusinessGroupId,
   Person.CountryId,
   Person.CurrencyId,
   Person.LanguageId,
   Person.AddressLine1,
   Person.AddressLine2,
   Person.City,
   Person.PostalCode,
   Person.Phone,
   Person.Mobile,
   Person.Email,
   Person.Website,
   Person.ContactPerson,
   Person.IsCompany,
   Person.IsActive,
   Person.Color,
   Person.IconName,
   COALESCE(TaxOffice.Code, '') as TaxOffice__Code,
   COALESCE(TaxOffice.Name, '') as TaxOffice__Name,
   COALESCE(TaxBusinessGroup.Code, '') as TaxBusinessGroup__Code,
   COALESCE(TaxBusinessGroup.Name, '') as TaxBusinessGroup__Name,
   COALESCE(Country.Code, '') as Country__Code,
   COALESCE(Country.Name, '') as Country__Name,
   COALESCE(Currency.Code, '') as Currency__Code,
   COALESCE(Currency.Name, '') as Currency__Name,
   COALESCE(Language.Code, '') as Language__Code,
   COALESCE(Language.Name, '') as Language__Name
from
  Person
    left join TaxOffice TaxOffice on TaxOffice.Id = Person.TaxOfficeId
    left join TaxBusinessGroup TaxBusinessGroup on TaxBusinessGroup.Id = Person.TaxBusinessGroupId
    left join Country Country on Country.Id = Person.CountryId
    left join Currency Currency on Currency.Id = Person.CurrencyId
    left join {DbConfig.SysLangTableName} Language on Language.Id = Person.LanguageId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Person", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "Person";
        Table.KeyField = "Id";
        Table.FieldGroups.AddRange(["Tax", "Preferences", "Address", "Appearance", "Notes"]);
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("Title", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("TaxNumber", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true).SetGroup("Tax");
        Table.AddString("TaxOfficeId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Tax").LookupSource = "TaxOffice";
        Table.AddString("TaxBusinessGroupId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Tax").LookupSource = "TaxBusinessGroup";
        Table.AddString("CountryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Preferences").LookupSource = "Country";
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Preferences").LookupSource = "Currency";
        Table.AddString("LanguageId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Preferences").LookupSource = DbConfig.SysLangTableName;
        Table.AddString("AddressLine1", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("AddressLine2", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("City", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("Phone", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("Mobile", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("Email", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("Website", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("ContactPerson", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo().SetGroup("Notes");
        Table.AddBoolean("IsCompany", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("AddressLine1", FieldName: "AddressLine1", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("AddressLine2", FieldName: "AddressLine2", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("City", FieldName: "City", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ContactPerson", FieldName: "ContactPerson", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Code", FieldName: "Country__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Name", FieldName: "Country__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Currency__Code", FieldName: "Currency__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Currency__Name", FieldName: "Currency__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Email", FieldName: "Email", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("IsCompany", FieldName: "IsCompany", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("Language__Code", FieldName: "Language__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Language__Name", FieldName: "Language__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Mobile", FieldName: "Mobile", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Phone", FieldName: "Phone", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("PostalCode", FieldName: "PostalCode", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxBusinessGroup__Code", FieldName: "TaxBusinessGroup__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxBusinessGroup__Name", FieldName: "TaxBusinessGroup__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxNumber", FieldName: "TaxNumber", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxOffice__Code", FieldName: "TaxOffice__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxOffice__Name", FieldName: "TaxOffice__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Title", FieldName: "Title", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Website", FieldName: "Website", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Title"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxNumber"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxOfficeId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxBusinessGroupId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CountryId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["LanguageId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["AddressLine1"] = DataColumnType.Text;
        SelectDef.ColumnTypes["AddressLine2"] = DataColumnType.Text;
        SelectDef.ColumnTypes["City"] = DataColumnType.Text;
        SelectDef.ColumnTypes["PostalCode"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Phone"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Mobile"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Email"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Website"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ContactPerson"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsCompany"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxOffice__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxOffice__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxBusinessGroup__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxBusinessGroup__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Country__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Country__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Currency__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Language__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Language__Name"] = DataColumnType.Text;
        TableDef tblPersonRole = Table.AddDetail("PersonRole", "Id", "PersonId");
        tblPersonRole.KeyField = "Id";
        tblPersonRole.AddId("Id").SetNullable(false);
        tblPersonRole.AddString("PersonId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblPersonRole.AddString("RoleTypeId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "PersonRoleType";
        tblPersonRole.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        TableDef tblPersonContact = Table.AddDetail("PersonContact", "Id", "PersonId");
        tblPersonContact.KeyField = "Id";
        tblPersonContact.AddId("Id").SetNullable(false);
        tblPersonContact.AddString("PersonId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblPersonContact.AddString("ContactTypeId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "ContactType";
        tblPersonContact.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblPersonContact.AddString("JobTitle", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblPersonContact.AddString("Phone", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblPersonContact.AddString("Mobile", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblPersonContact.AddString("Email", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblPersonContact.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblPersonContact.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
    }
    /// <summary>
    /// Registers the bank module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Bank()
    {
        string SqlText = @"
select
   Bank.Id,
   Bank.Code,
   Bank.Name
from
  Bank
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Bank", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "Bank";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
    }
    /// <summary>
    /// Extends the person module with addresses and bank accounts.
    /// </summary>
    static void RegisterPersonDetails()
    {
        TableDef Table = DataRegistry.Modules.Get("Person").Table;
        TableDef tblPersonAddress = Table.AddDetail("PersonAddress", "Id", "PersonId");
        tblPersonAddress.KeyField = "Id";
        tblPersonAddress.AddId("Id").SetNullable(false);
        tblPersonAddress.AddString("PersonId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblPersonAddress.AddInteger("AddressTypeId", Flags: FieldFlags.Required).SetNullable(false).LookupSource = nameof(AddressType);
        tblPersonAddress.AddString("Name", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblPersonAddress.AddString("CountryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "Country";
        tblPersonAddress.AddString("Region", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblPersonAddress.AddString("City", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblPersonAddress.AddString("PostalCode", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblPersonAddress.AddString("AddressLine1", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblPersonAddress.AddString("AddressLine2", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblPersonAddress.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblPersonAddress.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblPersonBankAccount = Table.AddDetail("PersonBankAccount", "Id", "PersonId");
        tblPersonBankAccount.KeyField = "Id";
        tblPersonBankAccount.AddId("Id").SetNullable(false);
        tblPersonBankAccount.AddString("PersonId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblPersonBankAccount.AddString("BankId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Bank";
        tblPersonBankAccount.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblPersonBankAccount.AddString("Iban", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblPersonBankAccount.AddString("SwiftCode", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblPersonBankAccount.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblPersonBankAccount.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblPersonBankAccount.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
    }

    /// <summary>
    /// Registers the product group module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_ProductGroup()
    {
        string SqlText = @"
select
   ProductGroup.Id,
   ProductGroup.Code,
   ProductGroup.Name,
   ProductGroup.IsSystem,
   ProductGroup.IsActive,
   ProductGroup.Color,
   ProductGroup.IconName
from
  ProductGroup
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("ProductGroup", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "ProductGroup";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddBoolean("IsSystem", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("IsSystem", FieldName: "IsSystem", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsSystem"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
    }

    /// <summary>
    /// Registers the Company module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Company()
    {
        string SqlText = @"
select
   Company.Id,
   Company.Code,
   Company.Name,
   Company.Title,
   Company.TaxNumber,
   Company.TaxOfficeId,
   Company.CountryId,
   Company.CurrencyId,
   Company.AddressLine1,
   Company.AddressLine2,
   Company.City,
   Company.PostalCode,
   Company.Phone,
   Company.Email,
   Company.Website,
   COALESCE(TaxOffice.Code, '') as TaxOffice__Code,
   COALESCE(TaxOffice.Name, '') as TaxOffice__Name,
   COALESCE(Country.Code, '') as Country__Code,
   COALESCE(Country.Name, '') as Country__Name,
   COALESCE(Currency.Code, '') as Currency__Code,
   COALESCE(Currency.Name, '') as Currency__Name
from
  Company
    left join TaxOffice TaxOffice on TaxOffice.Id = Company.TaxOfficeId
    left join Country Country on Country.Id = Company.CountryId
    left join Currency Currency on Currency.Id = Company.CurrencyId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Company", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        Module.CodeProvider = "Company";
        TableDef Table = Module.Table;
        Table.Name = "Company";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("Title", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("TaxNumber", MaxLength: 32, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("TaxOfficeId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "TaxOffice";
        Table.AddString("CountryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "Country";
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "Currency";
        Table.AddString("AddressLine1", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("AddressLine2", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("City", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("Phone", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("Email", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("Website", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("AddressLine1", FieldName: "AddressLine1", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("AddressLine2", FieldName: "AddressLine2", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("City", FieldName: "City", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Code", FieldName: "Country__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Name", FieldName: "Country__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Currency__Code", FieldName: "Currency__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Currency__Name", FieldName: "Currency__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Email", FieldName: "Email", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Phone", FieldName: "Phone", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("PostalCode", FieldName: "PostalCode", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxNumber", FieldName: "TaxNumber", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxOffice__Code", FieldName: "TaxOffice__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxOffice__Name", FieldName: "TaxOffice__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Title", FieldName: "Title", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Website", FieldName: "Website", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Title"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxNumber"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxOfficeId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CountryId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["AddressLine1"] = DataColumnType.Text;
        SelectDef.ColumnTypes["AddressLine2"] = DataColumnType.Text;
        SelectDef.ColumnTypes["City"] = DataColumnType.Text;
        SelectDef.ColumnTypes["PostalCode"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Phone"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Email"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Website"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxOffice__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["TaxOffice__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Country__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Country__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Currency__Name"] = DataColumnType.Text;
        TableDef tblCompanyBranch = Table.AddDetail("CompanyBranch", "Id", "CompanyId");
        tblCompanyBranch.KeyField = "Id";
        tblCompanyBranch.AddId("Id").SetNullable(false);
        tblCompanyBranch.AddString("CompanyId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblCompanyBranch.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblCompanyBranch.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblCompanyBranch.AddString("AddressLine1", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true);
        tblCompanyBranch.AddString("AddressLine2", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true);
        tblCompanyBranch.AddString("City", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblCompanyBranch.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true);
        tblCompanyBranch.AddString("CountryId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Country";
        tblCompanyBranch.AddString("Phone", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        tblCompanyBranch.AddString("Email", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblCompanyBranch.AddBoolean("IsPrimary", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblCompanyBranch.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        TableDef tblCompanyBankAccount = Table.AddDetail("CompanyBankAccount", "Id", "CompanyId");
        tblCompanyBankAccount.KeyField = "Id";
        tblCompanyBankAccount.AddId("Id").SetNullable(false);
        tblCompanyBankAccount.AddString("CompanyId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblCompanyBankAccount.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblCompanyBankAccount.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblCompanyBankAccount.AddString("BankName", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblCompanyBankAccount.AddString("Iban", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblCompanyBankAccount.AddString("SwiftBic", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true);
        tblCompanyBankAccount.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Currency";
        tblCompanyBankAccount.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblCompanyBankAccount.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
    }
    /// <summary>
    /// Registers the Warehouse module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Warehouse()
    {
        string SqlText = @"
select
   Warehouse.Id,
   Warehouse.Code,
   Warehouse.Name,
   Warehouse.CompanyId,
   Warehouse.BranchId,
   Warehouse.WarehouseTypeId,
   case
      when Warehouse.WarehouseTypeId = 0 then 'None'
      when Warehouse.WarehouseTypeId = 1 then 'Main'
      when Warehouse.WarehouseTypeId = 2 then 'Store'
      when Warehouse.WarehouseTypeId = 3 then 'Transit'
      when Warehouse.WarehouseTypeId = 4 then 'Production'
      when Warehouse.WarehouseTypeId = 5 then 'Scrap'
      when Warehouse.WarehouseTypeId = 6 then 'Virtual'
      else ''
   end as WarehouseType,
   Warehouse.AddressLine1,
   Warehouse.AddressLine2,
   Warehouse.City,
   Warehouse.PostalCode,
   Warehouse.CountryId,
   Warehouse.Phone,
   Warehouse.Email,
   Warehouse.ResponsiblePersonId,
   Warehouse.IsActive,
   Warehouse.IsVirtual,
   Warehouse.AllowNegativeStock,
   Warehouse.AffectsAvailability,
   Warehouse.Color,
   Warehouse.IconName,
   COALESCE(Company.Code, '') as Company__Code,
   COALESCE(Company.Name, '') as Company__Name,
   COALESCE(Company.Title, '') as Company__Title,
   COALESCE(Branch.Code, '') as Branch__Code,
   COALESCE(Branch.Name, '') as Branch__Name,
   COALESCE(Country.Code, '') as Country__Code,
   COALESCE(Country.Name, '') as Country__Name,
   COALESCE(ResponsiblePerson.Code, '') as ResponsiblePerson__Code,
   COALESCE(ResponsiblePerson.Name, '') as ResponsiblePerson__Name,
   COALESCE(ResponsiblePerson.Title, '') as ResponsiblePerson__Title
from
  Warehouse
    left join Company Company on Company.Id = Warehouse.CompanyId
    left join CompanyBranch Branch on Branch.Id = Warehouse.BranchId
    left join Country Country on Country.Id = Warehouse.CountryId
    left join Person ResponsiblePerson on ResponsiblePerson.Id = Warehouse.ResponsiblePersonId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Warehouse", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        Module.CodeProvider = "Warehouse";
        TableDef Table = Module.Table;
        Table.Name = "Warehouse";
        Table.KeyField = "Id";
        Table.FieldGroups.AddRange(["Address", "Settings", "Appearance", "Notes"]);
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("CompanyId", MaxLength: 40, Flags: FieldFlags.Required)
            .SetNullable(false).SetDefaultValue(SystemSchema.DefaultCompanyId).LookupSource = "Company";
        Table.AddString("BranchId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "CompanyBranch";
        Table.AddInteger("WarehouseTypeId", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").LookupSource = nameof(WarehouseType);
        Table.AddString("AddressLine1", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("AddressLine2", MaxLength: 160, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("City", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("CountryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address").LookupSource = "Country";
        Table.AddString("Phone", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("Email", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        Table.AddString("ResponsiblePersonId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Settings");
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true").SetGroup("Settings");
        Table.AddBoolean("IsVirtual", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false").SetGroup("Settings");
        Table.AddBoolean("AllowNegativeStock", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false").SetGroup("Settings");
        Table.AddBoolean("AffectsAvailability", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true").SetGroup("Settings");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo().SetGroup("Notes");
        TableDef tblResponsiblePerson = Table.AddJoin("ResponsiblePersonId", "Person", "ResponsiblePerson", "Id");
        Table.Fields.Get("ResponsiblePersonId").Locator = "Employee";
        tblResponsiblePerson.AddId("Id").SetNullable(false);
        tblResponsiblePerson.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblResponsiblePerson.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblResponsiblePerson.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        tblResponsiblePerson.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("AddressLine1", FieldName: "AddressLine1", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("AddressLine2", FieldName: "AddressLine2", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("AffectsAvailability", FieldName: "AffectsAvailability", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("AllowNegativeStock", FieldName: "AllowNegativeStock", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("Branch__Code", FieldName: "Branch__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Branch__Name", FieldName: "Branch__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("City", FieldName: "City", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Company__Code", FieldName: "Company__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Company__Name", FieldName: "Company__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Company__Title", FieldName: "Company__Title", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Code", FieldName: "Country__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Name", FieldName: "Country__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Email", FieldName: "Email", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("IsVirtual", FieldName: "IsVirtual", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("Phone", FieldName: "Phone", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("PostalCode", FieldName: "PostalCode", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ResponsiblePerson__Code", FieldName: "ResponsiblePerson__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ResponsiblePerson__Name", FieldName: "ResponsiblePerson__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ResponsiblePerson__Title", FieldName: "ResponsiblePerson__Title", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("WarehouseType", FieldName: "WarehouseType", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CompanyId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["BranchId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["WarehouseTypeId"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["WarehouseType"] = DataColumnType.Text;
        SelectDef.ColumnTypes["AddressLine1"] = DataColumnType.Text;
        SelectDef.ColumnTypes["AddressLine2"] = DataColumnType.Text;
        SelectDef.ColumnTypes["City"] = DataColumnType.Text;
        SelectDef.ColumnTypes["PostalCode"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CountryId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Phone"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Email"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ResponsiblePersonId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["IsVirtual"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["AllowNegativeStock"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["AffectsAvailability"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Company__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Company__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Company__Title"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Branch__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Branch__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Country__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Country__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ResponsiblePerson__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ResponsiblePerson__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ResponsiblePerson__Title"] = DataColumnType.Text;
        TableDef tblWarehouseLocation = Table.AddDetail("WarehouseLocation", "Id", "WarehouseId");
        tblWarehouseLocation.KeyField = "Id";
        tblWarehouseLocation.AddId("Id").SetNullable(false);
        tblWarehouseLocation.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false);
        tblWarehouseLocation.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblWarehouseLocation.AddString("Zone", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblWarehouseLocation.AddString("Aisle", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblWarehouseLocation.AddString("Rack", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblWarehouseLocation.AddString("Shelf", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblWarehouseLocation.AddString("Bin", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblWarehouseLocation.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblWarehouseLocation.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
    }

    /// <summary>
    /// Registers the product attribute group module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_ProductAttributeGroup()
    {
        string SqlText = @"
select
   ProductAttributeGroup.Id,
   ProductAttributeGroup.Name,
   ProductAttributeGroup.DisplayOrder,
   ProductAttributeGroup.IsActive
from
  ProductAttributeGroup
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("ProductAttributeGroup", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "ProductAttributeGroup";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddInteger("DisplayOrder", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("DisplayOrder", FieldName: "DisplayOrder", FilterDataType: DataFieldType.Integer);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["DisplayOrder"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }

    /// <summary>
    /// Registers the PaymentTerm module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_PaymentTerm()
    {
        string SqlText = @"
select
   PaymentTerm.Id,
   PaymentTerm.Code,
   PaymentTerm.Name,
   PaymentTerm.Days,
   PaymentTerm.IsActive
from
  PaymentTerm
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("PaymentTerm", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "PaymentTerm";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddInteger("Days", Flags: FieldFlags.Required).SetNullable(false);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Days", FieldName: "Days", FilterDataType: DataFieldType.Integer);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Days"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }
    /// <summary>
    /// Registers the PaymentMethod module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_PaymentMethod()
    {
        string SqlText = @"
select
   PaymentMethod.Id,
   PaymentMethod.Code,
   PaymentMethod.Name,
   PaymentMethod.IsActive
from
  PaymentMethod
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("PaymentMethod", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "PaymentMethod";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }
    /// <summary>
    /// Registers the CostCenter module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_CostCenter()
    {
        string SqlText = @"
select
   CostCenter.Id,
   CostCenter.Code,
   CostCenter.Name,
   CostCenter.ParentCostCenterId,
   CostCenter.ManagerPersonId,
   CostCenter.StartDate,
   CostCenter.EndDate,
   CostCenter.IsActive,
   CostCenter.Color,
   CostCenter.IconName,
   COALESCE(ManagerPerson.Code, '') as ManagerPerson__Code,
   COALESCE(ManagerPerson.Name, '') as ManagerPerson__Name,
   COALESCE(ManagerPerson.Title, '') as ManagerPerson__Title
from
  CostCenter
    left join Person ManagerPerson on ManagerPerson.Id = CostCenter.ManagerPersonId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("CostCenter", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "CostCenter";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("ParentCostCenterId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "CostCenter";
        Table.AddString("ManagerPersonId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddDate("StartDate", Flags: FieldFlags.None).SetNullable(true);
        Table.AddDate("EndDate", Flags: FieldFlags.None).SetNullable(true);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        TableDef tblManagerPerson = Table.AddJoin("ManagerPersonId", "Person", "ManagerPerson", "Id");
        Table.Fields.Get("ManagerPersonId").Locator = "Manager";
        tblManagerPerson.AddId("Id").SetNullable(false);
        tblManagerPerson.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblManagerPerson.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblManagerPerson.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        tblManagerPerson.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("EndDate", FieldName: "EndDate", FilterDataType: DataFieldType.Date);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("ManagerPerson__Code", FieldName: "ManagerPerson__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ManagerPerson__Name", FieldName: "ManagerPerson__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ManagerPerson__Title", FieldName: "ManagerPerson__Title", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("StartDate", FieldName: "StartDate", FilterDataType: DataFieldType.Date);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ParentCostCenterId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPersonId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["StartDate"] = DataColumnType.Date;
        SelectDef.ColumnTypes["EndDate"] = DataColumnType.Date;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPerson__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPerson__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPerson__Title"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the Project module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_Project()
    {
        string SqlText = @"
select
   Project.Id,
   Project.Code,
   Project.Name,
   Project.CustomerId,
   Project.ProjectStatusId,
   case
      when Project.ProjectStatusId = 0 then 'None'
      when Project.ProjectStatusId = 1 then 'Draft'
      when Project.ProjectStatusId = 2 then 'Active'
      when Project.ProjectStatusId = 3 then 'Suspended'
      when Project.ProjectStatusId = 4 then 'Completed'
      when Project.ProjectStatusId = 5 then 'Cancelled'
      else ''
   end as ProjectStatus,
   Project.StartDate,
   Project.EndDate,
   Project.CostCenterId,
   Project.ManagerPersonId,
   Project.IsActive,
   Project.Color,
   Project.IconName,
   COALESCE(Customer.Code, '') as Customer__Code,
   COALESCE(Customer.Name, '') as Customer__Name,
   COALESCE(Customer.Title, '') as Customer__Title,
   COALESCE(CostCenter.Code, '') as CostCenter__Code,
   COALESCE(CostCenter.Name, '') as CostCenter__Name,
   COALESCE(ManagerPerson.Code, '') as ManagerPerson__Code,
   COALESCE(ManagerPerson.Name, '') as ManagerPerson__Name,
   COALESCE(ManagerPerson.Title, '') as ManagerPerson__Title
from
  Project
    left join Person Customer on Customer.Id = Project.CustomerId
    left join CostCenter CostCenter on CostCenter.Id = Project.CostCenterId
    left join Person ManagerPerson on ManagerPerson.Id = Project.ManagerPersonId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("Project", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        Module.CodeProvider = "Project";
        TableDef Table = Module.Table;
        Table.Name = "Project";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("CustomerId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddInteger("ProjectStatusId", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").LookupSource = nameof(ProjectStatus);
        Table.AddDate("StartDate", Flags: FieldFlags.None).SetNullable(true);
        Table.AddDate("EndDate", Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("CostCenterId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("ManagerPersonId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        TableDef tblCustomer = Table.AddJoin("CustomerId", "Person", "Customer", "Id");
        Table.Fields.Get("CustomerId").Locator = "Customer";
        tblCustomer.AddId("Id").SetNullable(false);
        tblCustomer.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblCustomer.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblCustomer.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        tblCustomer.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        TableDef tblManagerPerson = Table.AddJoin("ManagerPersonId", "Person", "ManagerPerson", "Id");
        Table.Fields.Get("ManagerPersonId").Locator = "Manager";
        tblManagerPerson.AddId("Id").SetNullable(false);
        tblManagerPerson.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblManagerPerson.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblManagerPerson.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        tblManagerPerson.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("CostCenter__Code", FieldName: "CostCenter__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("CostCenter__Name", FieldName: "CostCenter__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Customer__Code", FieldName: "Customer__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Customer__Name", FieldName: "Customer__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Customer__Title", FieldName: "Customer__Title", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("EndDate", FieldName: "EndDate", FilterDataType: DataFieldType.Date);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("ManagerPerson__Code", FieldName: "ManagerPerson__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ManagerPerson__Name", FieldName: "ManagerPerson__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ManagerPerson__Title", FieldName: "ManagerPerson__Title", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("ProjectStatus", FieldName: "ProjectStatus", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("StartDate", FieldName: "StartDate", FilterDataType: DataFieldType.Date);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CustomerId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ProjectStatusId"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["ProjectStatus"] = DataColumnType.Text;
        SelectDef.ColumnTypes["StartDate"] = DataColumnType.Date;
        SelectDef.ColumnTypes["EndDate"] = DataColumnType.Date;
        SelectDef.ColumnTypes["CostCenterId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPersonId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Customer__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Customer__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Customer__Title"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CostCenter__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CostCenter__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPerson__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPerson__Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ManagerPerson__Title"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the PriceListType module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_PriceListType()
    {
        string SqlText = @"
select
   PriceListType.Id,
   PriceListType.Code,
   PriceListType.Name,
   PriceListType.CurrencyId,
   PriceListType.IsTaxIncluded,
   PriceListType.IsDefault,
   PriceListType.IsActive,
   PriceListType.Color,
   PriceListType.IconName,
   COALESCE(Currency.Code, '') as Currency__Code,
   COALESCE(Currency.Name, '') as Currency__Name
from
  PriceListType
    left join Currency Currency on Currency.Id = PriceListType.CurrencyId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("PriceListType", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "PriceListType";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Currency";
        Table.AddBoolean("IsTaxIncluded", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddBoolean("IsDefault", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Currency__Code", FieldName: "Currency__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Currency__Name", FieldName: "Currency__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("IsDefault", FieldName: "IsDefault", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("IsTaxIncluded", FieldName: "IsTaxIncluded", FilterDataType: DataFieldType.Boolean);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsTaxIncluded"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["IsDefault"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Color"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IconName"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Currency__Name"] = DataColumnType.Text;
    }
    /// <summary>
    /// Registers the TaxJurisdiction module adapted from TinyERP.
    /// </summary>
    static void RegisterModule_TaxJurisdiction()
    {
        string SqlText = @"
select
   TaxJurisdiction.Id,
   TaxJurisdiction.ParentId,
   TaxJurisdiction.CountryId,
   TaxJurisdiction.Code,
   TaxJurisdiction.Name,
   TaxJurisdiction.JurisdictionTypeId,
   case
      when TaxJurisdiction.JurisdictionTypeId = 0 then 'None'
      when TaxJurisdiction.JurisdictionTypeId = 1 then 'Country'
      when TaxJurisdiction.JurisdictionTypeId = 2 then 'State'
      when TaxJurisdiction.JurisdictionTypeId = 3 then 'County'
      when TaxJurisdiction.JurisdictionTypeId = 4 then 'City'
      when TaxJurisdiction.JurisdictionTypeId = 5 then 'Special'
      when TaxJurisdiction.JurisdictionTypeId = 6 then 'TaxZone'
      else ''
   end as TaxJurisdictionType,
   TaxJurisdiction.RegionCode,
   TaxJurisdiction.PostalCodePattern,
   TaxJurisdiction.IsActive,
   COALESCE(Country.Code, '') as Country__Code,
   COALESCE(Country.Name, '') as Country__Name
from
  TaxJurisdiction
    left join Country Country on Country.Id = TaxJurisdiction.CountryId
";
        ModuleDef Module = DataRegistry.AddOrUpdateModule("TaxJurisdiction", ListSelectSql: SqlText);
        if (Module.Table.Fields.Count > 0)
        {
            return;
        }
        TableDef Table = Module.Table;
        Table.Name = "TaxJurisdiction";
        Table.KeyField = "Id";
        Table.AddId("Id").SetNullable(false);
        Table.AddString("ParentId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "TaxJurisdiction";
        Table.AddString("CountryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "Country";
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        Table.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Table.AddInteger("JurisdictionTypeId", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("1").LookupSource = nameof(TaxJurisdictionType);
        Table.AddString("RegionCode", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddString("PostalCodePattern", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        Table.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Code", FieldName: "Country__Code", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("Country__Name", FieldName: "Country__Name", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        SelectDef.AddFilter("PostalCodePattern", FieldName: "PostalCodePattern", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("RegionCode", FieldName: "RegionCode", FilterDataType: DataFieldType.String);
        SelectDef.AddFilter("TaxJurisdictionType", FieldName: "TaxJurisdictionType", FilterDataType: DataFieldType.String);
        SelectDef.ColumnTypes["Id"] = DataColumnType.Text;
        SelectDef.ColumnTypes["ParentId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["CountryId"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Name"] = DataColumnType.Text;
        SelectDef.ColumnTypes["JurisdictionTypeId"] = DataColumnType.Integer;
        SelectDef.ColumnTypes["TaxJurisdictionType"] = DataColumnType.Text;
        SelectDef.ColumnTypes["RegionCode"] = DataColumnType.Text;
        SelectDef.ColumnTypes["PostalCodePattern"] = DataColumnType.Text;
        SelectDef.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        SelectDef.ColumnTypes["Country__Code"] = DataColumnType.Text;
        SelectDef.ColumnTypes["Country__Name"] = DataColumnType.Text;
    }

    // ● public
    /// <summary>
    /// Registers the initial MiniErp modules.
    /// </summary>
    public override void RegisterModules()
    {
        RegisterReference("AssetCategory", "Asset Categories", HasActive: true);
        RegisterReference("AssetLocation", "Asset Locations", HasActive: true);
        RegisterReference("AssetDepreciationMethod", "Asset Depreciation Methods", HasActive: true);
        RegisterFixedAsset();
        RegisterReference("Carrier", "Carriers", HasCode: true, HasActive: true);
        RegisterReference("DiscountCategory", "Discount Categories");
        RegisterReference("ExpenseCategory", "Expense Categories", HasCode: true);
        RegisterReference("ProductBrand", "Product Brands");
        RegisterReference("SalesPerson", "Salespeople", HasCode: true, HasActive: true, Numbered: true);
        RegisterReference("SupplierCategory", "Supplier Categories");
        RegisterStockReason();
        RegisterCashAccount();
        RegisterFiscalYear();
        RegisterPriceList();
        RegisterProductDimension();
        RegisterTaxClause();
        RegisterTaxRate();
        RegisterTaxRule();
        RegisterModule_Country();
        RegisterModule_Currency();
        RegisterModule_CustomerCategory();
        RegisterModule_TaxProductGroup();
        RegisterModule_Category();
        RegisterModule_UnitOfMeasure();
        RegisterModule_ProductGroup();
        RegisterModule_ProductAttributeGroup();
        RegisterModule_Product();
        RegisterModule_TaxOffice();
        RegisterModule_TaxBusinessGroup();
        RegisterModule_PersonRoleType();
        RegisterModule_ContactType();
        RegisterModule_Person();
        RegisterModule_Bank();
        RegisterPersonDetails();
        RegisterModule_Company();
        RegisterModule_Warehouse();
        RegisterModule_PaymentTerm();
        RegisterModule_PaymentMethod();
        RegisterModule_CostCenter();
        RegisterModule_Project();
        RegisterModule_PriceListType();
        RegisterModule_TaxJurisdiction();
    }
}
