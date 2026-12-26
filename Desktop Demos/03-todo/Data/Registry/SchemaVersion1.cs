namespace ToDo.Data;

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
        // ● Standard system log table used by the Tripous logging infrastructure.
        // ● Standard system user table.
        // ● The sample does not enable login yet, but later samples use the same shape.
        // ● TodoStatus is a normal table and also the source table of a LookupDef.
        // ● A table-backed lookup is more flexible than an enum because users may edit rows through a normal DataForm.
        // ● @BOOL is provider-specific integer boolean SQL. Tripous writes 0/1 and reads any nonzero value as true.
        string SqlText = @"
CREATE TABLE TodoStatus (
   Id integer @NOT_NULL primary key,
   Name @NVARCHAR(64) @NOT_NULL,
   DisplayOrder integer @NOT_NULL,
   IsDone @BOOL @NOT_NULL
)
";
        Version.Tables.Add(new SchemaItem { Name = "TodoStatus", SqlText = SqlText });

        // ● SYS_CONFIG stores values edited by ConfigDialog.
        // ● This sample keeps the table minimal but compatible with SysConfigModule.
        // ● TodoTask is the master table of this sample.
        // ● TodoStatusId is a foreign key and is described in RegistryVersion1 as a lookup field.
        SqlText = @"
CREATE TABLE TodoTask (
   Id @NVARCHAR(40) @NOT_NULL primary key,
   Title @NVARCHAR(128) @NOT_NULL,
   Description @NVARCHAR(4000),
   TodoStatusId integer @NOT_NULL,
   DueDate @DATE @NULL,
   CompletedAt @DATE_TIME @NULL,
   Priority integer @NOT_NULL,
   CreatedAt @DATE_TIME @NOT_NULL,
   UpdatedAt @DATE_TIME @NOT_NULL,
   FOREIGN KEY (TodoStatusId) REFERENCES TodoStatus(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = "TodoTask", SqlText = SqlText });

        // ● AddStatementAfter() runs after the tables are created.
        // ● This is a good place for seed rows, such as the fixed status rows used by the lookup.
        Version.StatementsAfter.Add("insert into TodoStatus (Id, Name, DisplayOrder, IsDone) values (1, 'Open', 10, 0)");
        Version.StatementsAfter.Add("insert into TodoStatus (Id, Name, DisplayOrder, IsDone) values (2, 'In Progress', 20, 0)");
        Version.StatementsAfter.Add("insert into TodoStatus (Id, Name, DisplayOrder, IsDone) values (3, 'Waiting', 30, 0)");
        Version.StatementsAfter.Add("insert into TodoStatus (Id, Name, DisplayOrder, IsDone) values (4, 'Done', 40, 1)");
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 1;
}
