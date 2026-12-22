namespace Tripous.Data;

/// <summary>
/// Supplies the working tables and asynchronous data operations used by a form.
/// </summary>
public interface IDataModule
{
    /// <summary>
    /// Gets the table bound to the list grid.
    /// </summary>
    MemTable ListTable { get; }
    /// <summary>
    /// Gets the root of the editable table tree.
    /// </summary>
    MemTable ItemTable { get; }
    /// <summary>
    /// Gets a working item table by name, including nested detail tables.
    /// </summary>
    MemTable GetTable(string TableName)
    {
        return ItemTable.GetTreeAsFlatList().FirstOrDefault(Table =>
            string.Equals(Table.TableName, TableName, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"Table not found: {TableName}");
    }
    /// <summary>
    /// Gets the key returned by the last successful commit.
    /// </summary>
    object LastCommittedId { get; }
    /// <summary>
    /// Resolves the filters available for the selected list.
    /// </summary>
    SqlFilterDefs GetListFilterDefinitions(SelectDef Select);
    /// <summary>
    /// Loads the selected list and returns its row count.
    /// </summary>
    Task<int> ListSelectAsync(SelectDef Select, SqlFilterDefs Filters);
    /// <summary>
    /// Prepares a new item for editing.
    /// </summary>
    Task InsertAsync();
    /// <summary>
    /// Adds a new detail row with the defaults for the current item.
    /// </summary>
    Task<DataRow> AddDetailAsync(MemTable Table);
    /// <summary>
    /// Deletes the selected item.
    /// </summary>
    Task DeleteAsync(object RowId);
    /// <summary>
    /// Deletes only the selected version. Older implementations must never ignore the version.
    /// </summary>
    Task DeleteAsync(object RowId, string ExpectedRowVersion)
    {
        throw new NotSupportedException("This data source does not support versioned deletes.");
    }
    /// <summary>
    /// Loads an item for editing.
    /// </summary>
    Task EditAsync(object RowId);
    /// <summary>
    /// Saves the current item and its detail changes.
    /// </summary>
    Task CommitAsync();
    /// <summary>
    /// Returns whether the item has pending changes.
    /// </summary>
    bool HasChanges();
    /// <summary>
    /// Rejects pending edits.
    /// </summary>
    void Cancel();
}
