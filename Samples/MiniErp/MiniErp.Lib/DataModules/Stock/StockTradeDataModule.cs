namespace MiniErp.Lib;

/// <summary>
/// Posts warehouse receipts, issues and internal transfers.
/// </summary>
[TypeStore]
public sealed partial class StockTradeDataModule : DocumentDataModule
{
    bool fUpdatingLine;

    /// <summary>
    /// Recalculates quantities and costs for the restored stock transaction.
    /// </summary>
    protected override void RecalculateDraft(DataRow ChangedRow, string FieldName)
    {
        foreach (DataRow Line in ActiveLines())
        {
            CalculateLine(Line);
        }
        CalculateTotal();
    }

    /// <summary>
    /// Requires the stock operation and its warehouses before entering transaction lines.
    /// </summary>
    public override bool CanAddDetailLine(MemTable Detail)
    {
        if (!base.CanAddDetailLine(Detail))
        {
            return false;
        }
        if (Detail.TableName != "StockTradeLine")
        {
            return true;
        }

        string Warehouse = CurrentRow.Field<string>("WarehouseId");
        string Destination = CurrentRow.Field<string>("ToWarehouseId");
        return !string.IsNullOrEmpty(Warehouse) && Operation switch
        {
            StockTradeOperation.Transfer => !string.IsNullOrEmpty(Destination) &&
                !string.Equals(Warehouse, Destination, StringComparison.OrdinalIgnoreCase),
            StockTradeOperation.Receipt or StockTradeOperation.Issue => string.IsNullOrEmpty(Destination),
            _ => false
        };
    }

    /// <summary>
    /// Defaults a draft to a transfer from an active warehouse of the selected company.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["TradeTypeId"] = (int)TradeType.Warehouse;
        CurrentRow["OperationTypeId"] = (int)StockTradeOperation.Transfer;
        CurrentRow["DocumentDate"] = DateTime.Today;
        string CompanyId = UserContext?.CompanyId;
        if (string.IsNullOrWhiteSpace(CompanyId))
        {
            CompanyId = SystemSchema.DefaultCompanyId;
        }

