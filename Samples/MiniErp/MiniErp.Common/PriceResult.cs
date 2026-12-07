namespace MiniErp.Common;

/// <summary>
/// Contains the selected product price and its source information.
/// </summary>
public class PriceResult
{
    // ● properties
    /// <summary>
    /// Indicates that an applicable price list row was found.
    /// </summary>
    public bool IsFound { get; set; }
    /// <summary>
    /// Selected price list row identifier.
    /// </summary>
    public string PriceListId { get; set; } = "";
    /// <summary>
    /// Selected price list type identifier.
    /// </summary>
    public string PriceListTypeId { get; set; } = "";
    /// <summary>
    /// Currency identifier of the selected price list type.
    /// </summary>
    public string CurrencyId { get; set; } = "";
    /// <summary>
    /// Discount category associated with the selected price row.
    /// </summary>
    public string DiscountCategoryId { get; set; } = "";
    /// <summary>
    /// Customer identifier of a customer-specific price row.
    /// </summary>
    public string CustomerId { get; set; } = "";
    /// <summary>
    /// Minimum quantity of the selected quantity break.
    /// </summary>
    public decimal MinQuantity { get; set; }
    /// <summary>
    /// Unit price stored in the selected price row.
    /// </summary>
    public decimal UnitPrice { get; set; }
    /// <summary>
    /// Indicates that the stored unit price includes indirect tax.
    /// </summary>
    public bool IsTaxIncluded { get; set; }
}
