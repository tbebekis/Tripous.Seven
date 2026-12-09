namespace TemplateWebApi;

/// <summary>
/// Adds API sessions and the shared Data Protection key ring.
/// </summary>
public class SessionSchemaVersion1 : SchemaVersionDef
{
    // ● overridables
    /// <summary>
    /// Registers authentication storage and indexes for account lookup and session cleanup.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        string UserTableName = DbConfig.SysAppUserTableName;
        DataTableDef.ValidateIdentifier(UserTableName);
        Version.Tables.Add(new SchemaItem { Name = "AppUserSession", SqlText = $@"
CREATE TABLE AppUserSession (
   Id @NVARCHAR(40) @NOT_NULL primary key,
   AppUserId @NVARCHAR(40) @NOT_NULL,
   CreatedAt @DATE_TIME @NOT_NULL,
   ExpiresAt @DATE_TIME @NOT_NULL,
   RevokedAt @DATE_TIME @NULL,
   RefreshTokenVersion @INT64 @NOT_NULL,
   CONSTRAINT FK_AppUserSession_AppUser
      FOREIGN KEY (AppUserId) REFERENCES {UserTableName} (Id)
)" });
        Version.Tables.Add(new SchemaItem { Name = "DataProtectionKey", SqlText = @"
CREATE TABLE DataProtectionKey (
   Id @NVARCHAR(40) @NOT_NULL primary key,
   FriendlyName @NVARCHAR(256) @NOT_NULL,
   Xml @NBLOB_TEXT @NOT_NULL
)" });

        Version.StatementsAfter.Add("CREATE INDEX IX_AppUserSession_AppUserId ON AppUserSession (AppUserId)");
        Version.StatementsAfter.Add("CREATE INDEX IX_AppUserSession_ExpiresAt ON AppUserSession (ExpiresAt)");
        Version.StatementsAfter.Add("CREATE INDEX IX_AppUserSession_RevokedAt ON AppUserSession (RevokedAt)");
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 1;
}
