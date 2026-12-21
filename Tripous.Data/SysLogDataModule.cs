/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Reads system log entries and appends records supplied by the application logger.
/// </summary>
[TypeStore]
public class SysLogDataModule : DataModule
{
    // ● protected
    /// <summary>
    /// Allows timestamp ranges on the fixed-width UTC text representation.
    /// </summary>
    protected override ConditionOp[] GetFilterConditionOps(DataFieldType DataType)
        => DataType == DataFieldType.String
            ? [.. base.GetFilterConditionOps(DataType), ConditionOp.Between]
            : base.GetFilterConditionOps(DataType);

    // ● public
    /// <summary>
    /// Rejects insertion through the data form operations.
    /// </summary>
    public override void CheckCanInsert()
    {
        throw new NotSupportedException("System log entries are read-only.");
    }
    /// <summary>
    /// Rejects deletion through the data form operations.
    /// </summary>
    public override void CheckCanDelete(object RowId)
    {
        throw new NotSupportedException("System log entries are read-only.");
    }
    /// <summary>
    /// Rejects updates through the data form operations.
    /// </summary>
    public override void CheckCanCommit(bool Reselect)
    {
        throw new NotSupportedException("System log entries are read-only.");
    }
    /// <summary>
    /// Rejects edits made through the list view.
    /// </summary>
    public override void ListSave()
    {
        throw new NotSupportedException("System log entries are read-only.");
    }

    /// <summary>
    /// Appends one record to the system log.
    /// </summary>
    /// <param name="FillRow">Populates a new SYS_LOG row before the transaction starts.</param>
    public void Append(Action<DataRow> FillRow)
    {
        ArgumentNullException.ThrowIfNull(FillRow);
        DataRow Row = ItemTable.NewRow();
        FillRow(Row);
        SqlParams Params = new();
        foreach (DataColumn Column in ItemTable.Columns)
        {
            object Value = Row[Column];
            if (Column.MaxLength > 0 && Value is string Text && Text.Length > Column.MaxLength)
            {
                int Length = Column.MaxLength;
                if (char.IsHighSurrogate(Text[Length - 1]))
                    Length--;
                Value = Text[..Length];
            }
            Params.Add(Column.ColumnName, Value);
        }

        // Execute through the provider so a failed log write does not enqueue another log entry.
        DbConnectionInfo Info = Db.GetConnectionInfo(ModuleDef.ConnectionName);
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            using (DbCommand Command = Store.Provider.CreateCommand(Context.Transaction, ItemTable.Sqls.InsertRowSql, Params, Info.CommandTimeoutSeconds))
            {
                Command.ExecuteNonQuery();
            }
            Context.Commit();
        }
    }
}
