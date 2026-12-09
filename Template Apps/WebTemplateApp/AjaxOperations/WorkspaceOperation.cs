namespace WebTemplateApp;

/// <summary>
/// Supplies administrator information and diagnostics for the browser workspace.
/// </summary>
[AjaxOperation("App.ConnectionInfo")]
[AjaxOperation("App.ToggleLogSql")]
public sealed class WorkspaceOperation : AjaxOperation
{
    // ● private fields
    static readonly object fLogLock = new();

    // ● public
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        AppUser User = Context.UserContext.CurrentUser;
        if (!(User.IsAdmin || User.IsGod))
        {
            throw new UnauthorizedAccessException();
        }

        RemoteResponse Response = new();
        switch (Request.OperationName.ToUpperInvariant())
        {
            case "APP.CONNECTIONINFO":
                DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
                Response["Name"] = Connection.Name;
                Response["Provider"] = Connection.DbServerType.ToString();
                Response["CommandTimeout"] = Connection.CommandTimeoutSeconds;
                break;
            case "APP.TOGGLELOGSQL":
                lock (fLogLock)
                {
                    Db.Settings.LogSqlStatements = !Db.Settings.LogSqlStatements;
                    Response["Enabled"] = Db.Settings.LogSqlStatements;
                }
                break;
        }
        return Task.FromResult(Response);
    }
}
