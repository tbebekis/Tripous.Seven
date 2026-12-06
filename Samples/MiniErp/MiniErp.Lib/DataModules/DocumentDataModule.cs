namespace MiniErp.Lib;

/// <summary>
/// Provides the common draft lifecycle for MiniErp documents.
/// </summary>
public abstract partial class DocumentDataModule : DataModule
{
    string fResolvedDocumentTypeId;

    // ● private
    /// <summary>
    /// Returns whether an existing document is a draft of this document type.
    /// </summary>
    bool IsStoredDraft(object RowId)
    {
        return HasStoredStatus(RowId, (int)TradeStatus.Draft);
    }

    // ● protected
    /// <summary>
    /// Determines whether the stored document belongs to this module and has the given status.
    /// </summary>
    protected bool HasStoredStatus(object RowId, int Status)
    {
        string SqlText = $@"
select count(*)
from {ItemTable.TableName}
where {ItemTable.KeyField} = :Id and DocumentTypeId = :DocumentTypeId and {StatusFieldName} = :Status";
        SqlParams Params = new SqlParams().Add("Id", RowId).Add("DocumentTypeId", DraftDocumentTypeId).Add("Status", Status);
        return Convert.ToInt32(Store.SelectResult(SqlText, 0, Params)) == 1;
    }

