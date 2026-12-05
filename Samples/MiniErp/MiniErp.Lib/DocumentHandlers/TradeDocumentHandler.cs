namespace MiniErp.Lib;

/// <summary>
/// Writes the common posting values for commercial documents.
/// </summary>
static internal class TradeDocumentHandler
{
    // ● internal
    /// <summary>
    /// The TinyERP status for posted documents.
    /// </summary>
    internal const int PostedStatus = 2;

    /// <summary>
    /// Updates the locked document with the final code and posting audit values.
    /// </summary>
    static internal void Post(SqlStore Store, DbTransaction Transaction, object Id, string Code, string UserId)
    {
        const string SqlText = @"
update Trade
set Code = :Code, TradeStatusId = :Posted, IsLocked = 1,
    PostingDate = :PostingDate, PostedAt = :PostedAt, PostedBy = :UserId,
    ModifiedAt = :PostedAt, ModifiedBy = :UserId
where Id = :Id";
        SqlParams Params = new SqlParams().Add("Id", Id).Add("Code", Code)
            .Add("Posted", PostedStatus).Add("PostingDate", DateTime.Today)
            .Add("PostedAt", DateTime.UtcNow).Add("UserId", UserId);
        if (Store.ExecSql(Transaction, SqlText, Params) != 1)
        {
            throw new InvalidOperationException("The sales order could not be posted.");
        }
    }
}
