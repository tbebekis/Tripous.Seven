namespace MiniErp.Lib;

/// <summary>
/// Identifies the MiniErp sales order document and its numbering series.
/// </summary>
[TypeStore]
public sealed class SalesOrderDataModule : SalesDataModule
{
    // ● internal
    /// <summary>
    /// The ID of the sales order document type.
    /// </summary>
    internal const string DocumentTypeId = "44dc0c77-aea4-4559-b1c2-315399dcb4ca";
    /// <summary>
    /// The ID of the sales order draft series.
    /// </summary>
    internal const string DraftSeriesId = "b47ee15c-c4bf-4c62-9db0-00e7474c5f6c";
    /// <summary>
    /// The code provider name for sales order drafts.
    /// </summary>
    internal const string DraftSeriesCode = "DRAFT-SalesOrder";

    // ● private fields
    const string FinalSeriesCode = "SalesOrder";
    const string FinalSeriesId = "8eec502d-4c8f-463c-b1eb-1b9cbb02edc5";

    // ● private
    /// <summary>
    /// Sets up the final series for a database that still references the draft series.
    /// </summary>
    void EnsureFinalSeries(DbTransaction Transaction)
    {
        string SqlText = Db.GetConnectionInfo(ModuleDef.ConnectionName).GetSqlProvider().SelectForUpdateSql("DocumentType", "Id");
        SqlParams Params = new SqlParams().Add("Id", DocumentTypeId);
        DataRow Type = Store.SelectResults(Transaction, SqlText, Params);
        if (Type == null || !Convert.ToBoolean(Type["IsActive"]))
        {
            throw new InvalidOperationException("The sales order document type is unavailable.");
        }

        if (Equals(Type["NumberSeriesId"], DraftSeriesId))
        {
            string Table = DbConfig.SysNumberSeriesTableName;
            DataTableDef.ValidateIdentifier(Table);
            SqlText = $@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, IsActive)
values (:SeriesId, :SeriesCode, 'Sales Order', 'SO-{{YYYY}}-{{XXXXXX}}', 0, 1, 1)";
            Store.ExecSql(Transaction, SqlText, new SqlParams().Add("SeriesId", FinalSeriesId).Add("SeriesCode", FinalSeriesCode));
            Store.ExecSql(Transaction, "update DocumentType set NumberSeriesId = :SeriesId where Id = :Id",
                Params.Add("SeriesId", FinalSeriesId));
        }
    }

    // ● static internal
    /// <summary>
    /// Registers the final sales order code provider used by posting.
    /// </summary>
    static internal void RegisterFinalCodeProvider()
    {
        DataRegistry.AddOrUpdateCodeProvider(FinalSeriesCode);
    }

    // ● public
    /// <summary>
    /// Posts a saved draft and returns its final number.
    /// </summary>
    public string Post()
    {
        if (State != DataMode.Edit || CurrentRow == null || HasChanges())
        {
            throw new InvalidOperationException("Save or cancel the draft changes before posting.");
        }
        if (string.IsNullOrWhiteSpace(CurrentUserId) || UserContext?.CurrentUser?.IsActive != true)
        {
            throw new InvalidOperationException("An active user is required to post a sales order.");
        }
        if (GetTable("TradeLine").Rows.Count == 0)
        {
            throw new InvalidOperationException("Add at least one order line before posting.");
        }

        object OrderId = Id;
        string Code = null;
        Store.ExecSql(Transaction =>
        {
            LockStoredDraft(Transaction, OrderId, CurrentRow);
            EnsureFinalSeries(Transaction);
            Code = GetNextCodeLocked(Transaction, DataRegistry.CodeProviders.Get(FinalSeriesCode));
            TradeDocumentHandler.Post(Store, Transaction, OrderId, Code, CurrentUserId);
        });
        TableSet.ProcessEmpty();
        State = DataMode.None;
        return Code;
    }

    // ● properties
    /// <summary>
    /// Gets the document type for sales orders.
    /// </summary>
    protected override string DraftDocumentTypeId => DocumentTypeId;
}
