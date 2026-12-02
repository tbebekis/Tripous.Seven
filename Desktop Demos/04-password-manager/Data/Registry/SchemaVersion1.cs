namespace PasswordManager.Data;

/// <summary>
/// Defines database schema version 1.
/// </summary>
public partial class SchemaVersion1 : SchemaVersionDef
{
    // ● protected
    /// <summary>
    /// Registers schema version 1 tables and seed statements.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        string SqlText = @"
CREATE TABLE Category (
   Id integer @NOT_NULL primary key,
   Name @NVARCHAR(64) @NOT_NULL,
   DisplayOrder integer @NOT_NULL,
   CONSTRAINT UQ_Category_Name UNIQUE (Name)
)
";
        Version.Tables.Add(new SchemaItem { Name = "Category", SqlText = SqlText });

        SqlText = @"
CREATE TABLE Credential (
   Id @NVARCHAR(40) @NOT_NULL primary key,
   CategoryId integer @NOT_NULL,
   Title @NVARCHAR(128) @NOT_NULL,
   UserName @NVARCHAR(128) @NULL,
   Url @NVARCHAR(512) @NULL,
   Password @NBLOB_TEXT @NULL,
   Notes @NBLOB_TEXT @NULL,
   CreatedAt @DATE_TIME @NOT_NULL,
   UpdatedAt @DATE_TIME @NOT_NULL,
   FOREIGN KEY (CategoryId) REFERENCES Category(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = "Credential", SqlText = SqlText });

        Version.StatementsAfter.Add("insert into Category (Id, Name, DisplayOrder) values (1, 'Personal', 10)");
        Version.StatementsAfter.Add("insert into Category (Id, Name, DisplayOrder) values (2, 'Work', 20)");
        Version.StatementsAfter.Add("insert into Category (Id, Name, DisplayOrder) values (3, 'Finance', 30)");
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 1;
}
