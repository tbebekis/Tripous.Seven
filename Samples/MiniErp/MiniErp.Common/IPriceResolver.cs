namespace MiniErp.Common;

/// <summary>
/// Defines a price resolver that determines the unit price of a commercial document line.
/// </summary>
public interface IPriceResolver
{
    // ● public
    /// <summary>
    /// Resolves the applicable product price.
    /// </summary>
    PriceResult Resolve(PriceResolveArgs Args);
}
