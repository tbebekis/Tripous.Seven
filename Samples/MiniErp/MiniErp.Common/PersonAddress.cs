namespace MiniErp.Common;

/// <summary>
/// Describes the address fields used to match a tax jurisdiction.
/// </summary>
public class PersonAddress
{
    /// <summary>
    /// Gets or sets the country identifier.
    /// </summary>
    public string CountryId { get; set; }
    /// <summary>
    /// Gets or sets the state or province.
    /// </summary>
    public string Region { get; set; }
    /// <summary>
    /// Gets or sets the postal code.
    /// </summary>
    public string PostalCode { get; set; }
}
