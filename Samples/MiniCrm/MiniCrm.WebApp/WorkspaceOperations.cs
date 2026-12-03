namespace MiniCrm.WebApp;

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

/// <summary>
/// Changes the password of the authenticated account and revokes its API sessions.
/// </summary>
[AjaxOperation("AppUser.ChangePassword")]
public sealed class ChangePasswordOperation : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        string CurrentPassword = GetStringParam(Request, "CurrentPassword");
        string NewPassword = GetStringParam(Request, "NewPassword");
        if (string.IsNullOrEmpty(CurrentPassword) || string.IsNullOrWhiteSpace(NewPassword)
            || NewPassword != GetStringParam(Request, "ConfirmPassword"))
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false });
        }

        try
        {
            DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
            AppUserAccounts Accounts = new(Connection);
            CrmUserSessions Sessions = new(Connection);
            Accounts.ChangePassword(Context.UserContext, CurrentPassword, NewPassword, Sessions.RevokeForUser);
            return Task.FromResult(new RemoteResponse());
        }
        catch (Exception)
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false });
        }
    }
}
