using RegBuilder.Lib;
using Xunit;

namespace RegBuilder.Tests;

/// <summary>
/// Tests the registration files emitted for the Seven registry.
/// </summary>
public sealed class RegistrySourceGeneratorTests
{
    /// <summary>
    /// Boolean annotations affect list filters while ordinary integers retain exact equality.
    /// </summary>
    [Fact]
    public void GeneratesLogicalDefaultsAndFilters()
    {
        const string Sql = """
            /*
            Module: Permission
            FilterFields: Enabled, Visible, Quantity
            */
            CREATE TABLE Permission (
                Id int PRIMARY KEY,
                Enabled @BOOL DEFAULT -1,
                Visible int DEFAULT 2, -- [Boolean]
                Quantity int DEFAULT 2
            );
            """;
        string Source = RegistrySourceGenerator.GenerateModules(Sql, "RegBuilder.Sample", 1);
        Assert.Contains("AddFilter(@\"Enabled\", FilterDataType: DataFieldType.Boolean)", Source);
        Assert.Contains("AddFilter(@\"Visible\", FilterDataType: DataFieldType.Boolean)", Source);
        Assert.Contains("AddFilter(@\"Quantity\", FilterDataType: DataFieldType.Integer)", Source);
        Assert.Contains("ColumnTypes[@\"Visible\"] = DataColumnType.Boolean", Source);
        Assert.Contains("SetDefaultValue(@\"true\")", Source);
        Assert.Contains("SetDefaultValue(@\"1\")", Source);
        Assert.Contains("SetDefaultValue(@\"2\")", Source);
    }

    /// <summary>
    /// Registers the same three code providers that the sample schema seeds.
    /// </summary>
    [Fact]
    public void GeneratesSampleCodeProviderRegistrations()
    {
        string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        string Source = RegistrySourceGenerator.GenerateCodeProviders(Sql, "RegBuilder.Sample", 1);

        Assert.Contains("public partial class RegistryVersion1", Source);
        Assert.Contains("AddOrUpdateCodeProvider(@\"Resource\")", Source);
        Assert.Contains("AddOrUpdateCodeProvider(@\"Reservation\")", Source);
        Assert.Contains("AddOrUpdateCodeProvider(@\"DRAFT-Reservation\")", Source);
        Assert.DoesNotContain("DRAFT-Resource", Source);
    }

    /// <summary>
    /// Generates reservation modules, typed fields, the detail relationship, snapshot and list filters.
    /// </summary>
    [Fact]
    public void GeneratesSampleModuleDescriptors()
    {
        string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        string Source = RegistrySourceGenerator.GenerateModules(Sql, "RegBuilder.Sample", 1);

        Assert.Contains("DataRegistry.AddModule(@\"ResourceCategory\",", Source);
        Assert.Contains("DataRegistry.AddModule(@\"Resource\",", Source);
        Assert.Contains("DataRegistry.AddModule(@\"Reservation\",", Source);
        Assert.DoesNotContain("DataRegistry.AddModule(@\"ReservationLine\",", Source);
        Assert.DoesNotContain("DataRegistry.AddModule(@\"SYS_APP_USER\",", Source);
        Assert.Contains("Module.CodeProvider = @\"DRAFT-Reservation\";", Source);
        Assert.Contains("Table.AddDetail(@\"ReservationLine\", @\"Id\", @\"ReservationId\")", Source);
        Assert.Contains("AddJoin(@\"ResourceId\", @\"Resource\", @\"Resource\", @\"Id\")", Source);
        Assert.Contains(".SetSnapshotOf(@\"Resource.Name\")", Source);
        Assert.Contains("AddField(@\"ResourceName\", DataFieldType.String, MaxLength: 96", Source);
        Assert.Contains("AddFilter(@\"ResourceCategory__Name\", FilterDataType: DataFieldType.String)", Source);
        Assert.Contains("ColumnTypes[@\"RequiresApproval\"] = DataColumnType.Boolean", Source);
        Assert.Contains("ColumnTypes[@\"IsActive\"] = DataColumnType.Boolean", Source);
        Assert.Contains("DisplayLabels[@\"SYS_APP_USER__UserName\"] = @\"Requested By User Name\"", Source);
        Assert.Contains("DisplayLabels[@\"SYS_APP_USER__FullName\"] = @\"Requested By Full Name\"", Source);
    }

