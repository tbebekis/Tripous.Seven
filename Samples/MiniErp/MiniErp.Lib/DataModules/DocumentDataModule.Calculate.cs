namespace MiniErp.Lib;

public abstract partial class DocumentDataModule
{
    /// <summary>
    /// Runs any calculations needed after restoring an unsaved draft and applying its field change.
    /// </summary>
    protected virtual void RecalculateDraft(DataRow ChangedRow, string FieldName)
    {
    }

    /// <summary>
    /// Recalculates a working draft on a fresh module and returns its item packet without saving.
    /// </summary>
    public JsonDataModule JsonCalculate(JsonDataModule Draft, string TableName, string FieldName, string RowKey)
    {
        ValidateJsonItemTree(Draft);
        if (State != DataMode.None || Draft.State is not ((int)DataMode.Insert or (int)DataMode.Edit))
        {
            throw new ArgumentException("A working draft for this document module is required.", nameof(Draft));
        }

        RestoreJsonItemTree(Draft);
        if (ItemTable.Rows.Count != 1 || CurrentRow == null || Status != TradeStatus.Draft ||
            !Equals(CurrentRow["DocumentTypeId"], DraftDocumentTypeId))
        {
            throw new InvalidOperationException("Only a draft of this document type can be recalculated.");
        }

        DataRow ChangedRow = null;
        if (!string.IsNullOrWhiteSpace(TableName) || !string.IsNullOrWhiteSpace(FieldName) ||
            !string.IsNullOrWhiteSpace(RowKey))
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(TableName);
            ArgumentException.ThrowIfNullOrWhiteSpace(FieldName);
            MemTable Table = GetTable(TableName);
            DataColumn Field = Table.Columns[FieldName]
                ?? throw new ArgumentException($"Field '{FieldName}' was not found in '{TableName}'.", nameof(FieldName));
            FieldName = Field.ColumnName;
            if (Table == ItemTable && string.IsNullOrWhiteSpace(RowKey))
            {
                ChangedRow = CurrentRow;
            }
            else
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(RowKey);
                ChangedRow = Table.Rows.Cast<DataRow>().SingleOrDefault(Row => Row.RowState != DataRowState.Deleted &&
                    string.Equals(Convert.ToString(Row[Table.KeyField]), RowKey, StringComparison.OrdinalIgnoreCase))
                    ?? throw new KeyNotFoundException($"Row '{RowKey}' was not found in '{TableName}'.");
            }
            ColumnChanged(Table, new DataColumnChangeEventArgs(ChangedRow, Field, ChangedRow[Field]));
        }

        RecalculateDraft(ChangedRow, FieldName);
        return new JsonDataModule(this);
    }
}
