namespace MiniErp.RemApp;

/// <summary>
/// Uses the API for account administration from the shared user profile form.
/// </summary>
internal sealed class RemoteAppUsersForm : SysAppUsersForm
{
    /// <inheritdoc />
    protected override bool CanManageAccounts()
    {
        return true;
    }
    /// <inheritdoc />
    protected override Task CreateAccountAsync(string UserName, string FullName, string Password)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "AppUser.Create" };
        Request["UserName"] = UserName;
        Request["FullName"] = FullName;
        Request["Password"] = Password;
        return ExecuteAsync(Request);
    }
    /// <inheritdoc />
    protected override Task ResetAccountPasswordAsync(UserContext Context, string UserId, string Password)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "AppUser.ResetPassword" };
        Request["UserId"] = UserId;
        Request["NewPassword"] = Password;
        return ExecuteAsync(Request);
    }
    /// <summary>
    /// Sends the account operation without exposing transport errors or credential data.
    /// </summary>
    async Task ExecuteAsync(RemoteRequest Request)
    {
        JsonObject Response;
        try
        {
            Response = await ((WebApiClient)DataFormContext.Tag).ExecuteAsync(Request);
        }
        catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
        {
            throw new InvalidOperationException("The account operation could not reach the API.");
        }

        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "The account operation failed.");
        }
    }
}
