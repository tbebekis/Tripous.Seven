using Samples.SharedLib;

namespace MiniCrm.Lib;

/// <summary>
/// Defines database schema version 1.
/// </summary>
public partial class SchemaVersion1 : SchemaVersionDef
{
    // ● private
    /// <summary>
    /// Registers the Customer table in the initial CRM schema.
    /// </summary>
    void RegisterTable_Customer(SchemaVersion Version)
    {
        string SqlText = @"
CREATE TABLE Customer (
   Id @NVARCHAR(40) @NOT_NULL primary key,
   Code @NVARCHAR(40) @NOT_NULL,
   Name @NVARCHAR(128) @NOT_NULL,
   Email @NVARCHAR(96) @NULL,
   Phone @NVARCHAR(40) @NULL,
   Website @NVARCHAR(128) @NULL,
   City @NVARCHAR(96) @NULL,
   IsActive @BOOL default 1 @NOT_NULL,
   CreatedAt @DATE_TIME @NOT_NULL,
   UpdatedAt @DATE_TIME @NOT_NULL,
   Notes @NBLOB_TEXT @NULL,
   CONSTRAINT UQ_Customer_Code UNIQUE (Code),
   CONSTRAINT UQ_Customer_Name UNIQUE (Name)
)";
        Version.Tables.Add(new SchemaItem { Name = "Customer", SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Contact table in the initial CRM schema.
    /// </summary>
    void RegisterTable_Contact(SchemaVersion Version)
    {
        string SqlText = @"
CREATE TABLE Contact (
   Id @NVARCHAR(40) @NOT_NULL primary key,
   CustomerId @NVARCHAR(40) @NOT_NULL,
   FirstName @NVARCHAR(64) @NOT_NULL,
   LastName @NVARCHAR(64) @NOT_NULL,
   JobTitle @NVARCHAR(96) @NULL,
   Email @NVARCHAR(96) @NULL,
   Phone @NVARCHAR(40) @NULL,
   IsPrimaryContact @BOOL default 0 @NOT_NULL,
   Notes @NBLOB_TEXT @NULL,
   FOREIGN KEY (CustomerId) REFERENCES Customer(Id)
)";
        Version.Tables.Add(new SchemaItem { Name = "Contact", SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ActivityType table in the initial CRM schema.
    /// </summary>
    void RegisterTable_ActivityType(SchemaVersion Version)
    {
        string SqlText = @"
CREATE TABLE ActivityType (
   Id integer @NOT_NULL primary key,
   Name @NVARCHAR(64) @NOT_NULL,
   DisplayOrder integer @NOT_NULL
)";
        Version.Tables.Add(new SchemaItem { Name = "ActivityType", SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Activity table in the initial CRM schema.
    /// </summary>
    void RegisterTable_Activity(SchemaVersion Version)
    {
        string SqlText = @"
CREATE TABLE Activity (
   Id @NVARCHAR(40) @NOT_NULL primary key,
   CustomerId @NVARCHAR(40) @NOT_NULL,
   ContactId @NVARCHAR(40) @NULL,
   ActivityDate @DATE_TIME @NOT_NULL,
   ActivityTypeId integer @NOT_NULL,
   Subject @NVARCHAR(128) @NOT_NULL,
   Description @NVARCHAR(4000) @NULL,
   IsClosed @BOOL default 0 @NOT_NULL,
   FOREIGN KEY (CustomerId) REFERENCES Customer(Id),
   FOREIGN KEY (ContactId) REFERENCES Contact(Id),
   FOREIGN KEY (ActivityTypeId) REFERENCES ActivityType(Id)
)";
        Version.Tables.Add(new SchemaItem { Name = "Activity", SqlText = SqlText });
    }

    // ● overridables
    /// <summary>
    /// Registers reference tables before the CRM tables that depend on them.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        RegisterTable_Customer(Version);
        RegisterTable_Contact(Version);
        RegisterTable_ActivityType(Version);
        RegisterTable_Activity(Version);
        SessionSchema.RegisterSessionTables(Version);
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 1;
}
