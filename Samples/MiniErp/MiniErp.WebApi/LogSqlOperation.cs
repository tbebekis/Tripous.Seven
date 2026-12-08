namespace MiniErp.WebApi;

/// <summary>
/// Toggles SQL statement diagnostics on the API host.
/// </summary>
[RemoteOperation("App.ToggleLogSql")]
internal sealed class ToggleLogSqlOperation : RemoteOperation
{
    // ● private fields
    static readonly object fLock = new();

    // ● public
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        AppUser User = UserContext?.CurrentUser;
        if (User?.IsActive != true || !(User.IsAdmin || User.IsGod))
        {
            throw new UnauthorizedAccessException("Administrator access is required to change SQL logging.");
        }

        lock (fLock)
        {
            bool Enabled = !Db.Settings.LogSqlStatements;
            Db.Settings.LogSqlStatements = Enabled;
            RemoteResponse Result = new();
            Result["Enabled"] = Enabled;
            return Result;
        }
    }
}
