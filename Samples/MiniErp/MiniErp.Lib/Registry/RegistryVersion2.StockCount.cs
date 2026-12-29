namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>
    /// Registers stock counts and their inventory snapshot lines.
    /// </summary>
    static void RegisterStockCount()
    {
        string SqlText = $@"
select
   StockCount.Id,
   StockCount.DocumentTypeId,
   StockCount.Code,
   StockCount.TradeTypeId,
   case
      when StockCount.TradeTypeId = 0 then 'None'
      when StockCount.TradeTypeId = 1 then 'Sales'
      when StockCount.TradeTypeId = 2 then 'Purchases'
      when StockCount.TradeTypeId = 3 then 'Warehouse'
      when StockCount.TradeTypeId = 4 then 'Financial'
      when StockCount.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   StockCount.StatusId,
   case
      when StockCount.StatusId = 0 then 'None'
      when StockCount.StatusId = 1 then 'Draft'
      when StockCount.StatusId = 2 then 'Posted'
      when StockCount.StatusId = 3 then 'Cancelled'
      when StockCount.StatusId = 4 then 'Completed'
      else ''
   end as TradeStatus,
   StockCount.WarehouseId,
   StockCount.CountDate,
   StockCount.CancelledDocumentId,
   StockCount.CancellationDocumentId,
   StockCount.CreatedAt,
   CreatedBy.UserName as CreatedBy,
   StockCount.ModifiedAt,
   ModifiedBy.UserName as ModifiedBy,
   COALESCE(DocumentType.Code, '') as DocumentType__Code,
   COALESCE(DocumentType.Name, '') as DocumentType__Name,
   COALESCE(Warehouse.Code, '') as Warehouse__Code,
   COALESCE(Warehouse.Name, '') as Warehouse__Name,
   COALESCE(CancelledDocument.Code, '') as CancelledDocument__Code,
   COALESCE(CancellationDocument.Code, '') as CancellationDocument__Code
from
  StockCount
    left join StockCount CancelledDocument on CancelledDocument.Id = StockCount.CancelledDocumentId
    left join StockCount CancellationDocument on CancellationDocument.Id = StockCount.CancellationDocumentId
    left join DocumentType DocumentType on DocumentType.Id = StockCount.DocumentTypeId
    left join Warehouse Warehouse on Warehouse.Id = StockCount.WarehouseId
    left join {DbConfig.SysAppUserTableName} CreatedBy on CreatedBy.Id = StockCount.CreatedBy
    left join {DbConfig.SysAppUserTableName} ModifiedBy on ModifiedBy.Id = StockCount.ModifiedBy
";
        ModuleDef Module = DataRegistry.AddModule("StockCount", TitleKey: "Stock Counts",
            ClassName: typeof(StockCountDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-StockCount";
        TableDef Table = Module.Table;
        Table.Name = "StockCount";
        Table.FieldGroups.AddRange(["Relations", "Audit", "Notes"]);
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, TitleKey: "Document Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = "DocumentType";
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", TitleKey: "Trade Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeType);
        Table.AddInteger("StatusId", TitleKey: "Status", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeStatus);
        Table.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Warehouse";
        Table.AddDate("CountDate", Flags: FieldFlags.Required);
        Table.AddTextBlob("Remarks", Group: "Notes");
        Table.AddString("CancelledDocumentId", MaxLength: 40, TitleKey: "Cancels Document", Group: "Relations", Flags: FieldFlags.ReadOnlyUI).Locator = "StockCount";
        Table.AddJoin("CancelledDocumentId", "StockCount", "CancelledDocument", "Id").AddString("Code", MaxLength: 40);
        Table.AddString("CancellationDocumentId", MaxLength: 40, TitleKey: "Cancelled By Document", Group: "Relations", Flags: FieldFlags.ReadOnlyUI).Locator = "StockCount";
        Table.AddJoin("CancellationDocumentId", "StockCount", "CancellationDocument", "Id").AddString("Code", MaxLength: 40);
        Table.AddDateTime("CreatedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("ModifiedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("ModifiedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;

        TableDef Lines = Table.AddDetail("StockCountLine", "Id", "StockCountId");
        Lines.TitleKey = "Lines";
        Lines.AddId();
        Lines.AddString("StockCountId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Lines.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).Locator = "Product";
        TableDef Product = Lines.AddJoin("ProductId", "Product", "Product", "Id");
        Product.AddString("Code", MaxLength: 40);
        Product.AddString("Name", MaxLength: 96);
        Lines.AddString("ProductCode", MaxLength: 40, Flags: FieldFlags.None).SetSnapshotOf("Product.Code");
        Lines.AddString("ProductName", MaxLength: 96, Flags: FieldFlags.None).SetSnapshotOf("Product.Name");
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
        Select.AddFilter("CreatedAt", FieldName: "CreatedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentType__Code", FieldName: "DocumentType__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentType__Name", FieldName: "DocumentType__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("ModifiedAt", FieldName: "ModifiedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("ModifiedBy", FieldName: "ModifiedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeStatus", FieldName: "TradeStatus", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Code", FieldName: "Warehouse__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Name", FieldName: "Warehouse__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelledDocument__Code", FieldName: "CancelledDocument__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancellationDocument__Code", FieldName: "CancellationDocument__Code", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["StatusId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeStatus"] = DataColumnType.Text;
        Select.ColumnTypes["WarehouseId"] = DataColumnType.Text;
        Select.ColumnTypes["CountDate"] = DataColumnType.Date;
        Select.ColumnTypes["CancelledDocumentId"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationDocumentId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledDocument__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationDocument__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["ModifiedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["ModifiedBy"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Name"] = DataColumnType.Text;
    }
}
