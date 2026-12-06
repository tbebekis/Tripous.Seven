namespace MiniErp.Common;

/// <summary>
/// Defines the commercial nature of a document line.
/// </summary>
public enum TradeLineType
{
    /// <summary>No line type is specified.</summary>
    None = 0,
    /// <summary>A tangible product or material.</summary>
    Item = 1,
    /// <summary>A service.</summary>
    Service = 2,
}
