namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>Registers the stock balances inquiry.</summary>
    static void RegisterStockBalance()
    {
        string SqlText = @"
select
   StockBalance.Id,
   StockBalance.ProductId,
   StockBalance.WarehouseId,
   StockBalance.PrimaryQuantity,
   StockBalance.TotalCostAmount,
   StockBalance.AverageUnitCost,
   StockBalance.LastMovementDate,
   StockBalance.LastMovementId,
   Product.Code as Product__Code,
   Product.Name as Product__Name,
   Warehouse.Code as Warehouse__Code,
   Warehouse.Name as Warehouse__Name,
   COALESCE(LastMovement.DocumentCode, '') as LastMovement__DocumentCode
from
  StockBalance
    left join Product Product on Product.Id = StockBalance.ProductId
    left join Warehouse Warehouse on Warehouse.Id = StockBalance.WarehouseId
    left join StockMovement LastMovement on LastMovement.Id = StockBalance.LastMovementId
";
        ModuleDef Module = DataRegistry.AddModule("StockBalance", TitleKey: "Stock Balances", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "StockBalance";
        tblTop.KeyField = "Id";
        tblTop.IsUiVisible = false;
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).LookupSource = "Warehouse";
        tblTop.AddDecimal("PrimaryQuantity", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDecimal("TotalCostAmount", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDecimal("AverageUnitCost", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDate("LastMovementDate", Flags: FieldFlags.ReadOnlyUI).SetNullable(true);
        tblTop.AddString("LastMovementId", MaxLength: 40, TitleKey: "Last Movement", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).Locator = "StockMovement";
        TableDef tblProduct = tblTop.AddJoin("ProductId", "Product", "Product", "Id");
        tblTop.Fields.Get("ProductId").Locator = "Product";
        tblProduct.AddId("Id").SetNullable(false);
        tblProduct.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblProduct.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblProduct.AddString("Barcode", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        TableDef tblLastMovement = tblTop.AddJoin("LastMovementId", "StockMovement", "LastMovement", "Id");
        tblLastMovement.AddId("Id").SetNullable(false);
        tblLastMovement.AddString("UnitOfMeasureName", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblLastMovement.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("AverageUnitCost", FieldName: "AverageUnitCost", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("LastMovementDate", FieldName: "LastMovementDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("PrimaryQuantity", FieldName: "PrimaryQuantity", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Product__Code", FieldName: "Product__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Product__Name", FieldName: "Product__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TotalCostAmount", FieldName: "TotalCostAmount", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Warehouse__Code", FieldName: "Warehouse__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Name", FieldName: "Warehouse__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("LastMovement__DocumentCode", FieldName: "LastMovement__DocumentCode", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["ProductId"] = DataColumnType.Text;
        Select.ColumnTypes["WarehouseId"] = DataColumnType.Text;
        Select.ColumnTypes["PrimaryQuantity"] = DataColumnType.Decimal;
        Select.ColumnTypes["TotalCostAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["AverageUnitCost"] = DataColumnType.Decimal;
        Select.ColumnTypes["LastMovementDate"] = DataColumnType.Date;
        Select.ColumnTypes["LastMovementId"] = DataColumnType.Text;
        Select.ColumnTypes["LastMovement__DocumentCode"] = DataColumnType.Text;
        Select.ColumnTypes["Product__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Product__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Name"] = DataColumnType.Text;
    }

    /// <summary>Registers the stock movements inquiry.</summary>
    static void RegisterStockMovement()
    {
        string SqlText = $@"
select
   StockMovement.Id,
   StockMovement.TradeTypeId,
   case
      when StockMovement.TradeTypeId = 0 then 'None'
      when StockMovement.TradeTypeId = 1 then 'Sales'
      when StockMovement.TradeTypeId = 2 then 'Purchases'
      when StockMovement.TradeTypeId = 3 then 'Warehouse'
      when StockMovement.TradeTypeId = 4 then 'Financial'
      when StockMovement.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   StockMovement.ProductId,
   StockMovement.WarehouseId,
   StockMovement.MovementDate,
   StockMovement.Direction,
   StockMovement.Quantity,
   StockMovement.PrimaryQuantity,
   StockMovement.UnitOfMeasureId,
   StockMovement.UnitOfMeasureName,
   StockMovement.UnitRatio,
   StockMovement.UnitCost,
   StockMovement.CostAmount,
   StockMovement.SourceModule,
   StockMovement.SourceTable,
   StockMovement.SourceId,
   StockMovement.DocumentTypeId,
   StockMovement.DocumentCode,
   StockMovement.DocumentDate,
   StockMovement.CreatedAt,
   Creator.UserName as CreatedBy,
   Product.Code as Product__Code,
   Product.Name as Product__Name,
   Warehouse.Code as Warehouse__Code,
   Warehouse.Name as Warehouse__Name,
   UnitOfMeasure.Code as UnitOfMeasure__Code,
   UnitOfMeasure.Name as UnitOfMeasure__Name,
   DocumentType.Code as DocumentType__Code,
   DocumentType.Name as DocumentType__Name
from
  StockMovement
    left join Product Product on Product.Id = StockMovement.ProductId
    left join Warehouse Warehouse on Warehouse.Id = StockMovement.WarehouseId
    left join UnitOfMeasure UnitOfMeasure on UnitOfMeasure.Id = StockMovement.UnitOfMeasureId
    left join DocumentType DocumentType on DocumentType.Id = StockMovement.DocumentTypeId
    left join {DbConfig.SysAppUserTableName} Creator on Creator.Id = StockMovement.CreatedBy
";
        ModuleDef Module = DataRegistry.AddModule("StockMovement", TitleKey: "Stock Movements", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "StockMovement";
        tblTop.KeyField = "Id";
        tblTop.IsUiVisible = false;
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddInteger("TradeTypeId", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).SetDefaultValue("0").LookupSource = nameof(TradeType);
        tblTop.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).LookupSource = "Warehouse";
        tblTop.AddDate("MovementDate", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddInteger("Direction", Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddDecimal("Quantity", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDecimal("PrimaryQuantity", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddString("UnitOfMeasureId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).LookupSource = "UnitOfMeasure";
        tblTop.AddString("UnitOfMeasureName", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetSnapshotOf("UnitOfMeasure.Name");
        tblTop.AddDecimal("UnitRatio", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("1");
        tblTop.AddDecimal("UnitCost", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDecimal("CostAmount", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddString("SourceModule", MaxLength: 64, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("SourceTable", MaxLength: 64, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("SourceId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.Hidden).SetNullable(false);
        tblTop.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).LookupSource = "DocumentType";
        tblTop.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddDate("DocumentDate", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).LookupSource = DbConfig.SysAppUserTableName;
        TableDef tblProduct = tblTop.AddJoin("ProductId", "Product", "Product", "Id");
        tblTop.Fields.Get("ProductId").Locator = "Product";
        tblProduct.AddId("Id").SetNullable(false);
        tblProduct.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblProduct.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblProduct.AddString("Barcode", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("CostAmount", FieldName: "CostAmount", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("CreatedAt", FieldName: "CreatedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("Direction", FieldName: "Direction", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("DocumentCode", FieldName: "DocumentCode", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentDate", FieldName: "DocumentDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("DocumentType__Code", FieldName: "DocumentType__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentType__Name", FieldName: "DocumentType__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("MovementDate", FieldName: "MovementDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("PrimaryQuantity", FieldName: "PrimaryQuantity", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Product__Code", FieldName: "Product__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Product__Name", FieldName: "Product__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Quantity", FieldName: "Quantity", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("SourceModule", FieldName: "SourceModule", FilterDataType: DataFieldType.String);
        Select.AddFilter("SourceTable", FieldName: "SourceTable", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("UnitCost", FieldName: "UnitCost", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("UnitOfMeasure__Code", FieldName: "UnitOfMeasure__Code", FilterDataType: DataFieldType.String);
        Select.DisplayLabels["UnitOfMeasure__Name"] = "Current Unit";
        Select.DisplayLabels["UnitOfMeasureName"] = "Recorded Unit";
        Select.AddFilter("UnitOfMeasure__Name", FieldName: "UnitOfMeasure__Name", FilterDataType: DataFieldType.String,
            TitleKey: Select.DisplayLabels["UnitOfMeasure__Name"]);
        Select.AddFilter("UnitOfMeasureName", FieldName: "UnitOfMeasureName", FilterDataType: DataFieldType.String,
            TitleKey: Select.DisplayLabels["UnitOfMeasureName"]);
        Select.AddFilter("UnitRatio", FieldName: "UnitRatio", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Warehouse__Code", FieldName: "Warehouse__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Name", FieldName: "Warehouse__Name", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["ProductId"] = DataColumnType.Text;
        Select.ColumnTypes["WarehouseId"] = DataColumnType.Text;
        Select.ColumnTypes["MovementDate"] = DataColumnType.Date;
        Select.ColumnTypes["Direction"] = DataColumnType.Integer;
        Select.ColumnTypes["Quantity"] = DataColumnType.Decimal;
        Select.ColumnTypes["PrimaryQuantity"] = DataColumnType.Decimal;
        Select.ColumnTypes["UnitOfMeasureId"] = DataColumnType.Text;
        Select.ColumnTypes["UnitOfMeasureName"] = DataColumnType.Text;
        Select.ColumnTypes["UnitRatio"] = DataColumnType.Decimal;
        Select.ColumnTypes["UnitCost"] = DataColumnType.Decimal;
        Select.ColumnTypes["CostAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["SourceModule"] = DataColumnType.Text;
        Select.ColumnTypes["SourceTable"] = DataColumnType.Text;
        Select.ColumnTypes["SourceId"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentCode"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentDate"] = DataColumnType.Date;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["Product__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Product__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Name"] = DataColumnType.Text;
        Select.ColumnTypes["UnitOfMeasure__Code"] = DataColumnType.Text;
        Select.ColumnTypes["UnitOfMeasure__Name"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Name"] = DataColumnType.Text;
    }

    /// <summary>Registers the stock reservations inquiry.</summary>
    static void RegisterStockReservation()
    {
        string SqlText = @"
select
   StockReservation.Id,
   StockReservation.ProductId,
   StockReservation.WarehouseId,
   StockReservation.ReservedQuantity,
   StockReservation.ExecutedQuantity,
   StockReservation.SourceModule,
   StockReservation.SourceTable,
   StockReservation.SourceId,
   StockReservation.SourceLineId,
   StockReservation.CreatedAt,
   Product.Code as Product__Code,
   Product.Name as Product__Name,
   Warehouse.Code as Warehouse__Code,
   Warehouse.Name as Warehouse__Name
from
  StockReservation
    left join Product Product on Product.Id = StockReservation.ProductId
    left join Warehouse Warehouse on Warehouse.Id = StockReservation.WarehouseId
";
        ModuleDef Module = DataRegistry.AddModule("StockReservation", TitleKey: "Stock Reservations", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "StockReservation";
        tblTop.KeyField = "Id";
        tblTop.IsUiVisible = false;
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("WarehouseId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Warehouse";
        tblTop.AddDecimal("ReservedQuantity", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDecimal("ExecutedQuantity", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblTop.AddString("SourceModule", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("SourceTable", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("SourceId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblTop.AddString("SourceLineId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblTop.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        TableDef tblProduct = tblTop.AddJoin("ProductId", "Product", "Product", "Id");
        tblTop.Fields.Get("ProductId").Locator = "Product";
        tblProduct.AddId("Id").SetNullable(false);
        tblProduct.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblProduct.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblProduct.AddString("Barcode", MaxLength: 64, Flags: FieldFlags.None).SetNullable(true);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("CreatedAt", FieldName: "CreatedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("ExecutedQuantity", FieldName: "ExecutedQuantity", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Product__Code", FieldName: "Product__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Product__Name", FieldName: "Product__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("ReservedQuantity", FieldName: "ReservedQuantity", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("SourceModule", FieldName: "SourceModule", FilterDataType: DataFieldType.String);
        Select.AddFilter("SourceTable", FieldName: "SourceTable", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Code", FieldName: "Warehouse__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Warehouse__Name", FieldName: "Warehouse__Name", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["ProductId"] = DataColumnType.Text;
        Select.ColumnTypes["WarehouseId"] = DataColumnType.Text;
        Select.ColumnTypes["ReservedQuantity"] = DataColumnType.Decimal;
        Select.ColumnTypes["ExecutedQuantity"] = DataColumnType.Decimal;
        Select.ColumnTypes["SourceModule"] = DataColumnType.Text;
        Select.ColumnTypes["SourceTable"] = DataColumnType.Text;
        Select.ColumnTypes["SourceId"] = DataColumnType.Text;
        Select.ColumnTypes["SourceLineId"] = DataColumnType.Text;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["Product__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Product__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Name"] = DataColumnType.Text;
    }
}
