namespace MiniErp.Lib;

/// <summary>
/// Maintains customer selection, address snapshots and sales defaults.
/// </summary>
public abstract partial class SalesDataModule : TradeDataModule
{
    // ● internal
    /// <summary>
    /// The TinyERP trade type for sales.
    /// </summary>
    internal const int SalesType = 1;

    // ● properties
    /// <summary>
    /// Gets the trade type shared by all sales documents.
    /// </summary>
    protected sealed override int TradeType => SalesType;

    /// <summary>
    /// Gets the role required for a sales customer.
    /// </summary>
    protected sealed override string PartnerRole => "CUS";

    /// <summary>
    /// Gets the user-facing customer name.
    /// </summary>
    protected sealed override string PartnerTitle => "customer";
}
