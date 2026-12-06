namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    /// <summary>
    /// Creates movements and adjusts stock balances before committing the document post.
    /// </summary>
    protected void PostStockMovements(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        int Direction = Convert.ToInt32(DocumentType["StockDirection"]);
        if (!Convert.ToBoolean(DocumentType["AffectsStock"]) || Direction == 0)
        {
            return;
        }

        foreach (DataRow Line in GetTable("TradeLine").Rows.Cast<DataRow>()
            .OrderBy(Row => Row.Field<string>("WarehouseId"), StringComparer.OrdinalIgnoreCase)
            .ThenBy(Row => Row.Field<string>("ProductId"), StringComparer.OrdinalIgnoreCase))
        {
            PostStockMovement(Transaction, Code, Direction, Line);
        }
    }

    /// <summary>
    /// Resolves warehouse and unit defaults when saving stock-affecting lines.
    /// </summary>
    protected void PrepareStockLines()
    {
        foreach (DataRow Line in GetTable("TradeLine").Rows.Cast<DataRow>().Where(Row => Row.RowState != DataRowState.Deleted))
        {
            if (Line.IsNull("WarehouseId"))
            {
                Line["WarehouseId"] = CurrentRow["WarehouseId"];
            }
            if (Line.IsNull("WarehouseId"))
            {
                throw new InvalidOperationException("Select a warehouse for each delivery line.");
            }

            DataRow Unit = Store.SelectResults(@"
select U.Id, U.Name, P.PrimaryUnitOfMeasureId, PU.Ratio
from Product P
join UnitOfMeasure U on U.Id = coalesce(:Unit, P.PrimaryUnitOfMeasureId)
left join ProductUnitOfMeasure PU on PU.ProductId = P.Id and PU.UnitId = U.Id
where P.Id = :Product",
                new SqlParams().Add("Product", Line["ProductId"]).Add("Unit", Line["UnitOfMeasureId"]));
            if (Unit == null || (!Equals(Unit["Id"], Unit["PrimaryUnitOfMeasureId"]) && Unit.IsNull("Ratio")))
            {
                throw new InvalidOperationException("An applicable unit of measure is required.");
            }

            decimal Ratio = Equals(Unit["Id"], Unit["PrimaryUnitOfMeasureId"]) ? 1m : Convert.ToDecimal(Unit["Ratio"]);
            Line["UnitOfMeasureId"] = Unit["Id"];
            Line["UnitOfMeasureName"] = Unit["Name"];
            Line["UnitRatio"] = Ratio;
            Line["PrimaryUnitQuantity"] = RoundAmount(Line.Field<decimal>("Quantity") * Ratio);
        }
    }

    /// <summary>
    /// Records a stock movement at average cost and updates its product and warehouse balance.
    /// </summary>
    void PostStockMovement(DbTransaction Transaction, string Code, int Direction, DataRow Line)
    {
        object ProductId = Line["ProductId"];
        object WarehouseId = Line["WarehouseId"];
        DataRow Warehouse = LockRow(Transaction, "Warehouse", WarehouseId)
            ?? throw new InvalidOperationException("The selected warehouse does not exist.");
        DataRow Balance = LockStockBalance(Transaction, ProductId, WarehouseId);

        decimal PrimaryQuantity = Line.Field<decimal>("PrimaryUnitQuantity");
        if (PrimaryQuantity <= 0 || Line.IsNull("UnitOfMeasureId"))
        {
            throw new InvalidOperationException("A valid unit and positive quantity are required for stock movement.");
        }
        decimal UnitCost = Balance == null ? 0 : Convert.ToDecimal(Balance["AverageUnitCost"]);
        decimal Cost = RoundAmount(PrimaryQuantity * UnitCost);
        if (TradeType == (int)MiniErp.Common.TradeType.Purchases && Direction > 0)
        {
            Cost = RoundAmount(Line.Field<decimal>("NetAmount") - Line.Field<decimal>("DocumentDiscountAmount"));
            if (Cost < 0)
            {
                throw new InvalidOperationException("Net stock cost cannot be negative.");
            }
            UnitCost = RoundAmount(Cost / PrimaryQuantity);
        }
        ApplyStockMovement(Transaction, Code, Line, Warehouse, Balance, Direction, PrimaryQuantity, UnitCost, Cost,
            CurrentRow.Field<DateTime>("TradeDate"));
    }
}
