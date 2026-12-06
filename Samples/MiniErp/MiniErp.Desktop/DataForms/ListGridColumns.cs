namespace MiniErp.Desktop;

/// <summary>
/// Formats columns used by MiniErp list grids.
/// </summary>
internal static class ListGridColumns
{
    /// <summary>
    /// Displays stored enum values by name in a list column.
    /// </summary>
    internal static void ShowEnum<T>(GroupGrid Grid, string ColumnName) where T : struct, Enum
    {
        GroupGridColumn Column = Grid.Columns.FirstOrDefault(Item => Item.Name == ColumnName);
        if (Column == null)
        {
            return;
        }

        GroupGridLookupColumn Lookup = new()
        {
            Name = Column.Name,
            Header = Column.Header,
            ValueType = Column.ValueType,
            IsReadOnly = true,
            LookupItemsSource = Enum.GetValues<T>().Select(Value => new { Id = Convert.ToInt32(Value), Name = Value.ToString() }),
            ValueMember = "Id",
            DisplayMember = "Name",
        };
        int Index = Grid.Columns.IndexOf(Column);
        Grid.Columns.RemoveAt(Index);
        Grid.Columns.Insert(Index, Lookup);
        Grid.BestFitColumns();
    }
}