    [Fact]
    public void GeneratesRowVersionForTheDeclaringModule()
    {
        const string Sql = """
            /*
            Module: CustomerEdit
            RowVersionFieldName: rowversion
            RequireRowVersionOnDelete: true
            Module: CustomerInquiry
            RequireRowVersionOnDelete: false
            */
            CREATE TABLE Customer (
                Id int PRIMARY KEY,
                RowVersion @NVARCHAR(36) @NOT_NULL -- [Hidden]
            );
            """;

        string Source = RegistrySourceGenerator.GenerateModules(Sql, "Demo", 1);
        const string Assignment = """Module.RowVersionFieldName = @"RowVersion";""";
        const string Policy = "Module.RequireRowVersionOnDelete = true;";
        Assert.Contains(Policy, Source);
        Assert.True(Source.IndexOf(Policy, StringComparison.Ordinal) < Source.IndexOf("CustomerInquiry", StringComparison.Ordinal));
        Assert.Equal(Source.IndexOf(Policy, StringComparison.Ordinal), Source.LastIndexOf(Policy, StringComparison.Ordinal));
        int AssignmentIndex = Source.IndexOf(Assignment, StringComparison.Ordinal);
        Assert.True(AssignmentIndex > Source.IndexOf("CustomerEdit", StringComparison.Ordinal));
        Assert.True(AssignmentIndex < Source.IndexOf("CustomerInquiry", StringComparison.Ordinal));
        Assert.Equal(AssignmentIndex, Source.LastIndexOf(Assignment, StringComparison.Ordinal));
    }

    /// <summary>
    /// Rejects unscoped, incomplete, duplicate and malformed delete policies.
    /// </summary>
    [Theory]
    [InlineData("RequireRowVersionOnDelete: true")]
    [InlineData("Module: Customer\nRequireRowVersionOnDelete: true")]
    [InlineData("Module: Customer\nRequireRowVersionOnDelete: maybe")]
    [InlineData("Module: Customer\nRequireRowVersionOnDelete: false\nRequireRowVersionOnDelete: false")]
    public void RejectsInvalidDeletePolicy(string Options)
    {
        string Sql = $@"/*
{Options}
*/
CREATE TABLE Customer (Id int PRIMARY KEY);";
        FormatException Error = Assert.Throws<FormatException>(() => RegistrySourceGenerator.GenerateModules(Sql, "Demo", 1));
        Assert.Contains("RequireRowVersionOnDelete", Error.Message);
    }

    [Fact]
    public void RejectsRowVersionMissingFromTopTable()
    {
        const string Sql = """
            /*
            Module: Customer
            RowVersionFieldName: RowVersion
            */
            CREATE TABLE Customer (Id int PRIMARY KEY);
            """;

        FormatException Error = Assert.Throws<FormatException>(() =>
            RegistrySourceGenerator.GenerateModules(Sql, "Demo", 1));
        Assert.Contains("was not found on top table 'Customer'", Error.Message);
    }

    /// <summary>
    /// Keeps a multi-digit numeric default intact when generating a field descriptor.
    /// </summary>
    [Fact]
    public void PreservesNumericDefaults()
    {
        const string Sql = @"
/* Module: Sample */
CREATE TABLE Sample (Id int PRIMARY KEY, Quantity @DECIMAL_(12,2) DEFAULT -12.50);";

        string Source = RegistrySourceGenerator.GenerateModules(Sql, "Demo", 1);
        Assert.Contains(".SetDefaultValue(@\"-12.50\")", Source);
    }

    /// <summary>
    /// Generates lookups for the category, the referenced system user table, and reservation states.
    /// </summary>
    [Fact]
    public void GeneratesSampleLookupRegistrations()
    {
        string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        string Lookups = RegistrySourceGenerator.GenerateLookups(Sql, "RegBuilder.Sample", 1);
        string Types = RegistrySourceGenerator.GenerateLookupSources(Sql, "RegBuilder.Sample", 1);

        Assert.Contains("AddOrUpdateLookup(@\"ResourceCategory\")", Lookups);
        Assert.Contains("Lookup.TableName = @\"SYS_APP_USER\";", Lookups);
        Assert.Contains("Lookup.DisplayField = @\"FullName\";", Lookups);
        Assert.Contains("Lookup.EnumTypeName = typeof(ReservationStatus).AssemblyQualifiedName;", Lookups);
        Assert.Contains("TypeStore.Register(typeof(ReservationStatus));", Types);
        Assert.Equal(1, Lookups.Split("AddOrUpdateLookup(@\"SYS_APP_USER\")", StringSplitOptions.None).Length - 1);
    }

