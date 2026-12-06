namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>
    /// Registers inventory transactions and their product, unit and cost columns.
    /// </summary>
    static void RegisterStockTrade()
    {
        const string SqlText = @"
select S.Id, S.Code, S.DocumentDate, S.OperationTypeId as Operation, W.Name as Warehouse,
       D.Name as Destination, S.TotalCostAmount, S.StatusId as Status
from StockTrade S
join Warehouse W on W.Id = S.WarehouseId
left join Warehouse D on D.Id = S.ToWarehouseId
order by S.DocumentDate desc, S.Code";
        ModuleDef Module = DataRegistry.AddModule("StockTrade", TitleKey: "Stock Transactions",
            ClassName: typeof(StockTradeDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-StockTrade";
        TableDef Table = Module.Table;
        Table.Name = "StockTrade";
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("StatusId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("OperationTypeId", TitleKey: "Operation", Flags: FieldFlags.Required).LookupSource = nameof(StockTradeOperation);
        Table.AddBoolean("IsCancelled", Flags: FieldFlags.Hidden).SetDefaultValue("false");
        Table.AddString("CancelsStockTradeId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("CancelledByStockTradeId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddDate("DocumentDate", Flags: FieldFlags.Required);
        Table.AddDate("PostingDate", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Warehouse";
        Table.AddString("ToWarehouseId", MaxLength: 40, TitleKey: "Destination Warehouse").LookupSource = "Warehouse";
        Table.AddDecimal("TotalCostAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.Memo).SetLargeMemo();
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddDateTime("ModifiedAt", Flags: FieldFlags.Hidden);
        Table.AddString("ModifiedBy", MaxLength: 40, Flags: FieldFlags.Hidden);

        TableDef Lines = Table.AddDetail("StockTradeLine", "Id", "StockTradeId");
        Lines.TitleKey = "Lines";
        Lines.AddId();
        Lines.AddString("StockTradeId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Lines.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).Locator = "Product";
        TableDef Product = Lines.AddJoin("ProductId", "Product", "Product", "Id");
        Product.AddString("Code", MaxLength: 40);
        Product.AddString("Name", MaxLength: 96);
        Lines.AddString("ProductCode", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddString("ProductName", MaxLength: 128, Flags: FieldFlags.Hidden);
        Lines.AddString("WarehouseId", MaxLength: 40).LookupSource = "Warehouse";
        Lines.AddString("UnitOfMeasureId", MaxLength: 40, TitleKey: "Unit of Measure").LookupSource = "UnitOfMeasure";
        Lines.AddString("UnitOfMeasureName", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddDecimal("UnitRatio", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("1");
        Lines.AddDecimal("Quantity", Decimals: 4).SetDefaultValue("1");
        Lines.AddDecimal("PrimaryQuantity", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddDecimal("UnitCost", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("CostAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddString("SourceStockTradeLineId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddString("Remarks", MaxLength: 512);

        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentDate", FieldName: "DocumentDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("Warehouse", FieldName: "Warehouse", FilterDataType: DataFieldType.String);
    }
}
