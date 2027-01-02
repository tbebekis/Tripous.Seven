namespace MiniErp.Lib;

/// <summary>
/// Narrows settlement searches to open invoice movements for the payment partner and currency.
/// </summary>
[TypeStore]
public sealed class PaymentSettlementFinanceMovementLocator : Locator
{
    /// <summary>
    /// Supplies payment context for browsing and resolves an existing reference by its key.
    /// </summary>
    public override LocatorResult Execute(LocatorDef Definition, LocatorRequest Request)
    {
        LocatorContext Input = Request.Context;
        if (Input.Parameters.Count == 0 && Input.Params.TryGetValue("Row", out object LocalRow) && LocalRow is DataRow Row)
        {
            Input = LocatorContext.FromRow(Definition, Row);
        }
        bool ByKey = !Sys.IsNull(Request.KeyValue);
        object Partner = Input.Parameters.GetValueOrDefault("PartnerId");
        object Currency = Input.Parameters.GetValueOrDefault("CurrencyId");
        TradeType Kind = Input.SourceModule switch
        {
            "CustomerReceipt" or "CustomerReceiptCancellation" => TradeType.Sales,
            "SupplierPayment" or "SupplierPaymentCancellation" => TradeType.Purchases,
            null when Input.MasterRow != null && !Input.MasterRow.IsNull("PartnerTradeTypeId")
                => (TradeType)Convert.ToInt32(Input.MasterRow["PartnerTradeTypeId"]),
            _ => TradeType.None
        };
        if (Input.SourceModule != null && Kind == TradeType.None)
        {
            return new LocatorResult { Status = LocatorResultStatus.InvalidRequest, Message = "Invalid payment module." };
        }
        if (!ByKey && (Partner == null || Currency == null || Kind is not (TradeType.Sales or TradeType.Purchases)))
        {
            return new LocatorResult { Status = LocatorResultStatus.InvalidRequest, Message = "Select the payment partner and currency first." };
        }
        LocatorContext Context = new(Definition.Name);
        if (Request.Context.Params.TryGetValue("ConnectionName", out object Connection))
        {
            Context.Params["ConnectionName"] = Connection;
        }
        Context.Params["ByKey"] = ByKey ? 1 : 0;
        Context.Params["PartnerId"] = Partner ?? DBNull.Value;
        Context.Params["CurrencyId"] = Currency ?? DBNull.Value;
        Context.Params["PartnerTradeType"] = (int)Kind;
        Context.Params["Direction"] = Kind == TradeType.Purchases ? -1 : 1;
        return base.Execute(Definition, new LocatorRequest
        {
            Context = Context,
            KeyValue = Request.KeyValue,
            SearchTerm = Request.SearchTerm,
            SearchField = Request.SearchField,
            IsMultiRow = Request.IsMultiRow,
        });
    }
}
