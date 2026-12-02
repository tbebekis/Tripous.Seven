namespace Tripous.Avalon.Desktop;

/// <summary>
/// Supplies FactBox data for a saved item from a remote data source.
/// </summary>
public interface IFactBoxDataSource
{
    /// <summary>
    /// Loads the FactBoxes that the server exposes for the selected item.
    /// </summary>
    Task<List<JsonItemFactBox>> LoadFactBoxesAsync(object RowId);
}
