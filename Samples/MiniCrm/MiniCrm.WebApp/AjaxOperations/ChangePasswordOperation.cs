namespace MiniCrm.WebApp;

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
            WebApiUserSessions Sessions = new(Connection);
            Accounts.ChangePassword(Context.UserContext, CurrentPassword, NewPassword, Sessions.RevokeForUser);
            return Task.FromResult(new RemoteResponse());
        }
        catch (Exception)
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false });
        }
    }
}
