namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>
    /// Registers stock counts and their inventory snapshot lines.
    /// </summary>
    static void RegisterStockCount()
    {
        const string SqlText = @"
select S.Id, S.Code, S.CountDate, W.Name as Warehouse, S.StatusId as Status
from StockCount S
join Warehouse W on W.Id = S.WarehouseId
order by S.CountDate desc, S.Code";
        ModuleDef Module = DataRegistry.AddModule("StockCount", TitleKey: "Stock Counts",
            ClassName: typeof(StockCountDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-StockCount";
        TableDef Table = Module.Table;
        Table.Name = "StockCount";
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("StatusId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddDate("CountDate", Flags: FieldFlags.Required);
        Table.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Warehouse";
        Table.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.Memo).SetLargeMemo();
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddDateTime("ModifiedAt", Flags: FieldFlags.Hidden);
        Table.AddString("ModifiedBy", MaxLength: 40, Flags: FieldFlags.Hidden);

        TableDef Lines = Table.AddDetail("StockCountLine", "Id", "StockCountId");
        Lines.TitleKey = "Lines";
        Lines.AddId();
        Lines.AddString("StockCountId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Lines.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).Locator = "Product";
        TableDef Product = Lines.AddJoin("ProductId", "Product", "Product", "Id");
        Product.AddString("Code", MaxLength: 40);
        Product.AddString("Name", MaxLength: 96);
        Lines.AddString("ProductCode", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddString("ProductName", MaxLength: 96, Flags: FieldFlags.Hidden);
        Lines.AddString("UnitOfMeasureId", MaxLength: 40, TitleKey: "Primary Unit", Flags: FieldFlags.ReadOnlyUI).LookupSource = "UnitOfMeasure";
        Lines.AddDecimal("SystemQuantity", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddDecimal("CountedQuantity", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("DifferenceQuantity", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddDecimal("UnitCost", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("DifferenceCostAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddString("Remarks", MaxLength: 512);

        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CountDate", FieldName: "CountDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("Warehouse", FieldName: "Warehouse", FilterDataType: DataFieldType.String);
    }
}
