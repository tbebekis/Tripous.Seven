namespace MiniCrm.App;

/// <summary>
/// Resets MiniCrm account passwords and revokes their remote sessions.
/// </summary>
public sealed class CrmAppUsersForm : SysAppUsersForm
{
    // ● protected
    /// <summary>
    /// Resets the selected account password and revokes its sessions in one transaction.
    /// </summary>
    protected override void ResetAccountPassword(UserContext Context, string UserId, string Password)
    {
        DbConnectionInfo Connection = Db.GetConnectionInfo(ModuleDef.ConnectionName);
        AppUserAccounts Accounts = new(Connection);
        MiniCrm.Lib.WebApiUserSessions Sessions = new(Connection);
        Accounts.ResetPassword(Context, UserId, Password, Sessions.RevokeForUser);
    }
}
