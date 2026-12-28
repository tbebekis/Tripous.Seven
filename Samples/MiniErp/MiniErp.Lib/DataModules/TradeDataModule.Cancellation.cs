namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    /// <summary>
    /// Indicates whether the loaded invoice can be reversed in full.
    /// </summary>
    protected bool CanCancelInvoice => Status == TradeStatus.Posted && !HasChanges() &&
        !Sys.ToBoolean(CurrentRow["IsCancelled"]) && !GetTable("TradeLine").Rows.Cast<DataRow>()
            .Any(Line => Line.RowState != DataRowState.Deleted && Line.Field<decimal>("CreditedQuantity") > 0)
        && !HasActiveSettlement(GetFinanceMovement());

    /// <summary>
    /// Uses the same posted, uncancelled payments as the invoice open amount.
    /// </summary>
    bool HasActiveSettlement(DataRow Movement, DbTransaction Transaction = null)
    {
        return Movement != null && PaymentDataModule.GetOpenAmount(Store, Movement, Transaction)
            < Convert.ToDecimal(Movement["Amount"]);
    }

    /// <summary>
    /// Creates a cancellation draft linked to the posted invoice.
    /// </summary>
    protected TradeDataModule CreateInvoiceCancellation(string TargetModule)
    {
        if (!CanCancelInvoice)
        {
            throw new InvalidOperationException("Only a posted invoice without credits or active settlements can be cancelled.");
        }
        TradeDataModule Cancellation = CreateTransformedDocument(TargetModule, "CreditedQuantity");
        Cancellation.CurrentRow["CancelsTradeId"] = Id;
        Cancellation.CurrentRow["CancelsTrade__Code"] = CurrentRow["Code"];
        Cancellation.CurrentRow["ChargesAmount"] = CurrentRow["ChargesAmount"];
        return Cancellation;
    }

    /// <summary>
    /// Validates and reverses the source invoice in the posting transaction.
    /// </summary>
    protected void CancelSourceInvoice(DbTransaction Transaction, DataRow DocumentType)
    {
        if (CurrentRow.IsNull("CancelsTradeId") || !Equals(CurrentRow["SourceId"], CurrentRow["CancelsTradeId"]))
        {
            throw new InvalidOperationException("The invoice to cancel is required.");
        }

        object SourceId = CurrentRow["CancelsTradeId"];
        DataRow Invoice = LockRow(Transaction, "Trade", SourceId);
        if (Invoice == null || !Equals(Invoice["DocumentTypeId"], DocumentType["CancellationTargetId"])
            || Convert.ToInt32(Invoice["TradeStatusId"]) != (int)TradeStatus.Posted
            || Sys.ToBoolean(Invoice["IsCancelled"]) || !Invoice.IsNull("CancelledByTradeId"))
        {
            throw new InvalidOperationException("Only a posted, uncancelled invoice can be cancelled.");
        }

        CheckValues(Invoice, CurrentRow,
            ["PersonId", "CurrencyId", "TaxBusinessGroupId", "OriginTaxJurisdictionId", "DestinationTaxJurisdictionId",
                "BillingName", "BillingAddressLine1", "BillingAddressLine2", "BillingCity", "BillingRegion", "BillingPostalCode", "BillingCountryId",
                "ShippingName", "ShippingAddressLine1", "ShippingAddressLine2", "ShippingCity", "ShippingRegion", "ShippingPostalCode", "ShippingCountryId"],
            ["ExchangeRate", "LinesAmount", "DiscountPercent", "DiscountAmount", "ChargesAmount", "NetAmount", "TaxAmount", "TotalAmount"]);

        // Take the same locks in the same order as payment posting.
        if (LockRow(Transaction, "Person", Invoice["PersonId"]) == null)
        {
            throw new InvalidOperationException("The invoice partner does not exist.");
        }
        object MovementId = Store.SelectResult(Transaction,
            "select Id from FinanceMovement where SourceTable = 'Trade' and SourceId = :Id", null,
            new SqlParams().Add("Id", SourceId));
        if (!Sys.IsNull(MovementId) && HasActiveSettlement(LockRow(Transaction, "FinanceMovement", MovementId), Transaction))
        {
            throw new InvalidOperationException("Reverse the active payments against this invoice before cancelling it.");
        }

        ReleaseInvoicedQuantities(Transaction, Invoice);
        Store.ExecSql(Transaction, @"
update Trade
set TradeStatusId = :Status, IsCancelled = 1, CancelledByTradeId = :CancellationId,
    CancelledAt = :Now, CancelledBy = :User, ModifiedAt = :Now, ModifiedBy = :User
where Id = :Id", new SqlParams().Add("Id", SourceId).Add("Status", (int)TradeStatus.Cancelled)
            .Add("CancellationId", Id).Add("Now", DateTime.UtcNow).Add("User", CurrentUserId));
    }

    /// <summary>
    /// Checks that every source line is reversed in full and releases its delivery quantity.
    /// </summary>
    void ReleaseInvoicedQuantities(DbTransaction Transaction, DataRow Invoice)
    {
        object InvoiceId = Invoice["Id"];
        int Count = Convert.ToInt32(Store.SelectResult(Transaction, "select count(*) from TradeLine where TradeId = :Id", 0,
            new SqlParams().Add("Id", InvoiceId)));
        DataRow[] Lines = GetTable("TradeLine").Rows.Cast<DataRow>().ToArray();
        if (Lines.Length != Count || Lines.Select(Line => Line.Field<string>("SourceTradeLineId")).Distinct(StringComparer.OrdinalIgnoreCase).Count() != Count)
        {
            throw new InvalidOperationException("The cancellation must contain all invoice lines.");
        }

        Dictionary<string, decimal> Quantities = new(StringComparer.OrdinalIgnoreCase);
        foreach (DataRow Line in Lines.OrderBy(Row => Row.Field<string>("SourceTradeLineId"), StringComparer.Ordinal))
        {
            DataRow Source = Line.IsNull("SourceTradeLineId") ? null : LockRow(Transaction, "TradeLine", Line["SourceTradeLineId"]);
            if (Source == null || !Equals(Source["TradeId"], InvoiceId) || Convert.ToDecimal(Source["CreditedQuantity"]) > 0)
            {
                throw new InvalidOperationException("The cancellation requires matching invoice lines without posted credits.");
            }
            // A blank line warehouse inherits the warehouse of its document.
            string SourceWarehouse = Source.Field<string>("WarehouseId") ?? Invoice.Field<string>("WarehouseId");
            string TargetWarehouse = Line.Field<string>("WarehouseId") ?? CurrentRow.Field<string>("WarehouseId");
            if (!string.Equals(SourceWarehouse, TargetWarehouse, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("The cancellation must preserve the invoice value for WarehouseId.");
            }
            CheckValues(Source, Line, ["ProductId", "TaxProductGroupId", "UnitOfMeasureId"],
                ["Quantity", "UnitRatio", "UnitPrice", "DiscountPercent", "DiscountAmount", "NetAmount",
                    "DocumentDiscountAmount", "TaxAmount", "TotalAmount"]);
            if (Source.Field<string>("SourceTradeLineId") is string DeliveryLineId)
            {
                Quantities[DeliveryLineId] = Quantities.GetValueOrDefault(DeliveryLineId) + Convert.ToDecimal(Source["Quantity"]);
            }
        }

        foreach (var (LineId, Quantity) in Quantities.OrderBy(Item => Item.Key, StringComparer.Ordinal))
        {
            DataRow DeliveryLine = LockRow(Transaction, "TradeLine", LineId);
            if (DeliveryLine == null || Convert.ToDecimal(DeliveryLine["InvoicedQuantity"]) < Quantity)
            {
                throw new InvalidOperationException("The source delivery note invoiced quantity is inconsistent.");
            }
            Store.ExecSql(Transaction, "update TradeLine set InvoicedQuantity = :Quantity where Id = :Id",
                new SqlParams().Add("Quantity", Convert.ToDecimal(DeliveryLine["InvoicedQuantity"]) - Quantity).Add("Id", LineId));
        }
    }

    /// <summary>
    /// Verifies that the cancellation preserves the invoice values it reverses.
    /// </summary>
    static void CheckValues(DataRow Source, DataRow Target, string[] TextFields, string[] AmountFields)
    {
        foreach (string Field in TextFields)
        {
            if (!string.Equals(Convert.ToString(Source[Field]), Convert.ToString(Target[Field]), StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"The cancellation must preserve the invoice value for {Field}.");
            }
        }
        foreach (string Field in AmountFields)
        {
            if (Convert.ToDecimal(Source[Field]) != Convert.ToDecimal(Target[Field]))
            {
                throw new InvalidOperationException($"The cancellation must preserve the invoice value for {Field}.");
            }
        }
    }
}
