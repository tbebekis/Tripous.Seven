namespace TemplateWebApi;

/// <summary>
/// Handles credential input and safe responses for the TemplateApplication password operations.
/// </summary>
internal abstract class PasswordOperation : RemoteOperation
{
    // ● protected
    /// <summary>
    /// Reads a string without normalizing password whitespace.
    /// </summary>
    static protected string ReadText(RemoteRequest Request, string Name)
    {
        if (Request.Params == null || !Request.Params.TryGetValue(Name, out object Value))
        {
            return null;
        }

        if (Value is JsonElement Element && Element.ValueKind == JsonValueKind.String)
        {
            return Element.GetString();
        }

        return Value as string;
    }
    /// <summary>
    /// Runs an account operation and keeps unexpected error details out of the response.
    /// </summary>
    static protected RemoteResponse ExecuteAccountOperation(Action<AppUserAccounts, WebApiUserSessions> Execute)
    {
        try
        {
            DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
            AppUserAccounts Accounts = new(Connection);
            WebApiUserSessions Sessions = new(Connection);
            Execute(Accounts, Sessions);
            return new RemoteResponse();
        }
        catch (UnauthorizedAccessException Error)
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = Error.Message };
        }
        catch (Exception)
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = "The password operation failed." };
        }
    }
}

/// <summary>
/// Changes the password of the account identified by the authenticated session.
/// </summary>
[RemoteOperation("AppUser.ChangePassword")]
internal sealed class ChangePasswordOperation : PasswordOperation
{
    // ● public
    /// <summary>
    /// Verifies the current password and changes the signed-in account password.
    /// </summary>
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        string CurrentPassword = ReadText(Request, "CurrentPassword");
        string NewPassword = ReadText(Request, "NewPassword");
        if (string.IsNullOrEmpty(CurrentPassword) || string.IsNullOrWhiteSpace(NewPassword))
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = "The current and new passwords are required." };
        }

        return ExecuteAccountOperation((Accounts, Sessions) =>
        {
            Accounts.ChangePassword(UserContext, CurrentPassword, NewPassword, (Transaction, UserId) =>
            {
                Sessions.RevokeForUser(Transaction, UserId, UserContext.SessionId);
            });
        });
    }
}

/// <summary>
/// Resets the selected account password on behalf of an administrator.
/// </summary>
[RemoteOperation("AppUser.ResetPassword")]
internal sealed class ResetPasswordOperation : PasswordOperation
{
    // ● public
    /// <summary>
    /// Resets the target account password after checking the actor's privileges.
    /// </summary>
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        string UserId = ReadText(Request, "UserId");
        string NewPassword = ReadText(Request, "NewPassword");
        if (string.IsNullOrWhiteSpace(UserId) || string.IsNullOrWhiteSpace(NewPassword))
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = "The target account and new password are required." };
        }

        return ExecuteAccountOperation((Accounts, Sessions) =>
        {
            Accounts.ResetPassword(UserContext, UserId, NewPassword, Sessions.RevokeForUser);
        });
    }
}

/// <summary>
/// Provisions an active standard account for an administrator.
/// </summary>
[RemoteOperation("AppUser.Create")]
internal sealed class CreateUserOperation : PasswordOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        string UserName = ReadText(Request, "UserName");
        string FullName = ReadText(Request, "FullName");
        string Password = ReadText(Request, "Password");
        return ExecuteAccountOperation((Accounts, _) => Accounts.CreateUser(UserContext, UserName, FullName, Password));
    }
}
