namespace MiniErp.Lib;

/// <summary>
/// Selects a sales price by customer, currency, unit, quantity and date.
/// </summary>
public sealed class SalesPriceResolver : IPriceResolver
{
    // ● private fields
    readonly SqlStore fStore;

    // ● constructor
    /// <summary>
    /// Uses the connection of the document being priced.
    /// </summary>
    public SalesPriceResolver(SqlStore Store)
    {
        fStore = Store;
    }

    // ● public
    /// <summary>
    /// Resolves the preferred active sales price and its source.
    /// </summary>
    public PriceResult Resolve(PriceResolveArgs Args)
    {
        ArgumentNullException.ThrowIfNull(Args);
        if (Args.TradeType != TradeType.Sales || string.IsNullOrWhiteSpace(Args.ProductId)
            || string.IsNullOrWhiteSpace(Args.PriceListTypeId) || string.IsNullOrWhiteSpace(Args.CurrencyId))
        {
            return new PriceResult();
        }

        DataRow Price = fStore.SelectResults(@"
select P.Id, P.PriceListTypeId, P.DiscountCategoryId, P.CustomerId,
       P.MinQuantity, P.UnitPrice, T.CurrencyId, T.IsTaxIncluded
from PriceList P
join PriceListType T on T.Id = P.PriceListTypeId
join Product Product on Product.Id = P.ProductId
where (P.IsActive is not null and P.IsActive <> 0) and (T.IsActive is not null and T.IsActive <> 0)
  and P.PriceListTypeId = :TypeId and P.ProductId = :ProductId and T.CurrencyId = :CurrencyId
  and P.UnitOfMeasureId = coalesce(:UnitId, Product.PrimaryUnitOfMeasureId)
  and P.MinQuantity <= :Quantity
  and (P.CustomerId = :CustomerId or P.CustomerId is null)
  and (P.ValidFrom is null or P.ValidFrom <= :Date)
  and (P.ValidTo is null or P.ValidTo >= :Date)
order by case when P.CustomerId = :CustomerId then 0 else 1 end,
         P.MinQuantity desc, case when P.ValidFrom is null then 1 else 0 end, P.ValidFrom desc, P.Id",
            new SqlParams().Add("TypeId", Args.PriceListTypeId).Add("ProductId", Args.ProductId)
                .Add("CurrencyId", Args.CurrencyId)
                .Add("UnitId", string.IsNullOrWhiteSpace(Args.UnitOfMeasureId) ? null : Args.UnitOfMeasureId)
                .Add("Quantity", Math.Abs(Args.Quantity)).Add("CustomerId", Args.PersonId)
                .Add("Date", Args.TradeDate == default ? DateTime.Today : Args.TradeDate.Date));
        if (Price == null)
        {
            return new PriceResult();
        }

        return new PriceResult
        {
            IsFound = true,
            PriceListId = Price.Field<string>("Id"),
            PriceListTypeId = Price.Field<string>("PriceListTypeId"),
            DiscountCategoryId = Price.Field<string>("DiscountCategoryId"),
            CustomerId = Price.Field<string>("CustomerId"),
            CurrencyId = Price.Field<string>("CurrencyId"),
            MinQuantity = Convert.ToDecimal(Price["MinQuantity"]),
            UnitPrice = Convert.ToDecimal(Price["UnitPrice"]),
            IsTaxIncluded = Sys.ToBoolean(Price["IsTaxIncluded"]),
        };
    }
}
