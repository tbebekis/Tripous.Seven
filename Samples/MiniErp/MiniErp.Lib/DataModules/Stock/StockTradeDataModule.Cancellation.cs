namespace MiniErp.Lib;

public sealed partial class StockTradeDataModule
{
    /// <summary>
    /// Indicates whether the loaded stock document is a cancellation.
    /// </summary>
    bool IsCancellation => CurrentRow != null && !CurrentRow.IsNull("CancelsStockTradeId");

    /// <summary>
    /// Indicates whether the posted transaction is available for reversal.
    /// </summary>
    public bool CanCreateCancellation => Status == TradeStatus.Posted && !HasChanges() &&
        !IsCancellation && !Convert.ToBoolean(CurrentRow["IsCancelled"]) && CurrentRow.IsNull("CancelledByStockTradeId");

    /// <summary>
    /// Creates a cancellation draft with the original posted line costs.
    /// </summary>
    public StockTradeDataModule CreateCancellation()
    {
        if (!CanCreateCancellation)
        {
            throw new InvalidOperationException("Only a posted stock transaction can be cancelled.");
        }
        StockTradeDataModule Source = (StockTradeDataModule)ModuleDef.Create(UserContext);
        if (!Source.Edit(Id) || !Source.CanCreateCancellation)
        {
            throw new InvalidOperationException("The selected stock transaction can no longer be cancelled.");
        }

        StockTradeDataModule Draft = (StockTradeDataModule)ModuleDef.Create(UserContext);
        Draft.Insert();
        Draft.CurrentRow["CancelsStockTradeId"] = Source.Id;
        Draft.CurrentRow["CancelsStockTrade__Code"] = Source.CurrentRow["Code"];
        Draft.CurrentRow["OperationTypeId"] = (int)ReverseOperation(Source.Operation);
        bool Transfer = Source.Operation == StockTradeOperation.Transfer;
        Draft.CurrentRow["WarehouseId"] = Source.CurrentRow[Transfer ? "ToWarehouseId" : "WarehouseId"];
        Draft.CurrentRow["ToWarehouseId"] = Transfer ? Source.CurrentRow["WarehouseId"] : DBNull.Value;
        Draft.CurrentRow["Remarks"] = $"Cancellation of {Source.CurrentRow["Code"]}";
        MemTable tblLines = Draft.GetTable("StockTradeLine");
        string[] Fields = ["ProductId", "ProductCode", "ProductName", "Product__Code", "Product__Name",
            "UnitOfMeasureId", "UnitOfMeasureName",
            "UnitRatio", "Quantity", "PrimaryQuantity", "UnitCost", "CostAmount", "Remarks"];
        foreach (DataRow SourceLine in Source.ActiveLines().OrderBy(Line => Line.Field<int>("DisplayOrder")))
        {
            DataRow Line = tblLines.NewRow();
            foreach (string Field in Fields)
            {
                Line[Field] = SourceLine[Field];
            }
            Line["WarehouseId"] = Transfer ? Draft.CurrentRow["WarehouseId"] : SourceLine["WarehouseId"];
            Line["SourceStockTradeLineId"] = SourceLine["Id"];
            tblLines.Rows.Add(Line);
        }
        return Draft;
    }

    /// <summary>
    /// Finds the inverse of the document operation.
    /// </summary>
    static StockTradeOperation ReverseOperation(StockTradeOperation Operation)
    {
        return Operation == StockTradeOperation.Receipt ? StockTradeOperation.Issue
            : Operation == StockTradeOperation.Issue ? StockTradeOperation.Receipt
            : StockTradeOperation.Transfer;
    }

    /// <summary>
    /// Locks the original and verifies the draft reverses every warehouse, quantity and cost.
    /// </summary>
    DataRow ValidateCancellation(DbTransaction Transaction)
    {
        object SourceId = CurrentRow["CancelsStockTradeId"];
        DataRow Source = LockRow(Transaction, "StockTrade", SourceId);
        if (Source == null || Convert.ToInt32(Source["StatusId"]) != (int)TradeStatus.Posted || Convert.ToBoolean(Source["IsCancelled"])
            || !Source.IsNull("CancelsStockTradeId") || !Source.IsNull("CancelledByStockTradeId"))
        {
            throw new InvalidOperationException("The source stock transaction is not available for cancellation.");
        }

        StockTradeOperation SourceOperation = (StockTradeOperation)Convert.ToInt32(Source["OperationTypeId"]);
        bool Transfer = SourceOperation == StockTradeOperation.Transfer;
        if (Operation != ReverseOperation(SourceOperation) ||
            !Equals(CurrentRow["WarehouseId"], Source[Transfer ? "ToWarehouseId" : "WarehouseId"]) ||
            !Equals(CurrentRow["ToWarehouseId"], Transfer ? Source["WarehouseId"] : DBNull.Value))
        {
            throw new InvalidOperationException("The cancellation must reverse the original operation and warehouses.");
        }

        using (DataTable tblSource = Store.Select(Transaction,
            "select * from StockTradeLine where StockTradeId = :Id", new SqlParams().Add("Id", SourceId)))
        {
            Dictionary<string, DataRow> Lines = tblSource.Rows.Cast<DataRow>().ToDictionary(Row => Row.Field<string>("Id"), StringComparer.OrdinalIgnoreCase);
            foreach (DataRow Line in ActiveLines())
            {
                string Id = Line.Field<string>("SourceStockTradeLineId");
                if (Id == null || !Lines.Remove(Id, out DataRow Original) ||
                    !Equals(Line["WarehouseId"], Transfer ? Source["ToWarehouseId"] : Original["WarehouseId"]) ||
                    !Equals(Line["ProductId"], Original["ProductId"]) || !Equals(Line["UnitOfMeasureId"], Original["UnitOfMeasureId"]) ||
                    new[] { "UnitRatio", "Quantity", "PrimaryQuantity", "UnitCost", "CostAmount" }
                        .Any(Field => Line.Field<decimal>(Field) != Convert.ToDecimal(Original[Field])))
                {
                    throw new InvalidOperationException("Cancellation lines must preserve the original products, quantities and costs.");
                }
            }
            if (Lines.Count > 0)
            {
                throw new InvalidOperationException("The cancellation must contain all original stock lines.");
            }
        }
        return Source;
    }

    /// <summary>
    /// Marks the locked original transaction cancelled and links it to the reversal.
    /// </summary>
    void MarkCancelled(DbTransaction Transaction, object SourceId)
    {
        Store.ExecSql(Transaction, @"
update StockTrade set StatusId = :Status, IsCancelled = 1, CancelledByStockTradeId = :CancellationId,
    CancelledAt = :Now, CancelledBy = :User
where Id = :Id", new SqlParams().Add("Status", (int)TradeStatus.Cancelled).Add("CancellationId", Id)
            .Add("Now", DateTime.UtcNow).Add("User", CurrentUserId).Add("Id", SourceId));
    }
}