    /// <summary>
    /// Initializes a new document with its own type and draft status.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["DocumentTypeId"] = DraftDocumentTypeId;
        CurrentRow[StatusFieldName] = (int)TradeStatus.Draft;
    }
    /// <summary>
    /// Locks the stored draft and rejects changes made by another session.
    /// </summary>
    protected void LockStoredDraft(DbTransaction Transaction, object RowId, DataRow Original = null)
    {
        string SqlText = Db.GetConnectionInfo(ModuleDef.ConnectionName).GetSqlProvider().SelectForUpdateSql(ItemTable.TableName, ItemTable.KeyField);
        DataRow Stored = Store.SelectResults(Transaction, SqlText, new SqlParams().Add(ItemTable.KeyField, RowId));
        if (Stored == null || !Equals(Stored["DocumentTypeId"], DraftDocumentTypeId) ||
            Convert.ToInt32(Stored[StatusFieldName]) != (int)TradeStatus.Draft ||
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
    /// Opens a document of the configured type by ID.
    /// </summary>
    public override bool Edit(object RowId)
    {
        CheckCanEdit(RowId);
        return CanOpenDocument(RowId) && base.Edit(RowId);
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
            Convert.ToInt32(Row[StatusFieldName]) != (int)TradeStatus.Draft ||
            (Row.RowState != DataRowState.Added && !IsStoredDraft(Row[ItemTable.KeyField])))
        {
            throw new InvalidOperationException("Only a draft of this document type can be saved here.");
        }
    }

    /// <summary>
    /// Posts a saved draft using its final series and commits document effects in the same transaction.
    /// </summary>
    public string Post()
    {
        if (State != DataMode.Edit || Status != TradeStatus.Draft || HasChanges())
        {
            throw new InvalidOperationException("Save or cancel the draft changes before posting.");
        }
        if (UserContext?.CurrentUser?.IsActive != true || string.IsNullOrWhiteSpace(CurrentUserId))
        {
            throw new InvalidOperationException("An active user is required to post a document.");
        }
        CheckCanPost();

        object DocumentId = Id;
        string Code = null;
        Store.ExecSql(Transaction =>
        {
            LockStoredDraft(Transaction, DocumentId, CurrentRow);
            DataRow DocumentType = Store.SelectResults(Transaction, "select * from DocumentType where Id = :Id",
                new SqlParams().Add("Id", CurrentRow["DocumentTypeId"]));
            if (DocumentType == null || !Convert.ToBoolean(DocumentType["IsActive"]))
            {
                throw new InvalidOperationException("The document type is unavailable.");
            }
            string SeriesCode = Convert.ToString(Store.SelectResult(Transaction,
                $"select Code from {DbConfig.SysNumberSeriesTableName} where Id = :Id", null,
                new SqlParams().Add("Id", DocumentType["NumberSeriesId"])));
            if (string.IsNullOrWhiteSpace(SeriesCode))
            {
                throw new InvalidOperationException("The document type has no available number series.");
            }
            Code = GetNextCodeLocked(Transaction, new CodeProviderDef { Name = SeriesCode });
            MarkPosted(Transaction, DocumentId, Code);
            OnDocumentPosted(Transaction, Code, DocumentType);
        });
        TableSet.ProcessEmpty();
        State = DataMode.None;
        return Code;
    }

    /// <summary>
    /// Stores the final code and posting audit values supported by the document.
    /// </summary>
    protected virtual void MarkPosted(DbTransaction Transaction, object DocumentId, string Code)
    {
        string Table = ItemTable.TableName;
        string StatusField = StatusFieldName;
        DataTableDef.ValidateIdentifier(Table);
        DataTableDef.ValidateIdentifier(StatusField);
        Store.ExecSql(Transaction, $@"
update {Table}
set Code = :Code, {StatusField} = :Status, IsLocked = 1, PostingDate = :Date,
    PostedAt = :Now, PostedBy = :User, ModifiedAt = :Now, ModifiedBy = :User
where Id = :Id", new SqlParams().Add("Id", DocumentId).Add("Code", Code).Add("Status", (int)TradeStatus.Posted)
            .Add("Date", DateTime.Today).Add("Now", DateTime.UtcNow).Add("User", CurrentUserId));
    }

    /// <summary>
    /// Applies document-specific effects within the posting transaction.
    /// </summary>
    protected virtual void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
    }

    /// <summary>
    /// Allows posted and completed documents to open for inspection.
    /// </summary>
    protected virtual bool CanOpenDocument(object RowId)
    {
        return IsStoredDraft(RowId) || HasStoredStatus(RowId, (int)TradeStatus.Posted)
            || HasStoredStatus(RowId, (int)TradeStatus.Completed) || HasStoredStatus(RowId, (int)TradeStatus.Cancelled);
    }

    /// <summary>
    /// Resolves an installed document type and keeps its identity for the life of the module.
    /// </summary>
    protected string ResolveDocumentTypeId(string Code)
    {
        if (fResolvedDocumentTypeId == null)
        {
            object Id = Store.SelectResult("select Id from DocumentType where Code = :Code", null, new SqlParams().Add("Code", Code));
            if (Sys.IsNull(Id))
            {
                throw new InvalidOperationException($"Document type '{Code}' is unavailable.");
            }
            fResolvedDocumentTypeId = Convert.ToString(Id);
        }
        return fResolvedDocumentTypeId;
    }

    /// <summary>
    /// Locks a row within the posting transaction.
    /// </summary>
    protected DataRow LockRow(DbTransaction Transaction, string Table, object Id)
    {
        SqlProvider Provider = Db.GetConnectionInfo(ModuleDef.ConnectionName).GetSqlProvider();
        return Store.SelectResults(Transaction, Provider.SelectForUpdateSql(Table, "Id"), new SqlParams().Add("Id", Id));
    }

    /// <summary>
    /// Checks document-specific prerequisites before starting the posting transaction.
    /// </summary>
    protected virtual void CheckCanPost()
    {
    }

    // ● properties
    /// <summary>
    /// Gets the status of the currently loaded document.
    /// </summary>
    public TradeStatus Status => CurrentRow == null || CurrentRow.IsNull(StatusFieldName)
        ? TradeStatus.None
        : (TradeStatus)Convert.ToInt32(CurrentRow[StatusFieldName]);
    /// <summary>
    /// Indicates whether the loaded document is posted.
    /// </summary>
    public bool IsPosted => Status == TradeStatus.Posted;
    /// <summary>
    /// Gets the document type handled by the concrete module.
    /// </summary>
    protected abstract string DraftDocumentTypeId { get; }
    /// <summary>
    /// Gets the field containing the document lifecycle status.
    /// </summary>
    protected abstract string StatusFieldName { get; }
}