        CurrentRow["WarehouseId"] = Store.SelectResult(@"
select Id
from Warehouse
where CompanyId = :CompanyId and (IsActive is not null and IsActive <> 0)
order by case when WarehouseTypeId = :MainType then 0 else 1 end, Code, Id",
            DBNull.Value, new SqlParams().Add("CompanyId", CompanyId).Add("MainType", (int)WarehouseType.Main));
    }

    /// <summary>
    /// Loads the selected unit and updates amounts while editing an attached line.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (fUpdatingLine || Table.TableName != "StockTradeLine" || Status != TradeStatus.Draft ||
            Args.Row.RowState is DataRowState.Detached or DataRowState.Deleted ||
            Args.Column.ColumnName is not ("ProductId" or "UnitOfMeasureId" or "Quantity" or "UnitCost"))
        {
            return;
        }
        fUpdatingLine = true;
        try
        {
            if (!IsCancellation && Args.Column.ColumnName is "ProductId" or "UnitOfMeasureId")
            {
                LoadProductUnit(Args.Row, ResetUnit: Args.Column.ColumnName == "ProductId");
            }
            CalculateLine(Args.Row);
            CalculateTotal();
        }
        finally
        {
            fUpdatingLine = false;
        }
    }

    /// <summary>
    /// Updates the displayed cost when lines are added or removed.
    /// </summary>
    public override void Initialize(ModuleDef Definition)
    {
        base.Initialize(Definition);
        MemTable tblLines = GetTable("StockTradeLine");
        tblLines.RowChanged += (_, Args) =>
        {
            if (Args.Action != DataRowAction.Add || Status != TradeStatus.Draft)
            {
                return;
            }
            fUpdatingLine = true;
            try
            {
                if (!IsCancellation)
                {
                    LoadProductUnit(Args.Row);
                }
                CalculateLine(Args.Row);
                CalculateTotal();
            }
            finally
            {
                fUpdatingLine = false;
            }
        };
        tblLines.RowDeleted += (_, _) => CalculateTotal();
    }

    /// <summary>
    /// Resolves the product snapshot and its active unit conversion.
    /// </summary>
    void LoadProductUnit(DataRow Line, bool ResetUnit = false)
    {
        if (Line.IsNull("ProductId"))
        {
            return;
        }
        object UnitId = ResetUnit ? DBNull.Value : Line["UnitOfMeasureId"];
        DataRow Unit = Store.SelectResults(@"
select P.Code, P.Name, P.PrimaryUnitOfMeasureId, U.Id as UnitId, U.Name as UnitName, PU.Ratio
from Product P
join UnitOfMeasure U on U.Id = coalesce(:Unit, P.PrimaryUnitOfMeasureId)
left join ProductUnitOfMeasure PU on PU.ProductId = P.Id and PU.UnitId = U.Id and (PU.IsActive is not null and PU.IsActive <> 0)
where P.Id = :Product",
            new SqlParams().Add("Product", Line["ProductId"]).Add("Unit", UnitId));
        if (Unit == null || (!Equals(Unit["UnitId"], Unit["PrimaryUnitOfMeasureId"]) && Unit.IsNull("Ratio")))
        {
            throw new InvalidOperationException("Select a valid unit of measure for the product.");
        }

        Line["ProductCode"] = Unit["Code"];
        Line["ProductName"] = Unit["Name"];
        Line["UnitOfMeasureId"] = Unit["UnitId"];
        Line["UnitOfMeasureName"] = Unit["UnitName"];
        Line["UnitRatio"] = Equals(Unit["UnitId"], Unit["PrimaryUnitOfMeasureId"]) ? 1m : Convert.ToDecimal(Unit["Ratio"]);
    }

    /// <summary>
    /// Calculates the primary quantity and draft cost for a line.
    /// </summary>
    static void CalculateLine(DataRow Line)
    {
        decimal Quantity = RoundStockAmount((Line.Field<decimal?>("Quantity") ?? 0m) * (Line.Field<decimal?>("UnitRatio") ?? 1m));
        Line["PrimaryQuantity"] = Quantity;
        Line["CostAmount"] = RoundStockAmount(Quantity * (Line.Field<decimal?>("UnitCost") ?? 0m));
    }

    /// <summary>
    /// Updates the draft cost total from its active lines.
    /// </summary>
    void CalculateTotal()
    {
        if (Status == TradeStatus.Draft)
        {
            CurrentRow["TotalCostAmount"] = RoundStockAmount(ActiveLines().Sum(Line => Line.Field<decimal?>("CostAmount") ?? 0m));
        }
    }

    /// <summary>
    /// Returns active transaction lines.
    /// </summary>
    IEnumerable<DataRow> ActiveLines()
    {
        return GetTable("StockTradeLine").Rows.Cast<DataRow>().Where(Line => Line.RowState != DataRowState.Deleted);
    }

    /// <summary>
    /// Gets the effective source warehouse, with a header fallback.
    /// </summary>
    string SourceWarehouse(DataRow Line)
    {
        return Line.Field<string>("WarehouseId") ?? CurrentRow.Field<string>("WarehouseId");
    }

    /// <summary>
    /// Validates warehouses and quantities and stores the unit and product snapshots.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        base.Committing(Reselect);
        string Warehouse = CurrentRow.Field<string>("WarehouseId");
        string Destination = CurrentRow.Field<string>("ToWarehouseId");
        if (string.IsNullOrEmpty(Warehouse) || Operation is not (StockTradeOperation.Transfer or StockTradeOperation.Receipt or StockTradeOperation.Issue))
        {
            throw new InvalidOperationException("Select a stock operation and warehouse.");
        }
        if (Operation == StockTradeOperation.Transfer
            ? string.IsNullOrEmpty(Destination) || string.Equals(Warehouse, Destination, StringComparison.OrdinalIgnoreCase)
            : !string.IsNullOrEmpty(Destination))
        {
            throw new InvalidOperationException("A transfer requires a distinct destination warehouse, which is only used for transfers.");
        }

        DataRow[] Lines = ActiveLines().ToArray();
        if (Lines.Length == 0)
        {
            throw new InvalidOperationException("Add at least one stock transaction line.");
        }
        fUpdatingLine = true;
        try
        {
            int Position = 0;
            foreach (DataRow Line in Lines)
            {
                if (!IsCancellation)
                {
                    LoadProductUnit(Line);
                }
                CalculateLine(Line);
                if (Line.IsNull("ProductId") || Line.IsNull("UnitOfMeasureId") || Line.Field<decimal>("PrimaryQuantity") <= 0m ||
                    Line.Field<decimal>("UnitRatio") <= 0m || Line.Field<decimal>("UnitCost") < 0m ||
                    (Operation == StockTradeOperation.Transfer && SourceWarehouse(Line) != Warehouse))
                {
                    throw new InvalidOperationException("Each line requires a product, unit, positive quantity and a valid warehouse and cost.");
                }
                Line["WarehouseId"] = SourceWarehouse(Line);
                Line["DisplayOrder"] = ++Position;
            }
            CalculateTotal();
        }
        finally
        {
            fUpdatingLine = false;
        }
    }

    /// <summary>
    /// Requires a line before creating stock movements.
    /// </summary>
    protected override void CheckCanPost()
    {
        base.CheckCanPost();
        if (!ActiveLines().Any())
        {
            throw new InvalidOperationException("Add at least one stock transaction line.");
        }
    }

    /// <summary>
    /// Writes and values the incoming, outgoing or paired movements.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        DataRow Source = IsCancellation ? ValidateCancellation(Transaction) : null;
        DataRow[] Lines = ActiveLines().OrderBy(Line => Line.Field<string>("ProductId"), StringComparer.Ordinal)
            .ThenBy(SourceWarehouse, StringComparer.Ordinal).ToArray();
        string DestinationId = CurrentRow.Field<string>("ToWarehouseId");
        Dictionary<string, DataRow> Warehouses = new(StringComparer.OrdinalIgnoreCase);
        foreach (string WarehouseId in Lines.Select(SourceWarehouse).Append(DestinationId)
            .Where(Id => Id != null).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Id => Id, StringComparer.OrdinalIgnoreCase))
        {
            Warehouses[WarehouseId] = LockRow(Transaction, "Warehouse", WarehouseId)
                ?? throw new InvalidOperationException("A stock transaction warehouse does not exist.");
        }

        decimal Total = 0m;
        DateTime Date = CurrentRow.Field<DateTime>("DocumentDate");
        foreach (DataRow Line in Lines)
        {
            string WarehouseId = SourceWarehouse(Line);
            DataRow Balance = LockStockBalance(Transaction, Line["ProductId"], WarehouseId);
            decimal Quantity = Line.Field<decimal>("PrimaryQuantity");
            decimal UnitCost = IsCancellation || Operation == StockTradeOperation.Receipt
                ? Line.Field<decimal>("UnitCost")
                : Balance == null ? 0m : Convert.ToDecimal(Balance["AverageUnitCost"]);
            decimal Cost = RoundStockAmount(Quantity * UnitCost);
            int Direction = Operation == StockTradeOperation.Receipt ? 1 : -1;
            ApplyStockMovement(Transaction, Code, Line, Warehouses[WarehouseId], Balance, Direction, Quantity, UnitCost, Cost, Date,
                RejectNegativeValue: true);
            if (Operation == StockTradeOperation.Transfer)
            {
                DataRow DestinationBalance = LockStockBalance(Transaction, Line["ProductId"], DestinationId);
                ApplyStockMovement(Transaction, Code, Line, Warehouses[DestinationId], DestinationBalance, 1, Quantity, UnitCost, Cost, Date,
                    RejectNegativeValue: true);
            }
            Store.ExecSql(Transaction, "update StockTradeLine set UnitCost = :UnitCost, CostAmount = :Cost where Id = :Id",
                new SqlParams().Add("UnitCost", UnitCost).Add("Cost", Cost).Add("Id", Line["Id"]));
            Total += Cost;
        }
        Store.ExecSql(Transaction, "update StockTrade set TotalCostAmount = :Total where Id = :Id",
            new SqlParams().Add("Total", RoundStockAmount(Total)).Add("Id", Id));
        if (Source != null)
        {
            MarkCancelled(Transaction, Source["Id"]);
        }
    }

    /// <summary>
    /// Gets the operation selected on the current document.
    /// </summary>
    StockTradeOperation Operation => (StockTradeOperation)Convert.ToInt32(CurrentRow["OperationTypeId"]);

    /// <summary>
    /// Resolves the installed warehouse transaction type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("STK-TRD");

    /// <summary>
    /// Gets the stock transaction status column.
    /// </summary>
    protected override string StatusFieldName => "StatusId";
}
