namespace MiniErp.Lib;

/// <summary>
/// Provides the common draft lifecycle for MiniErp documents.
/// </summary>
public abstract class DocumentDataModule : DataModule
{
    // ● internal
    /// <summary>
    /// The TinyERP status for draft documents.
    /// </summary>
    internal const int DraftStatus = 1;

    // ● private
    /// <summary>
    /// Returns whether an existing document is a draft of this document type.
    /// </summary>
    bool IsStoredDraft(object RowId)
    {
        string SqlText = $@"
select count(*)
from {ItemTable.TableName}
where {ItemTable.KeyField} = :Id and DocumentTypeId = :DocumentTypeId and {StatusFieldName} = :Status";
        SqlParams Params = new SqlParams().Add("Id", RowId).Add("DocumentTypeId", DraftDocumentTypeId).Add("Status", DraftStatus);
        return Convert.ToInt32(Store.SelectResult(SqlText, 0, Params)) == 1;
    }

    // ● protected
    /// <summary>
    /// Initializes a new document with its own type and draft status.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["DocumentTypeId"] = DraftDocumentTypeId;
        CurrentRow[StatusFieldName] = DraftStatus;
    }
    /// <summary>
    /// Locks the stored draft and rejects changes made by another session.
    /// </summary>
    protected void LockStoredDraft(DbTransaction Transaction, object RowId, DataRow Original = null)
    {
        string SqlText = Db.GetConnectionInfo(ModuleDef.ConnectionName).GetSqlProvider().SelectForUpdateSql(ItemTable.TableName, ItemTable.KeyField);
        DataRow Stored = Store.SelectResults(Transaction, SqlText, new SqlParams().Add(ItemTable.KeyField, RowId));
        if (Stored == null || !Equals(Stored["DocumentTypeId"], DraftDocumentTypeId) ||
            Convert.ToInt32(Stored[StatusFieldName]) != DraftStatus ||
            (Stored.Table.Columns.Contains("IsLocked") && Convert.ToBoolean(Stored["IsLocked"])) ||
            (Stored.Table.Columns.Contains("IsCancelled") && Convert.ToBoolean(Stored["IsCancelled"])))
        {
            throw new InvalidOperationException("The document is no longer an unlocked draft.");
        }

        if (Original != null && Original.Table.Columns.Contains("ModifiedAt"))
        {
            object OldValue = Original["ModifiedAt", DataRowVersion.Original];
            object NewValue = Stored["ModifiedAt"];
            DateTime? OldTime = OldValue == DBNull.Value ? null : Convert.ToDateTime(OldValue, CultureInfo.InvariantCulture);
            DateTime? NewTime = NewValue == DBNull.Value ? null : Convert.ToDateTime(NewValue, CultureInfo.InvariantCulture);
            if (OldTime != NewTime)
            {
                throw new InvalidOperationException("The document has changed. Reload it and try again.");
            }
        }
    }
    /// <summary>
    /// Checks the stored status in the same transaction that writes a draft.
    /// </summary>
    protected override void TableSet_TransactionStageCommit(object Sender, TransactionEventArgs Args)
    {
        base.TableSet_TransactionStageCommit(Sender, Args);
        if (Args.Stage == TransactionStage.Post && Args.ExecTime == ExecTime.Before &&
            CurrentRow is DataRow Row && Row.RowState != DataRowState.Added)
        {
            LockStoredDraft(Args.Transaction, Row[ItemTable.KeyField], Row);
        }
    }
    /// <summary>
    /// Checks the stored status in the same transaction that deletes a draft.
    /// </summary>
    protected override void TableSet_TransactionStageDelete(object Sender, TransactionEventArgs Args)
    {
        base.TableSet_TransactionStageDelete(Sender, Args);
        if (Args.Stage == TransactionStage.Post && Args.ExecTime == ExecTime.Before)
        {
            LockStoredDraft(Args.Transaction, Args.RowId);
        }
    }

    // ● public
    /// <summary>
    /// Opens a draft of this document type by ID.
    /// </summary>
    public override bool Edit(object RowId)
    {
        CheckCanEdit(RowId);
        return IsStoredDraft(RowId) && base.Edit(RowId);
    }
    /// <summary>
    /// Validates that an existing row belongs to the draft sales order module before deletion.
    /// </summary>
    public override void CheckCanDelete(object RowId)
    {
        base.CheckCanDelete(RowId);
        if (!IsStoredDraft(RowId))
        {
            throw new InvalidOperationException("Only a draft of this document type can be deleted here.");
        }
    }
    /// <summary>
    /// Rejects documents outside the configured draft workflow.
    /// </summary>
    public override void CheckCanCommit(bool Reselect)
    {
        base.CheckCanCommit(Reselect);
        DataRow Row = CurrentRow;
        if (Row == null ||
            !Equals(Row["DocumentTypeId"], DraftDocumentTypeId) ||
            Convert.ToInt32(Row[StatusFieldName]) != DraftStatus ||
            (Row.RowState != DataRowState.Added && !IsStoredDraft(Row[ItemTable.KeyField])))
        {
            throw new InvalidOperationException("Only a draft of this document type can be saved here.");
        }
    }

    // ● properties
    /// <summary>
    /// Gets the document type handled by the concrete module.
    /// </summary>
    protected abstract string DraftDocumentTypeId { get; }
    /// <summary>
    /// Gets the field containing the document lifecycle status.
    /// </summary>
    protected abstract string StatusFieldName { get; }
}
