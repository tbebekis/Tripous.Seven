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
        Request.Context.Params.TryGetValue("Row", out object ContextRow);
        DataRow Header = ((ContextRow as DataRow)?.Table as MemTable)?.Master?.CurrentRow;
        bool ByKey = !Sys.IsNull(Request.KeyValue);
        if (!ByKey && (Header == null || Header.IsNull("PersonId") || Header.IsNull("CurrencyId")))
        {
            return new LocatorResult { Status = LocatorResultStatus.InvalidRequest, Message = "Select the payment partner and currency first." };
        }
        LocatorContext Context = new(Definition.Name);
        if (Request.Context.Params.TryGetValue("ConnectionName", out object Connection))
        {
            Context.Params["ConnectionName"] = Connection;
        }
        Context.Params["ByKey"] = ByKey ? 1 : 0;
        int Kind = Convert.ToInt32(Header?["PartnerTradeTypeId"]);
        Context.Params["PartnerId"] = Header?["PersonId"] ?? DBNull.Value;
        Context.Params["CurrencyId"] = Header?["CurrencyId"] ?? DBNull.Value;
        Context.Params["PartnerTradeType"] = Kind;
        Context.Params["Direction"] = Kind == (int)TradeType.Purchases ? -1 : 1;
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
