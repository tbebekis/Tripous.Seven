using RegBuilder.Lib;
using Xunit;

namespace RegBuilder.Tests;

/// <summary>
/// Verifies the common schema parser used by the planned RegBuilder modes.
/// </summary>
public sealed class SchemaParserTests
{
    /// <summary>
    /// Resolves the sample application tables, the external user table and the reservation detail.
    /// </summary>
    [Fact]
    public void ReadsReservationSample()
    {
        string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        IReadOnlyList<SchemaTable> Tables = SchemaParser.Parse(Sql);

        Assert.Equal(new[] { "ResourceCategory", "Resource", "Reservation", "ReservationLine" },
            Tables.Where(Table => !Table.IsReference).Select(Table => Table.Name));
        Assert.Equal("SYS_APP_USER", Assert.Single(Tables, Table => Table.IsReference).Name);

        SchemaTable Reservation = Assert.Single(Tables, Table => Table.Name == "Reservation");
        Assert.Equal("Reservation", Assert.Single(Reservation.Modules));
        Assert.Contains("SYS_APP_USER", Reservation.ReferencedTables);

        SchemaTable Line = Assert.Single(Tables, Table => Table.Name == "ReservationLine");
        Assert.Empty(Line.Modules);
        Assert.Equal("Reservation", Line.MasterTableName);
        Assert.Contains("Resource", Line.ReferencedTables);
        Assert.Contains("SYS_APP_USER", Line.ReferencedTables);
        Assert.Equal("Resource.Name", Assert.Single(Line.Columns, Column => Column.Name == "ResourceName").SnapshotOf);
    }

    /// <summary>
    /// Supports a literal name and ignores SQL-looking text inside string literals and comments.
    /// </summary>
    [Fact]
    public void ReadsLiteralSqlWithQuotedTextAndComments()
    {
        const string Sql = @"
-- CREATE TABLE Ignored (Id int);
/*
Module: Default
*/
CREATE TABLE ""Sample"" (
    Id int PRIMARY KEY,
    Title @NVARCHAR(40) DEFAULT 'CREATE TABLE Ignore ();',
    Note @NVARCHAR(96) DEFAULT 'a''b;)', -- Memo; Group General
    CONSTRAINT CK_Sample CHECK (Id >= 0)
);";

        SchemaTable Table = Assert.Single(SchemaParser.Parse(Sql));
        Assert.Equal("Sample", Table.Name);
        Assert.Equal("Sample", Assert.Single(Table.Modules));
        Assert.Contains("DEFAULT 'a''b;)'", Table.Sql);
    }

    /// <summary>
    /// Accepts Table before Module as well as the preferred module-first header.
    /// </summary>
    [Fact]
    public void ReadsTableFirstHeader()
    {
        const string Sql = @"
/*
Table: Product
Module: Product
AppModule: Inventory
*/
CREATE TABLE {TableName} (Id int PRIMARY KEY);";

        SchemaTable Table = Assert.Single(SchemaParser.Parse(Sql));
        Assert.Equal("Product", Table.Name);
        Assert.Equal("Product", Assert.Single(Table.Modules));
        Assert.Contains("{TableName}", Table.Sql);
    }

    /// <summary>
    /// Rejects a snapshot if the source column is missing from its referenced table.
    /// </summary>
    [Fact]
    public void RejectsUnknownSnapshotField()
    {
        const string Sql = @"
CREATE TABLE Resource (Id int PRIMARY KEY, Name @NVARCHAR(96));
CREATE TABLE ReservationLine (
    Id int PRIMARY KEY,
    ResourceId int REFERENCES Resource(Id),
    ResourceName @NVARCHAR(96) -- Snapshot Resource.Title
);";

        FormatException Error = Assert.Throws<FormatException>(() => SchemaParser.Parse(Sql));
        Assert.Contains("Resource.Title", Error.Message);
    }

    /// <summary>
    /// Rejects missing names, missing targets and invalid master relationships.
    /// </summary>
    [Theory]
    [InlineData("CREATE TABLE {TableName} (Id int);", "table name")]
    [InlineData("/* Table: Other */ CREATE TABLE Product (Id int);", "table name")]
    [InlineData("CREATE TABLE A (Id int); CREATE TABLE a (Id int);", "Duplicate table")]
    [InlineData("CREATE TABLE A (Id int, ParentId int REFERENCES B(Id));", "Unknown foreign-key target")]
    [InlineData("CREATE TABLE A (Id int, ParentId int, -- Master\nNote int);", "single-column foreign key")]
    [InlineData("CREATE TABLE A (Id int, ParentId int REFERENCES A(Id), -- Master\nNote int);", "master cycle")]
    [InlineData("/* Table: A\nReference\nModule: A */ CREATE TABLE A (Id int);", "cannot declare a module")]
    public void RejectsInvalidTableDeclarations(string Sql, string Message)
    {
        FormatException Error = Assert.Throws<FormatException>(() => SchemaParser.Parse(Sql));
        Assert.Contains(Message, Error.Message);
    }
}
