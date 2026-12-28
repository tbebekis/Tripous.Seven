namespace MiniErp.Lib;

/// <summary>
/// Records a physical stock count against the warehouse quantities captured in the draft.
/// </summary>
[TypeStore]
public sealed class StockCountDataModule : DocumentDataModule
{
    /// <summary>
    /// Recalculates stock count differences using the draft's snapshots.
    /// </summary>
    protected override void RecalculateDraft(DataRow ChangedRow, string FieldName)
    {
        foreach (DataRow Line in ActiveLines())
        {
            EnsureStockSnapshot(Line);
            CalculateDifference(Line);
        }
    }

    /// <summary>
    /// Requires the warehouse whose inventory is being counted.
    /// </summary>
    public override bool CanAddDetailLine(MemTable Detail)
    {
        return base.CanAddDetailLine(Detail) && (Detail.TableName != "StockCountLine" ||
            !Detail.Master.CurrentRow.IsNull("WarehouseId"));
    }

    /// <summary>
    /// Defaults the count date and the company's primary warehouse.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["TradeTypeId"] = (int)TradeType.Warehouse;
        CurrentRow["CountDate"] = DateTime.Today;
        CurrentRow["WarehouseId"] = Store.SelectResult(@"
select Id from Warehouse where CompanyId = :CompanyId and WarehouseTypeId = :Kind and (IsActive is not null and IsActive <> 0) order by Code",
            DBNull.Value, new SqlParams().Add("CompanyId", SystemSchema.DefaultCompanyId).Add("Kind", (int)WarehouseType.Main));
    }

    /// <summary>
    /// Captures the stock snapshot for rows added with an already selected product.
    /// </summary>
    public override void Initialize(ModuleDef Definition)
    {
        base.Initialize(Definition);
        GetTable("StockCountLine").RowChanged += (_, Args) =>
        {
            if (Args.Action == DataRowAction.Add && Status == TradeStatus.Draft)
            {
                LoadStockSnapshot(Args.Row);
            }
        };
    }

    /// <summary>
    /// Refreshes the snapshot only when the warehouse or product changes and recalculates edited quantities.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (Status != TradeStatus.Draft || State is not (DataMode.Insert or DataMode.Edit) ||
            Args.Row.RowState is DataRowState.Detached or DataRowState.Deleted)
        {
            return;
        }

        string Field = Args.Column.ColumnName;
        if (Table == ItemTable && Field == "WarehouseId")
        {
            foreach (DataRow Line in ActiveLines())
            {
                LoadStockSnapshot(Line);
            }
        }
        else if (Table.TableName == "StockCountLine")
        {
            if (Field == "ProductId")
            {
                LoadStockSnapshot(Args.Row);
            }
            else if (Field is "CountedQuantity" or "UnitCost")
            {
                CalculateDifference(Args.Row);
            }
        }
    }

    /// <summary>
    /// Loads the primary unit, current quantity and average cost for a stock count line.
    /// </summary>
    void LoadStockSnapshot(DataRow Line)
    {
        if (Line.IsNull("ProductId"))
        {
            return;
        }
        DataRow Stock = Store.SelectResults(@"
select P.Code, P.Name, P.PrimaryUnitOfMeasureId,
       coalesce(B.PrimaryQuantity, 0) as PrimaryQuantity, coalesce(B.AverageUnitCost, 0) as AverageUnitCost
from Product P
left join StockBalance B on B.ProductId = P.Id and B.WarehouseId = :WarehouseId
where P.Id = :ProductId", new SqlParams().Add("WarehouseId", CurrentRow["WarehouseId"]).Add("ProductId", Line["ProductId"]));
        if (Stock == null)
        {
            throw new InvalidOperationException("The selected product does not exist.");
        }

        Line["ProductCode"] = Stock["Code"];
        Line["ProductName"] = Stock["Name"];
        Line["UnitOfMeasureId"] = Stock["PrimaryUnitOfMeasureId"];
        Line["SystemQuantity"] = Convert.ToDecimal(Stock["PrimaryQuantity"]);
        Line["UnitCost"] = Convert.ToDecimal(Stock["AverageUnitCost"]);
        CalculateDifference(Line);
    }

    /// <summary>
    /// Initializes a missing snapshot for a count line entered through a remote client.
    /// </summary>
    void EnsureStockSnapshot(DataRow Line)
    {
        if (Line.IsNull("UnitOfMeasureId") && !CurrentRow.IsNull("WarehouseId"))
        {
            LoadStockSnapshot(Line);
        }
    }

    /// <summary>
    /// Returns the unit name only if the count uses the product's current primary unit.
    /// </summary>
    object RequirePrimaryUnitName(DataRow Line, DbTransaction Transaction = null)
    {
        const string SqlText = @"
select U.Name
from Product P
join UnitOfMeasure U on U.Id = P.PrimaryUnitOfMeasureId
where P.Id = :ProductId and U.Id = :UnitId";
        SqlParams Params = new SqlParams().Add("ProductId", Line["ProductId"]).Add("UnitId", Line["UnitOfMeasureId"]);
        object UnitName = Transaction == null
            ? Store.SelectResult(SqlText, null, Params)
            : Store.SelectResult(Transaction, SqlText, null, Params);
        if (UnitName == null)
        {
            throw new InvalidOperationException($"Line {Line.Table.Rows.IndexOf(Line) + 1}: Enter the count in the product's primary unit.");
        }
        return UnitName;
    }

    /// <summary>
    /// Calculates the signed draft quantity and cost differences.
    /// </summary>
    static void CalculateDifference(DataRow Line)
    {
        decimal Difference = RoundStockAmount(Line.Field<decimal>("CountedQuantity") - Line.Field<decimal>("SystemQuantity"));
        Line["DifferenceQuantity"] = Difference;
        Line["DifferenceCostAmount"] = RoundStockAmount(Difference * Line.Field<decimal>("UnitCost"));
    }

    /// <summary>
    /// Returns active count lines in the document.
    /// </summary>
    IEnumerable<DataRow> ActiveLines()
    {
        return GetTable("StockCountLine").Rows.Cast<DataRow>().Where(Line => Line.RowState != DataRowState.Deleted);
    }

    /// <summary>
    /// Validates count lines and preserves the captured stock quantity on save.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        base.Committing(Reselect);
        DataRow[] Lines = ActiveLines().ToArray();
        if (Lines.Length == 0 || CurrentRow.IsNull("WarehouseId"))
        {
            throw new InvalidOperationException("Select a warehouse and enter at least one counted product.");
        }

        HashSet<string> Products = new(StringComparer.OrdinalIgnoreCase);
        int DisplayOrder = 0;
        foreach (DataRow Line in Lines)
        {
            EnsureStockSnapshot(Line);
            string Product = Line.Field<string>("ProductId");
            if (string.IsNullOrEmpty(Product) || !Products.Add(Product) || Line.IsNull("UnitOfMeasureId") ||
                Line.Field<decimal>("CountedQuantity") < 0m || Line.Field<decimal>("UnitCost") < 0m)
            {
                throw new InvalidOperationException("A count requires unique products in their primary unit and nonnegative quantities and costs.");
            }
            RequirePrimaryUnitName(Line);
            CalculateDifference(Line);
            Line["DisplayOrder"] = ++DisplayOrder;
        }
    }

    /// <summary>
    /// Posts the count using its status and modification audit columns.
    /// </summary>
    protected override void MarkPosted(DbTransaction Transaction, object DocumentId, string Code)
    {
        Store.ExecSql(Transaction, @"
update StockCount set Code = :Code, StatusId = :Status, ModifiedAt = :Now, ModifiedBy = :User
where Id = :Id", new SqlParams().Add("Id", DocumentId).Add("Code", Code).Add("Status", (int)TradeStatus.Posted)
            .Add("Now", DateTime.UtcNow).Add("User", CurrentUserId));
    }

    /// <summary>
    /// Checks the locked stock quantities and applies the count adjustments.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        object WarehouseId = CurrentRow["WarehouseId"];
        DataRow Warehouse = LockRow(Transaction, "Warehouse", WarehouseId)
            ?? throw new InvalidOperationException("The stock count warehouse does not exist.");
        DateTime Date = CurrentRow.Field<DateTime>("CountDate");
        foreach (DataRow Line in ActiveLines().OrderBy(Line => Line.Field<string>("ProductId"), StringComparer.OrdinalIgnoreCase))
        {
            object UnitName = RequirePrimaryUnitName(Line, Transaction);
            DataRow Balance = LockStockBalance(Transaction, Line["ProductId"], WarehouseId);
            decimal Quantity = Balance == null ? 0m : Convert.ToDecimal(Balance["PrimaryQuantity"]);
            decimal SystemQuantity = Line.Field<decimal>("SystemQuantity");
            if (Quantity != SystemQuantity)
            {
                throw new InvalidOperationException($"{Line["ProductName"]}: Stock changed after the count was entered. Expected {SystemQuantity}, current {Quantity}.");
            }

            decimal Difference = RoundStockAmount(Line.Field<decimal>("CountedQuantity") - Quantity);
            if (Difference == 0m)
            {
                continue;
            }

            int Direction = Math.Sign(Difference);
            decimal UnitCost = Direction > 0 ? Line.Field<decimal>("UnitCost") : Convert.ToDecimal(Balance["AverageUnitCost"]);
            decimal Cost = RoundStockAmount(Math.Abs(Difference) * UnitCost);
            ApplyStockCountMovement(Transaction, Code, Line, Warehouse, Balance, Direction, Math.Abs(Difference), UnitName, UnitCost, Cost, Date);
            Store.ExecSql(Transaction, @"
update StockCountLine set DifferenceQuantity = :Difference, UnitCost = :UnitCost, DifferenceCostAmount = :Cost
where Id = :Id", new SqlParams().Add("Id", Line["Id"]).Add("Difference", Difference).Add("UnitCost", UnitCost).Add("Cost", Direction * Cost));
        }
    }

    /// <summary>
    /// Resolves the installed inventory count document type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("STK-CNT");

    /// <summary>
    /// Gets the stock count status column.
    /// </summary>
    protected override string StatusFieldName => "StatusId";
}
