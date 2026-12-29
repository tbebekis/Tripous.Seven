namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>
    /// Registers inventory transactions and their product, unit and cost columns.
    /// </summary>
    static void RegisterStockTrade()
    {
        string SqlText = $@"
select
   StockTrade.Id,
   StockTrade.DocumentTypeId,
   StockTrade.Code,
   StockTrade.TradeTypeId,
   case
      when StockTrade.TradeTypeId = 0 then 'None'
      when StockTrade.TradeTypeId = 1 then 'Sales'
      when StockTrade.TradeTypeId = 2 then 'Purchases'
      when StockTrade.TradeTypeId = 3 then 'Warehouse'
      when StockTrade.TradeTypeId = 4 then 'Financial'
      when StockTrade.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   StockTrade.OperationTypeId,
   case
      when StockTrade.OperationTypeId = 0 then 'None'
      when StockTrade.OperationTypeId = 1 then 'Transfer'
      when StockTrade.OperationTypeId = 2 then 'Receipt'
      when StockTrade.OperationTypeId = 3 then 'Issue'
      else ''
   end as StockTradeOperation,
   StockTrade.StatusId,
   case
      when StockTrade.StatusId = 0 then 'None'
      when StockTrade.StatusId = 1 then 'Draft'
      when StockTrade.StatusId = 2 then 'Posted'
      when StockTrade.StatusId = 3 then 'Cancelled'
      when StockTrade.StatusId = 4 then 'Completed'
      else ''
   end as TradeStatus,
   StockTrade.WarehouseId,
   StockTrade.ToWarehouseId,
   StockTrade.DocumentDate,
   StockTrade.PostingDate,
   StockTrade.IsLocked,
   StockTrade.IsCancelled,
   StockTrade.TotalCostAmount,
   StockTrade.Remarks,
   StockTrade.CancelsStockTradeId,
   StockTrade.CancelledByStockTradeId,
   StockTrade.CreatedAt,
   CreatedBy.UserName as CreatedBy,
   StockTrade.ModifiedAt,
   ModifiedBy.UserName as ModifiedBy,
   StockTrade.PostedAt,
   PostedBy.UserName as PostedBy,
   StockTrade.CancelledAt,
   CancelledBy.UserName as CancelledBy,
   COALESCE(DocumentType.Code, '') as DocumentType__Code,
   COALESCE(DocumentType.Name, '') as DocumentType__Name,
   COALESCE(Warehouse.Code, '') as Warehouse__Code,
   COALESCE(Warehouse.Name, '') as Warehouse__Name,
   COALESCE(ToWarehouse.Code, '') as ToWarehouse__Code,
   COALESCE(ToWarehouse.Name, '') as ToWarehouse__Name,
   COALESCE(CancelsStockTrade.Code, '') as CancelsStockTrade__Code,
   COALESCE(CancelledByStockTrade.Code, '') as CancelledByStockTrade__Code
from
  StockTrade
    left join StockTrade CancelsStockTrade on CancelsStockTrade.Id = StockTrade.CancelsStockTradeId
    left join StockTrade CancelledByStockTrade on CancelledByStockTrade.Id = StockTrade.CancelledByStockTradeId
    left join DocumentType DocumentType on DocumentType.Id = StockTrade.DocumentTypeId
    left join Warehouse Warehouse on Warehouse.Id = StockTrade.WarehouseId
    left join Warehouse ToWarehouse on ToWarehouse.Id = StockTrade.ToWarehouseId
    left join {DbConfig.SysAppUserTableName} CreatedBy on CreatedBy.Id = StockTrade.CreatedBy
    left join {DbConfig.SysAppUserTableName} ModifiedBy on ModifiedBy.Id = StockTrade.ModifiedBy
    left join {DbConfig.SysAppUserTableName} PostedBy on PostedBy.Id = StockTrade.PostedBy
    left join {DbConfig.SysAppUserTableName} CancelledBy on CancelledBy.Id = StockTrade.CancelledBy
";
        ModuleDef Module = DataRegistry.AddModule("StockTrade", TitleKey: "Stock Transactions",
            ClassName: typeof(StockTradeDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-StockTrade";
        TableDef Table = Module.Table;
        Table.Name = "StockTrade";
        Table.FieldGroups.AddRange(["Totals", "Relations", "Audit", "Notes"]);
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, TitleKey: "Document Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = "DocumentType";
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", TitleKey: "Trade Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeType);
        Table.AddInteger("OperationTypeId", TitleKey: "Operation", Flags: FieldFlags.Required).LookupSource = nameof(StockTradeOperation);
        Table.AddInteger("StatusId", TitleKey: "Status", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeStatus);
        Table.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Warehouse";
        Table.AddString("ToWarehouseId", MaxLength: 40, TitleKey: "Destination").LookupSource = "Warehouse";
        Table.AddDate("DocumentDate", Flags: FieldFlags.Required);
        Table.AddDate("PostingDate", Flags: FieldFlags.ReadOnlyUI);
        Table.AddBoolean("IsLocked", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("false");
        Table.AddBoolean("IsCancelled", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("false");
        Table.AddDecimal("TotalCostAmount", Group: "Totals", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddString("Remarks", MaxLength: 512, Group: "Notes", Flags: FieldFlags.Memo);
        Table.AddString("CancelsStockTradeId", MaxLength: 40, TitleKey: "Cancels Document", Group: "Relations", Flags: FieldFlags.ReadOnlyUI).Locator = "StockTrade";
        Table.AddJoin("CancelsStockTradeId", "StockTrade", "CancelsStockTrade", "Id").AddString("Code", MaxLength: 40);
        Table.AddString("CancelledByStockTradeId", MaxLength: 40, TitleKey: "Cancelled By Document", Group: "Relations", Flags: FieldFlags.ReadOnlyUI).Locator = "StockTrade";
        Table.AddJoin("CancelledByStockTradeId", "StockTrade", "CancelledByStockTrade", "Id").AddString("Code", MaxLength: 40);
        Table.AddDateTime("CreatedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("ModifiedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("ModifiedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("PostedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("PostedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("CancelledAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("CancelledBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;

        TableDef Lines = Table.AddDetail("StockTradeLine", "Id", "StockTradeId");
        Lines.TitleKey = "Lines";
        Lines.AddId();
        Lines.AddString("StockTradeId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Lines.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).Locator = "Product";
        TableDef Product = Lines.AddJoin("ProductId", "Product", "Product", "Id");
        Product.AddString("Code", MaxLength: 40);
        Product.AddString("Name", MaxLength: 96);
        Lines.AddString("ProductCode", MaxLength: 40, Flags: FieldFlags.None).SetSnapshotOf("Product.Code");
        Lines.AddString("ProductName", MaxLength: 128, Flags: FieldFlags.None).SetSnapshotOf("Product.Name");
        Lines.AddString("WarehouseId", MaxLength: 40).LookupSource = "Warehouse";
        Lines.AddString("UnitOfMeasureId", MaxLength: 40, TitleKey: "Unit of Measure").LookupSource = "UnitOfMeasure";
        Lines.AddString("UnitOfMeasureName", MaxLength: 40, Flags: FieldFlags.Hidden).SetSnapshotOf("UnitOfMeasure.Name");
        Lines.AddDecimal("UnitRatio", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("1");
        Lines.AddDecimal("Quantity", Decimals: 4).SetDefaultValue("1");
        Lines.AddDecimal("PrimaryQuantity", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddDecimal("UnitCost", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("CostAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddString("SourceTradeLineId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddString("SourceStockTradeLineId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddString("Remarks", MaxLength: 512);

        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("CancelledAt", FieldName: "CancelledAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CancelledBy", FieldName: "CancelledBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CreatedAt", FieldName: "CreatedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentDate", FieldName: "DocumentDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("DocumentType__Code", FieldName: "DocumentType__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentType__Name", FieldName: "DocumentType__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsCancelled", FieldName: "IsCancelled", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsLocked", FieldName: "IsLocked", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("ModifiedAt", FieldName: "ModifiedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("ModifiedBy", FieldName: "ModifiedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("PostedAt", FieldName: "PostedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("PostedBy", FieldName: "PostedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("PostingDate", FieldName: "PostingDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("Remarks", FieldName: "Remarks", FilterDataType: DataFieldType.String);
        Select.AddFilter("StockTradeOperation", FieldName: "StockTradeOperation", FilterDataType: DataFieldType.String);
        Select.AddFilter("TotalCostAmount", FieldName: "TotalCostAmount", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("ToWarehouse__Code", FieldName: "ToWarehouse__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("ToWarehouse__Name", FieldName: "ToWarehouse__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeStatus", FieldName: "TradeStatus", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Code", FieldName: "Warehouse__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Name", FieldName: "Warehouse__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelsStockTrade__Code", FieldName: "CancelsStockTrade__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelledByStockTrade__Code", FieldName: "CancelledByStockTrade__Code", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["OperationTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["StockTradeOperation"] = DataColumnType.Text;
        Select.ColumnTypes["StatusId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeStatus"] = DataColumnType.Text;
        Select.ColumnTypes["WarehouseId"] = DataColumnType.Text;
        Select.ColumnTypes["ToWarehouseId"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentDate"] = DataColumnType.Date;
        Select.ColumnTypes["PostingDate"] = DataColumnType.Date;
        Select.ColumnTypes["IsLocked"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsCancelled"] = DataColumnType.Boolean;
        Select.ColumnTypes["TotalCostAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["Remarks"] = DataColumnType.Text;
        Select.ColumnTypes["CancelsStockTradeId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledByStockTradeId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelsStockTrade__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledByStockTrade__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["ModifiedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["ModifiedBy"] = DataColumnType.Text;
        Select.ColumnTypes["PostedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["PostedBy"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CancelledBy"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Name"] = DataColumnType.Text;
        Select.ColumnTypes["ToWarehouse__Code"] = DataColumnType.Text;
        Select.ColumnTypes["ToWarehouse__Name"] = DataColumnType.Text;
    }
}