    /// <summary>
    /// Returns the resource name and key through the locator used by the reservation line snapshot.
    /// </summary>
    [Fact]
    public void GeneratesResourceLocatorWithSnapshotSource()
    {
        string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        string Source = RegistrySourceGenerator.GenerateLocators(Sql, "RegBuilder.Sample", 1);

        Assert.Contains("AddOrUpdateLocator(@\"Resource\")", Source);
        Assert.Contains("select Id, Code, Name from Resource", Source);
        Assert.Contains("Locator.KeyField = @\"Id\";", Source);
        Assert.Contains("Locator.AddResultFields(@\"Id\", @\"Code\", @\"Name\");", Source);
        Assert.Contains("Locator.AddSearchFields(@\"Code\", @\"Name\");", Source);
    }

    /// <summary>
    /// Adds snapshot fields beyond the normal locator caption columns.
    /// </summary>
    [Fact]
    public void IncludesNonCaptionSnapshotFieldsInTheLocator()
    {
        const string Sql = @"
/* Module: Resource */
CREATE TABLE Resource (Id int PRIMARY KEY, Name @NVARCHAR(96), Location @NVARCHAR(96));
CREATE TABLE Line (
    Id int PRIMARY KEY,
    ResourceId int REFERENCES Resource(Id), -- Locator Equipment Form:Resource WebForm:WebResource
    ResourceLocation @NVARCHAR(96) -- Snapshot Resource.Location
);";

        string Source = RegistrySourceGenerator.GenerateLocators(Sql, "Demo", 1);
        Assert.Contains("Locator.WebForm = @\"WebResource\";", Source);
        Assert.Contains("Locator.AddResultFields(@\"Id\", @\"Name\", @\"Location\");", Source);
    }

    /// <summary>
    /// Registers an explicitly named lookup source class for runtime discovery.
    /// </summary>
    [Fact]
    public void GeneratesCustomLookupSources()
    {
        const string Sql = @"
/* Module: Sample */
CREATE TABLE Sample (Id int PRIMARY KEY, Choice int -- Lookup Choices ClassName:Demo.ChoiceSource
);";

        Assert.Contains("Lookup.ClassName = typeof(Demo.ChoiceSource).FullName;",
            RegistrySourceGenerator.GenerateLookups(Sql, "Demo", 1));
        Assert.Contains("TypeStore.Register(typeof(Demo.ChoiceSource));",
            RegistrySourceGenerator.GenerateLookupSources(Sql, "Demo", 1));
    }

    /// <summary>
    /// Produces the schema and all sample registry files with forms on top tables only.
    /// </summary>
    [Fact]
    public void GeneratesTheSampleArtifactSet()
    {
        string Sql = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        IReadOnlyDictionary<string, string> Files = SourceGenerator.Generate(Sql, "RegBuilder.Sample", 1);
        Assert.Equal(8, Files.Count);
        string Forms = Files["RegistryVersion1.Forms.cs"];
        Assert.Contains("Module: @\"ResourceCategory\"", Forms);
        Assert.Contains("Module: @\"Resource\"", Forms);
        Assert.Contains("Module: @\"Reservation\"", Forms);
        Assert.DoesNotContain("ReservationLine", Forms);
        Assert.DoesNotContain("SYS_APP_USER", Forms);
    }

    /// <summary>
    /// Rejects invalid level IDs and lists even when Enum.TryParse would return a declared value.
    /// </summary>
    [Theory]
    [InlineData("6")]
    [InlineData("16")]
    [InlineData("Admin, Admin")]
    [InlineData("None, God")]
    public void RejectsInvalidSecurityLevel(string Level)
    {
        string Sql = $@"
/*
Module: Resource
SecurityLevel: {Level}
*/
CREATE TABLE Resource (Id int PRIMARY KEY, Name @NVARCHAR(96));";
        Assert.Throws<FormatException>(() => RegistrySourceGenerator.GenerateForms(Sql, "Demo", 1));
    }

