namespace TemplateWebApi;

/// <summary>
/// Revokes Web API user sessions and removes expired or revoked sessions from the database.
/// </summary>
public sealed class WebApiUserSessions
{
    // ● private fields
    readonly DbConnectionInfo fConnection;

    readonly SqlStore fStore;

    // ● constructor
    /// <summary>
    /// Stores the connection and creates the SQL store for session operations.
    /// </summary>
    public WebApiUserSessions(DbConnectionInfo Connection)
    {
        fConnection = Connection;
        fStore = new(Connection);
    }

    // ● public
    /// <summary>
    /// Revokes every session for the user in the supplied transaction.
    /// </summary>
    public void RevokeForUser(DbTransaction Transaction, string UserId)
    {
        RevokeForUser(Transaction, UserId, null);
    }
    /// <summary>
    /// Revokes every session for the user except the authenticated session to retain.
    /// </summary>
    public void RevokeForUser(DbTransaction Transaction, string UserId, string RetainedSessionId)
    {
        string SqlText = @"
update AppUserSession
set RevokedAt = :UtcNow
where AppUserId = :UserId
    and RevokedAt is null
";
        SqlParams Params = new SqlParams()
            .Add("UtcNow", DateTime.UtcNow)
            .Add("UserId", UserId);
        if (!string.IsNullOrEmpty(RetainedSessionId))
        {
            SqlText += "    and Id <> :RetainedSessionId";
            Params.Add("RetainedSessionId", RetainedSessionId);
        }

        fStore.ExecSql(Transaction, SqlText, Params);
    }
    /// <summary>
    /// Deletes one batch of revoked or expired sessions and returns the number deleted.
    /// </summary>
    public int DeleteInactiveBatch(DateTime UtcNow, int BatchSize)
    {
        string SelectSql = fConnection.GetSqlProvider().ApplyRowLimit(@"
select Id
from AppUserSession
where ExpiresAt <= :UtcNow or RevokedAt is not null
order by Id
", BatchSize);

        SqlParams SelectParams = new SqlParams().Add("UtcNow", UtcNow);
        using (DataTable tblSessions = fStore.Select(SelectSql, SelectParams))
        {
            if (tblSessions.Rows.Count == 0)
            {
                return 0;
            }

            // The DELETE uses one SQL parameter per session ID in the batch.
            // Build the IN list (:Id0, :Id1, ...) and bind each parameter to the ID read from that row.
            SqlParams DeleteParams = new SqlParams().Add("UtcNow", UtcNow);
            List<string> ParamPlaceholders = [];
            for (int Index = 0; Index < tblSessions.Rows.Count; Index++)
            {
                string ParamName = $"Id{Index}";
                ParamPlaceholders.Add($":{ParamName}");
                DeleteParams.Add(ParamName, tblSessions.Rows[Index].Field<string>("Id"));
            }

            string IdList = string.Join(", ", ParamPlaceholders);
            string DeleteSql = $@"
delete from AppUserSession
where Id in ({IdList})
    and (ExpiresAt <= :UtcNow or RevokedAt is not null)
";
            return fStore.ExecSql(DeleteSql, DeleteParams);
        }
    }
}
