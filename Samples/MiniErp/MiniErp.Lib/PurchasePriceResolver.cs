namespace MiniErp.Lib;

/// <summary>
/// Resolves purchase prices from the supplier's cost per base unit.
/// </summary>
public sealed class PurchasePriceResolver : IPriceResolver
{
    // ● private fields
    readonly SqlStore fStore;

    // ● constructor
    /// <summary>
    /// Uses the connection of the document being priced.
    /// </summary>
    public PurchasePriceResolver(SqlStore Store)
    {
        fStore = Store;
    }

    // ● public
    /// <summary>
    /// Converts the preferred supplier's base unit cost to the transaction unit.
    /// </summary>
    public PriceResult Resolve(PriceResolveArgs Args)
    {
        ArgumentNullException.ThrowIfNull(Args);
        if (Args.TradeType != TradeType.Purchases || string.IsNullOrWhiteSpace(Args.ProductId) || Args.UnitRatio <= 0m)
        {
            return new PriceResult();
        }

        DataRow Price = fStore.SelectResults(@"
select Id, SupplierId, LastCost from ProductSupplier
where (IsActive is not null and IsActive <> 0) and ProductId = :ProductId and LastCost is not null
  and (SupplierId = :SupplierId or (IsDefault is not null and IsDefault <> 0))
order by case when SupplierId = :SupplierId then 0 else 1 end, case when IsDefault is not null and IsDefault <> 0 then 1 else 0 end desc, Id",
            new SqlParams().Add("ProductId", Args.ProductId).Add("SupplierId", Args.PersonId));
        if (Price == null)
        {
            return new PriceResult();
        }

        return new PriceResult
        {
            IsFound = true,
            PriceListId = Price.Field<string>("Id"),
            CustomerId = Price.Field<string>("SupplierId"),
            UnitPrice = Convert.ToDecimal(Price["LastCost"]) * Args.UnitRatio,
        };
    }
}
