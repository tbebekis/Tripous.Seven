namespace MiniCrm.WebApp;

/// <summary>
/// Creates an active standard account on behalf of an administrator.
/// </summary>
[AjaxOperation("AppUser.Create")]
public sealed class CreateUserOperation : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        AppUser Actor = Context.UserContext.CurrentUser;
        if (Actor?.IsActive != true || !(Actor.IsGod || Actor.IsAdmin))
        {
            throw new UnauthorizedAccessException();
        }

        string UserName = GetStringParam(Request, "UserName");
        string FullName = GetStringParam(Request, "FullName");
        string Password = GetStringParam(Request, "Password");
        if (string.IsNullOrWhiteSpace(Password) || Password != GetStringParam(Request, "ConfirmPassword"))
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false });
        }

        try
        {
            AppUserAccounts Accounts = new(Db.GetDefaultConnectionInfo());
            Accounts.CreateUser(Context.UserContext, UserName, FullName, Password);
            return Task.FromResult(new RemoteResponse());
        }
        catch (Exception Error) when (Error is ArgumentException or System.Data.Common.DbException)
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false });
        }
    }
}
