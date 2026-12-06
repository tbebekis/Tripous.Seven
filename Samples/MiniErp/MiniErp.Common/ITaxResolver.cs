namespace MiniErp.Common;

/// <summary>
/// Defines a tax resolver that determines the tax components of a commercial document line.
/// </summary>
public interface ITaxResolver
{
    // ● public
    /// <summary>
    /// Resolves the applicable tax rules and calculates the tax result.
    /// </summary>
    TaxResult Resolve(TaxResolveArgs Args);
}
