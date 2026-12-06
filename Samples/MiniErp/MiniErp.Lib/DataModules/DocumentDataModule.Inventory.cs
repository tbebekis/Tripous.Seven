namespace MiniErp.Lib;

public abstract partial class DocumentDataModule
{
    /// <summary>
    /// Rounds stock quantities and costs to document precision.
    /// </summary>
    protected static decimal RoundStockAmount(decimal Value)
    {
        return Math.Round(Value, 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Locks the balance after the warehouse has been locked.
    /// </summary>
    protected DataRow LockStockBalance(DbTransaction Transaction, object ProductId, object WarehouseId)
    {
        SqlParams Key = new SqlParams().Add("ProductId", ProductId).Add("WarehouseId", WarehouseId);
        object Id = Store.SelectResult(Transaction,
            "select Id from StockBalance where ProductId = :ProductId and WarehouseId = :WarehouseId", null, Key);
        return Sys.IsNull(Id) ? null : LockRow(Transaction, "StockBalance", Id);
    }

    /// <summary>
    /// Writes one stock movement and updates the locked product and warehouse balance.
    /// </summary>
    protected void ApplyStockMovement(DbTransaction Transaction, string Code, DataRow Line, DataRow Warehouse, DataRow Balance,
        int Direction, decimal PrimaryQuantity, decimal UnitCost, decimal Cost, DateTime DocumentDate, bool RejectNegativeValue = false)
    {
        WriteStockMovement(Transaction, Code, Line, Warehouse, Balance, Direction, Line.Field<decimal>("Quantity"),
            PrimaryQuantity, Line["UnitOfMeasureName"], Line.Field<decimal>("UnitRatio"), UnitCost, Cost, DocumentDate, DateTime.Today,
            RejectNegativeValue);
    }

    /// <summary>
    /// Writes a stock count adjustment in the primary unit, dated on the count date.
    /// </summary>
    protected void ApplyStockCountMovement(DbTransaction Transaction, string Code, DataRow Line, DataRow Warehouse, DataRow Balance,
        int Direction, decimal Quantity, object UnitName, decimal UnitCost, decimal Cost, DateTime CountDate)
    {
        WriteStockMovement(Transaction, Code, Line, Warehouse, Balance, Direction, Quantity,
            Quantity, UnitName, 1m, UnitCost, Cost, CountDate, CountDate, RejectNegativeValue: false);
    }

    /// <summary>
    /// Stores a movement and its resulting balance using the values appropriate to its source document.
    /// </summary>
    void WriteStockMovement(DbTransaction Transaction, string Code, DataRow Line, DataRow Warehouse, DataRow Balance,
        int Direction, decimal DocumentQuantity, decimal PrimaryQuantity, object UnitName, decimal UnitRatio,
        decimal UnitCost, decimal Cost, DateTime DocumentDate, DateTime Date, bool RejectNegativeValue)
    {
        object ProductId = Line["ProductId"];
        object WarehouseId = Warehouse["Id"];
        decimal CurrentQuantity = Balance == null ? 0 : Convert.ToDecimal(Balance["PrimaryQuantity"]);
        decimal CurrentCost = Balance == null ? 0 : Convert.ToDecimal(Balance["TotalCostAmount"]);
        decimal Quantity = RoundStockAmount(CurrentQuantity + Direction * PrimaryQuantity);
        if (Quantity < 0 && !Convert.ToBoolean(Warehouse["AllowNegativeStock"]))
        {
            throw new InvalidOperationException("Stock quantity cannot become negative.");
        }
        decimal TotalCost = RoundStockAmount(CurrentCost + Direction * Cost);
        if (RejectNegativeValue && Quantity >= 0 && TotalCost < 0)
        {
            throw new InvalidOperationException("Stock value cannot become negative.");
        }
        if (Quantity == 0)
        {
            TotalCost = 0;
        }
        string MovementId = Guid.NewGuid().ToString("D");
        Store.ExecSql(Transaction, @"
insert into StockMovement
    (Id, TradeTypeId, ProductId, WarehouseId, MovementDate, Direction, Quantity, PrimaryQuantity,
     UnitOfMeasureId, UnitOfMeasureName, UnitRatio, UnitCost, CostAmount, SourceModule, SourceTable, SourceId,
     DocumentTypeId, DocumentCode, DocumentDate, CreatedAt, CreatedBy)
values
    (:Id, :TradeTypeId, :ProductId, :WarehouseId, :MovementDate, :Direction, :Quantity, :PrimaryQuantity,
     :UnitId, :UnitName, :Ratio, :UnitCost, :Cost, :SourceModule, :SourceTable, :SourceId,
     :DocumentTypeId, :DocumentCode, :DocumentDate, :CreatedAt, :CreatedBy)",
            new SqlParams().Add("Id", MovementId).Add("TradeTypeId", CurrentRow["TradeTypeId"])
                .Add("ProductId", ProductId).Add("WarehouseId", WarehouseId).Add("MovementDate", Date)
                .Add("Direction", Direction).Add("Quantity", DocumentQuantity).Add("PrimaryQuantity", PrimaryQuantity)
                .Add("UnitId", Line["UnitOfMeasureId"]).Add("UnitName", UnitName).Add("Ratio", UnitRatio)
                .Add("UnitCost", UnitCost).Add("Cost", Cost).Add("SourceModule", ModuleDef.Name).Add("SourceTable", Line.Table.TableName).Add("SourceId", Line["Id"])
                .Add("DocumentTypeId", CurrentRow["DocumentTypeId"]).Add("DocumentCode", Code).Add("DocumentDate", DocumentDate)
                .Add("CreatedAt", DateTime.UtcNow).Add("CreatedBy", CurrentUserId));

        SqlParams Values = new SqlParams().Add("Quantity", Quantity).Add("TotalCost", TotalCost)
            .Add("AverageCost", Quantity == 0 ? 0 : RoundStockAmount(TotalCost / Quantity))
            .Add("Date", Date).Add("MovementId", MovementId);
        if (Balance == null)
        {
            Store.ExecSql(Transaction, @"
insert into StockBalance
    (Id, ProductId, WarehouseId, PrimaryQuantity, TotalCostAmount, AverageUnitCost, LastMovementDate, LastMovementId)
values (:Id, :ProductId, :WarehouseId, :Quantity, :TotalCost, :AverageCost, :Date, :MovementId)",
                Values.Add("Id", Guid.NewGuid().ToString("D")).Add("ProductId", ProductId).Add("WarehouseId", WarehouseId));
        }
        else
        {
            Store.ExecSql(Transaction, @"
update StockBalance
set PrimaryQuantity = :Quantity, TotalCostAmount = :TotalCost, AverageUnitCost = :AverageCost,
    LastMovementDate = :Date, LastMovementId = :MovementId
where Id = :Id", Values.Add("Id", Balance["Id"]));
        }
    }
}
