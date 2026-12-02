namespace Tripous.Avalon.Desktop;

/// <summary>
/// Supplies lookup choices and locator results for editable detail grid fields.
/// </summary>
public interface IDetailReferenceSource
{
    /// <summary>
    /// Gets the loaded lookup choices for a detail field.
    /// </summary>
    LookupSource GetLookup(FieldDef Field);
    /// <summary>
    /// Reloads the lookup choices from the data source.
    /// </summary>
    Task<LookupSource> ReloadLookupAsync(FieldDef Field);
    /// <summary>
    /// Searches for reference rows for a detail field.
    /// </summary>
    Task<LocatorResult> SearchLocatorAsync(FieldDef Field, LocatorRequest Request);
}
