namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    // ● protected
    /// <summary>
    /// Resolves a draft line price in the requested unit while retaining prices from source documents.
    /// </summary>
    protected decimal? ResolveCommercialPrice(DataRow Line, object UnitId, decimal? Quantity = null)
    {
        if (CurrentRow == null || !Line.IsNull("SourceTradeLineId") || Line.IsNull("ProductId"))
        {
            return null;
        }

        DataRow Unit = LoadCommercialUnit(Line, UnitId);
        PriceResolveArgs Args = new()
        {
            TradeType = (TradeType)TradeType,
            PriceListTypeId = CurrentRow.Field<string>("PriceListTypeId"),
            CurrencyId = CurrentRow.Field<string>("CurrencyId"),
            PersonId = CurrentRow.Field<string>("PersonId"),
            ProductId = Line.Field<string>("ProductId"),
            UnitOfMeasureId = Unit?.Field<string>("Id") ?? UnitId as string,
            UnitRatio = GetCommercialUnitRatio(Unit),
            Quantity = Quantity ?? Line.Field<decimal?>("Quantity") ?? 0m,
            TradeDate = CurrentRow.Field<DateTime?>("TradeDate") ?? DateTime.Today,
        };
        IPriceResolver Resolver = AppSettings.CreateResolver<IPriceResolver>(
            $"{CommercialSettingsGroup}.PriceResolverClassName", UserContext, Store);
        PriceResult Result = Resolver.Resolve(Args);
        if (!Result.IsFound)
        {
            return null;
        }

        return Result.IsTaxIncluded ? GetTaxExclusiveUnitPrice(Line, Result.UnitPrice) : RoundAmount(Result.UnitPrice);
    }
}
