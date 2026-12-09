using RegBuilder.Lib;
using Xunit;

namespace RegBuilder.Tests;

/// <summary>
/// Checks C# schema source generated from valid and invalid table dependency graphs.
/// </summary>
public sealed class SchemaSourceGeneratorTests
{
    /// <summary>
    /// Generates all sample tables while preserving references to the system user table.
    /// </summary>
    [Fact]
    public void GeneratesApplicationTablesFromReservationSample()
    {
        string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        string Source = SchemaSourceGenerator.Generate(Sql, "RegBuilder.Sample", 1);

        Assert.Contains("public partial class SchemaVersion1 : SchemaVersionDef", Source);
        Assert.Contains("public override int VersionNumber => 1;", Source);
        Assert.Contains("TableName = @\"ResourceCategory\";", Source);
        Assert.Contains("TableName = @\"Resource\";", Source);
        Assert.Contains("TableName = @\"Reservation\";", Source);
        Assert.Contains("TableName = @\"ReservationLine\";", Source);
        Assert.DoesNotContain("TableName = @\"SYS_APP_USER\";", Source);
        Assert.Contains("FOREIGN KEY (RequestedByUserId) REFERENCES SYS_APP_USER(Id)", Source);
        Assert.Contains("FOREIGN KEY (AssignedToUserId) REFERENCES SYS_APP_USER(Id)", Source);
        Assert.Contains("ResourceName @NVARCHAR(96) @NULL", Source);
        Assert.Contains("CONSTRAINT UQ_{TableName}_Code", Source);
        Assert.Contains("'Resource', 'Resource', 'RES-{{XXXXXX}}'", Source);
        Assert.DoesNotContain("DRAFT-Resource", Source);
        Assert.Contains("'Reservation', 'Reservation', 'RSV-{{YYYY}}-{{XXXXXX}}'", Source);
        Assert.Contains("'DRAFT-Reservation', 'DRAFT-Reservation', 'DRAFT-RSV-{{YYYY}}-{{XXXXXX}}'", Source);
    }

    /// <summary>
    /// Gives a module-level provider precedence and uses the field provider as a fallback for other modules.
    /// </summary>
    [Fact]
    public void UsesFieldCodeOnlyForModulesWithoutCodeMetadata()
    {
        const string Sql = @"
/*
Module: Product
AppModule: Resources
Code: PRD-{YYYY}-{XXXX} ProductSeries
Module: ProductReview
AppModule: Resources
*/
CREATE TABLE Product (
    Id int PRIMARY KEY,
    Code @NVARCHAR(40) @NOT_NULL -- Code ALT-XXXX SharedSeries
);";

        string Source = SchemaSourceGenerator.Generate(Sql, "Demo", 1);
        Assert.Contains("'ProductSeries', 'ProductSeries', 'PRD-{{YYYY}}-{{XXXX}}'", Source);
        Assert.Contains("'SharedSeries', 'SharedSeries', 'ALT-{{XXXX}}'", Source);

        string AllModulesHaveCode = Sql.Replace("Module: ProductReview\nAppModule: Resources",
            "Module: ProductReview\nAppModule: Resources\nCode: REV-XXXX", StringComparison.Ordinal);
        Assert.DoesNotContain("'SharedSeries', 'SharedSeries',", SchemaSourceGenerator.Generate(AllModulesHaveCode, "Demo", 1));
    }

    /// <summary>
    /// Rejects different patterns for a shared provider name.
    /// </summary>
    [Fact]
    public void RejectsConflictingNumberSeries()
    {
        const string Sql = @"
CREATE TABLE A (Id int, Code @NVARCHAR(40) -- Code A-XXXX Shared
);
CREATE TABLE B (Id int, Code @NVARCHAR(40) -- Code B-XXXX Shared
);";

        FormatException Error = Assert.Throws<FormatException>(() => SchemaSourceGenerator.Generate(Sql, "Demo", 1));
        Assert.Contains("conflicting patterns", Error.Message);
    }

    /// <summary>
    /// Places a parent before its dependent table even when the input is reversed.
    /// </summary>
    [Fact]
    public void OrdersForeignKeyDependencies()
    {
        const string Sql = @"
CREATE TABLE Child (Id int PRIMARY KEY, ParentId int REFERENCES Parent(Id));
CREATE TABLE Independent (Id int PRIMARY KEY);
CREATE TABLE Parent (Id int PRIMARY KEY, PreviousId int REFERENCES Parent(Id));";

        string Source = SchemaSourceGenerator.Generate(Sql, "Demo", 2);
        int Independent = Source.IndexOf("@\"Independent\"", StringComparison.Ordinal);
        int Parent = Source.IndexOf("@\"Parent\"", StringComparison.Ordinal);
        int Child = Source.IndexOf("@\"Child\"", StringComparison.Ordinal);

        Assert.True(Independent >= 0 && Independent < Parent && Parent < Child);
    }

    /// <summary>
    /// Escapes SQL quotes and braces while retaining the table-name placeholder.
    /// </summary>
    [Fact]
    public void EscapesSqlForAnInterpolatedVerbatimString()
    {
        const string Sql = @"
/* Table: Sample */
CREATE TABLE {tablename} (Id int PRIMARY KEY, Note @NVARCHAR(96) DEFAULT '{""x"":1}');";

        string Source = SchemaSourceGenerator.Generate(Sql, "Demo", 1);

        Assert.Contains("CREATE TABLE {TableName}", Source);
        Assert.Contains("'{{\"\"x\"\":1}}'", Source);
    }

    /// <summary>
    /// Rejects mutually dependent tables whose creation order cannot be determined.
    /// </summary>
    [Fact]
    public void RejectsForeignKeyCycles()
    {
        const string Sql = @"
CREATE TABLE First (Id int PRIMARY KEY, SecondId int REFERENCES Second(Id));
CREATE TABLE Second (Id int PRIMARY KEY, FirstId int REFERENCES First(Id));";

        FormatException Error = Assert.Throws<FormatException>(() => SchemaSourceGenerator.Generate(Sql, "Demo", 1));

        Assert.Contains("cycle", Error.Message);
    }
}
