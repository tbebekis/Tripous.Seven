namespace MiniCrm.WebApi;

/// <summary>
/// Returns read-only database connection metadata for an administrator.
/// </summary>
[RemoteOperation("App.ConnectionInfo")]
internal sealed class GetConnectionInfoOperation : RemoteOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        AppUser User = UserContext?.CurrentUser;
        if (User?.IsActive != true || !(User.IsAdmin || User.IsGod))
        {
            throw new UnauthorizedAccessException("Administrator access is required.");
        }

        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        RemoteResponse Response = new();
        Response["Name"] = Connection.Name;
        Response["Provider"] = Connection.DbServerType.ToString();
        Response["CommandTimeout"] = Connection.CommandTimeoutSeconds;
        return Response;
    }
}