    /// <summary>
    /// Preserves custom desktop form and item page types and uses the form name for lookup navigation.
    /// </summary>
    [Fact]
    public void GeneratesCustomFormTargets()
    {
        const string Sql = @"
/*
Module: Resource
Form: Resources ResourceForm
ItemPage: ResourceItemPage
SecurityLevel: Admin
IsReadOnly
*/
CREATE TABLE Resource (Id int PRIMARY KEY, Name @NVARCHAR(96));
CREATE TABLE ReservationLine (Id int PRIMARY KEY, ResourceId int REFERENCES Resource(Id) -- Locator Resource
);";

        string Forms = RegistrySourceGenerator.GenerateForms(Sql, "Demo", 1);
        Assert.Contains("DesktopRegistry.AddForm(@\"Resources\"", Forms);
        Assert.Contains("ClassName: @\"ResourceForm\"", Forms);
        Assert.Contains("ItemClassName: @\"ResourceItemPage\", IsReadOnly: true", Forms);
        Assert.Contains("Locator.Form = @\"Resources\";", RegistrySourceGenerator.GenerateLocators(Sql, "Demo", 1));
    }

    /// <summary>
    /// Keeps the DDL intact and derives the module key from the declared type.
    /// </summary>
    [Theory]
    [InlineData("@NVARCHAR(40) @NOT_NULL @PRIMARY_KEY", "String", 40)]
    [InlineData("INTEGER @NOT_NULL @PRIMARY_KEY", "Integer", -1)]
    [InlineData("INTEGER @AUTO_INC @NOT_NULL @PRIMARY_KEY", "Integer", -1)]
    [InlineData("@INT64 @AUTO_INC @PRIMARY_KEY", "Int64", -1)]
    [InlineData("INTEGER @AUTO_INC PRIMARY KEY", "Integer", -1)]
    public void GeneratesTypedKeys(string Definition, string Type, int Length)
    {
        string Sql = $@"/*
Module: Customer
*/
CREATE TABLE Customer (Id {Definition});";
        Assert.Contains("Id " + Definition, SchemaSourceGenerator.Generate(Sql, "Demo", 1));
        string Source = RegistrySourceGenerator.GenerateModules(Sql, "Demo", 1);
        Assert.Contains($".AddId(@\"Id\", DataFieldType.{Type}, MaxLength: {Length}).SetNullable(false)", Source);
    }

    /// <summary>
    /// A modifier or a quoted token does not declare a primary key.
    /// </summary>
    [Theory]
    [InlineData("INTEGER @AUTO_INC")]
    [InlineData("INTEGER @PRIMARY_KEY_EXTRA")]
    [InlineData("VARCHAR(40) DEFAULT '@PRIMARY_KEY'")]
    [InlineData("VARCHAR(40) DEFAULT 'PRIMARY KEY'")]
    public void RequiresAnActualKeyConstraint(string Definition)
    {
        string Sql = $@"/*
Module: Customer
*/
CREATE TABLE Customer (Id {Definition});";
        var Error = Assert.Throws<FormatException>(() => RegistrySourceGenerator.GenerateModules(Sql, "Demo", 1));
        Assert.Contains("inline primary key", Error.Message);
    }

    /// <summary>
    /// The sample master, detail and reference descriptors must be independent of key spelling.
    /// </summary>
    [Fact]
    public void SampleRegistrationsAcceptEitherPrimaryKeySpelling()
    {
        string Literal = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Schema1.sql"));
        string Tokens = Literal.Replace("PRIMARY KEY", "@PRIMARY_KEY", StringComparison.Ordinal);
        Assert.NotEqual(Literal, Tokens);
        Assert.Equal(RegistrySourceGenerator.GenerateModules(Literal, "Demo", 1),
            RegistrySourceGenerator.GenerateModules(Tokens, "Demo", 1));
        Assert.Equal(RegistrySourceGenerator.GenerateLookups(Literal, "Demo", 1),
            RegistrySourceGenerator.GenerateLookups(Tokens, "Demo", 1));
        Assert.Equal(RegistrySourceGenerator.GenerateLocators(Literal, "Demo", 1),
            RegistrySourceGenerator.GenerateLocators(Tokens, "Demo", 1));
    }
}
