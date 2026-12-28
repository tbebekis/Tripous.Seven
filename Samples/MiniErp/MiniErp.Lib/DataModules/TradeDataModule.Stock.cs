namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    /// <summary>
    /// Creates movements and adjusts stock balances before committing the document post.
    /// </summary>
    protected void PostStockMovements(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        int Direction = Convert.ToInt32(DocumentType["StockDirection"]);
        if (!Sys.ToBoolean(DocumentType["AffectsStock"]) || Direction == 0)
        {
            return;
        }

        foreach (DataRow Line in GetTable("TradeLine").Rows.Cast<DataRow>()
            .OrderBy(Row => Row.Field<string>("WarehouseId") ?? CurrentRow.Field<string>("WarehouseId"), StringComparer.OrdinalIgnoreCase)
            .ThenBy(Row => Row.Field<string>("ProductId"), StringComparer.OrdinalIgnoreCase))
        {
            PostStockMovement(Transaction, Code, Direction, Line);
        }
    }

    /// <summary>
    /// Validates commercial lines and records their resolved unit and stock warehouse when saving.
    /// </summary>
    void PrepareCommercialLines(bool Saving)
    {
        bool StockDocument = this is SalesStockDataModule or PurchaseStockDataModule;
        bool MovesStock = StockDocument && Convert.ToInt32(Store.SelectResult(@"
select count(*) from DocumentType where Id = :Id and (AffectsStock is not null and AffectsStock <> 0) and StockDirection <> 0",
            0, new SqlParams().Add("Id", CurrentRow["DocumentTypeId"]))) > 0;
        int LineNumber = 0;
        foreach (DataRow Line in GetTable("TradeLine").Rows.Cast<DataRow>().Where(Row => Row.RowState != DataRowState.Deleted))
        {
            LineNumber++;
            decimal Quantity = Line.Field<decimal?>("Quantity") ?? 0m;
            if (Quantity <= 0m || Line.Field<decimal?>("UnitPrice") is null or < 0m)
            {
                throw new InvalidOperationException($"Line {LineNumber}: A positive quantity and a nonnegative unit price are required.");
            }
            if (string.IsNullOrWhiteSpace(Line.Field<string>("ProductId")))
            {
                throw new InvalidOperationException($"Line {LineNumber}: Select a product.");
            }

            decimal Ratio = ResolveCommercialUnit(Line, LineNumber, Saving);

            if (MovesStock)
            {
                object WarehouseId = Line.IsNull("WarehouseId") ? CurrentRow["WarehouseId"] : Line["WarehouseId"];
                object Warehouse = Store.SelectResult(@"
select Id
from Warehouse
where Id = :Id
    and (IsActive is not null and IsActive <> 0)",
                    null, new SqlParams().Add("Id", WarehouseId));
                if (Sys.IsNull(Warehouse))
                {
                    throw new InvalidOperationException($"Line {LineNumber}: Select an active warehouse for the stock movement.");
                }
                if (Saving)
                {
                    Line["WarehouseId"] = WarehouseId;
                }
            }

            if (Saving)
            {
                Line["PrimaryUnitQuantity"] = RoundAmount(Quantity * Ratio);
            }
        }
    }

    /// <summary>
    /// Uses the source line's unit snapshot for transformations and resolves the product unit for independent lines.
    /// </summary>
    decimal ResolveCommercialUnit(DataRow Line, int LineNumber, bool Saving)
    {
        if (!Line.IsNull("SourceTradeLineId"))
        {
            if (Saving && Line.IsNull("UnitOfMeasureId"))
            {
                DataRow Source = Store.SelectResults(@"
select UnitOfMeasureId, UnitOfMeasureName, UnitRatio from TradeLine where Id = :Id",
                    new SqlParams().Add("Id", Line["SourceTradeLineId"]));
                if (Source != null)
                {
                    Line["UnitOfMeasureId"] = Source["UnitOfMeasureId"];
                    Line["UnitOfMeasureName"] = Source["UnitOfMeasureName"];
                    Line["UnitRatio"] = Source["UnitRatio"];
                }
            }

            decimal SourceRatio = Line.Field<decimal?>("UnitRatio") ?? 0m;
            if (Line.IsNull("UnitOfMeasureId") || SourceRatio <= 0m)
            {
                throw new InvalidOperationException($"Line {LineNumber}: Select an applicable unit of measure from the source line with a positive conversion ratio.");
            }
            return SourceRatio;
        }

        DataRow Unit = LoadCommercialUnit(Line, Line["UnitOfMeasureId"]);
        if ((!Saving && Line.IsNull("UnitOfMeasureId")) || Unit == null)
        {
            throw new InvalidOperationException($"Line {LineNumber}: Select an applicable unit of measure.");
        }

        decimal Ratio = GetCommercialUnitRatio(Unit);
        if (Ratio <= 0m)
        {
            throw new InvalidOperationException($"Line {LineNumber}: Select an applicable unit of measure.");
        }

        if (Saving)
        {
            Line["UnitOfMeasureId"] = Unit["Id"];
            Line["UnitOfMeasureName"] = Unit["Name"];
            Line["UnitRatio"] = Ratio;
        }
        return Ratio;
    }

    /// <summary>
    /// Resolves an explicit unit or the applicable sales or purchase default for the product.
    /// </summary>
    protected DataRow LoadCommercialUnit(DataRow Line, object UnitId)
    {
        string DefaultField = TradeType == (int)MiniErp.Common.TradeType.Purchases
            ? "PurchaseUnitOfMeasureId"
            : "SalesUnitOfMeasureId";

        return Store.SelectResults($@"
select U.Id, U.Name, P.PrimaryUnitOfMeasureId, PU.Ratio
from Product P
left join ProductUnitOfMeasure D on D.ProductId = P.Id and D.UnitId = P.{DefaultField}
    and (D.IsActive is not null and D.IsActive <> 0) and D.Ratio > 0
join UnitOfMeasure U on U.Id = coalesce(:Unit, D.UnitId, P.PrimaryUnitOfMeasureId)
left join ProductUnitOfMeasure PU on PU.ProductId = P.Id and PU.UnitId = U.Id
where P.Id = :Product",
            new SqlParams().Add("Product", Line["ProductId"]).Add("Unit", UnitId));
    }

    /// <summary>
    /// Returns the number of base units in a resolved commercial unit.
    /// </summary>
    static protected decimal GetCommercialUnitRatio(DataRow Unit)
    {
        if (Unit == null)
        {
            return 0m;
        }

        if (Equals(Unit["Id"], Unit["PrimaryUnitOfMeasureId"]))
        {
            return 1m;
        }

        return Unit.IsNull("Ratio") ? 0m : Convert.ToDecimal(Unit["Ratio"]);
    }

    /// <summary>
    /// Keeps an explicit unit on a new line, but replaces the previous product's unit on a product change.
    /// </summary>
    void RefreshCommercialUnit(DataRow Line, bool ProductChanged = false)
    {
        if (IsCommitting || !Line.IsNull("SourceTradeLineId"))
        {
            return;
        }

        if (ProductChanged && !Line.IsNull("UnitOfMeasureId"))
        {
            // A missing price for the new product must not leave the old price in place.
            Line["UnitPrice"] = 0m;
        }
        object RequestedUnit = ProductChanged ? DBNull.Value : Line["UnitOfMeasureId"];
        DataRow Unit = Line.IsNull("ProductId") ? null : LoadCommercialUnit(Line, RequestedUnit);
        if (RequestedUnit == DBNull.Value && !Equals(Line["UnitOfMeasureId"], Unit?["Id"] ?? DBNull.Value))
        {
            Line["UnitOfMeasureId"] = Unit?["Id"] ?? DBNull.Value;
        }
        Line["UnitOfMeasureName"] = Unit?["Name"] ?? DBNull.Value;
        decimal Ratio = Unit == null ? 1m : GetCommercialUnitRatio(Unit);
        Line["UnitRatio"] = Ratio;
        Line["PrimaryUnitQuantity"] = Unit == null ? 0m : RoundAmount((Line.Field<decimal?>("Quantity") ?? 0m) * Ratio);
    }

    /// <summary>
    /// Records a stock movement at average cost and updates its product and warehouse balance.
    /// </summary>
    void PostStockMovement(DbTransaction Transaction, string Code, int Direction, DataRow Line)
    {
        object ProductId = Line["ProductId"];
        object WarehouseId = Line.IsNull("WarehouseId") ? CurrentRow["WarehouseId"] : Line["WarehouseId"];
        DataRow Warehouse = LockRow(Transaction, "Warehouse", WarehouseId);
        if (Warehouse == null || !Sys.ToBoolean(Warehouse["IsActive"]))
        {
            throw new InvalidOperationException("The selected stock warehouse is unavailable.");
        }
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
