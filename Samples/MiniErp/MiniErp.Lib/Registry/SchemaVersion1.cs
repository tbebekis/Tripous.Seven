namespace MiniErp.Lib;

/// <summary>
/// Defines the initial MiniErp database schema.
/// </summary>
public partial class SchemaVersion1 : SchemaVersionDef
{
    // ● private
    /// <summary>
    /// Registers the country table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Country(SchemaVersion Version)
    {
        string SqlText = @"
CREATE TABLE Country (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,
    Iso2 @NVARCHAR(2) @NOT_NULL,
    Iso3 @NVARCHAR(3) @NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    CONSTRAINT UQ_Country_Name UNIQUE (Name),
    CONSTRAINT UQ_Country_Code UNIQUE (Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = "Country", SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Currency table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Currency(SchemaVersion Version)
    {
        string TableName = "Currency";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    Symbol @NVARCHAR(8) @NOT_NULL,
    Decimals int default 2 @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the CustomerCategory table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_CustomerCategory(SchemaVersion Version)
    {
        string TableName = "CustomerCategory";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Name @NVARCHAR(96) @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the TaxProductGroup table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_TaxProductGroup(SchemaVersion Version)
    {
        string TableName = "TaxProductGroup";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,              -- -- Primary identifier

    Code @NVARCHAR(40) @NOT_NULL,                        -- -- Stable business code
    Name @NVARCHAR(96) @NOT_NULL,                        -- -- Display title

    IsActive @BOOL default 1 @NOT_NULL,                  -- -- Indicates whether the group may be assigned

    Remarks @NBLOB_TEXT @NULL,                           -- LargeMemo; -- Internal notes

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Category table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Category(SchemaVersion Version)
    {
        string TableName = "Category";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    ParentId @NVARCHAR(40) @NULL,                   -- Lookup       -- parent category

    Code @NVARCHAR(40) @NOT_NULL,                   -- business code
    Name @NVARCHAR(96) @NOT_NULL,                   -- display title

    LevelNo integer default 0 @NOT_NULL,            -- optional hierarchy level

    SortNo integer default 0 @NOT_NULL,             -- display order

    TaxProductGroupId @NVARCHAR(40) @NULL,          -- Lookup -- Default tax classification inherited by products in this category
    RevenueAccount @NVARCHAR(40) @NULL,             -- optional accounting account
    ExpenseAccount @NVARCHAR(40) @NULL,             -- optional accounting account

    IsSystem @BOOL default 0 @NOT_NULL,             -- protected/system category
    IsActive @BOOL default 1 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,                      -- ui display color
    IconName @NVARCHAR(96) @NULL,                   -- ui icon

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (ParentId) REFERENCES Category(Id),
    FOREIGN KEY (TaxProductGroupId) REFERENCES TaxProductGroup(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the UnitOfMeasure table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_UnitOfMeasure(SchemaVersion Version)
    {
        string TableName = "UnitOfMeasure";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Product table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Product(SchemaVersion Version)
    {
        string TableName = "Product";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,                           -- Code XXXXXX -- business code
    Name @NVARCHAR(96) @NOT_NULL,                           -- display title

    ProductTypeId integer @NOT_NULL,                        -- Enum         -- Goods, Service, RawMaterial

    CategoryId @NVARCHAR(40) @NULL,                         -- Lookup
    TaxProductGroupId @NVARCHAR(40) @NULL,                  -- Lookup -- Product tax classification used by tax determination

    PrimaryUnitOfMeasureId @NVARCHAR(40) @NOT_NULL,         -- Lookup       -- inventory/base unit

    Barcode @NVARCHAR(64) @NULL,

    Weight @DECIMAL @NULL,
    Volume @DECIMAL @NULL,

    IsActive @BOOL default 1 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,
    IconName @NVARCHAR(96) @NULL,

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (CategoryId) REFERENCES Category(Id),
    FOREIGN KEY (TaxProductGroupId) REFERENCES TaxProductGroup(Id),
    FOREIGN KEY (PrimaryUnitOfMeasureId) REFERENCES UnitOfMeasure(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ProductCategory table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductCategory(SchemaVersion Version)
    {
        string TableName = "ProductCategory";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    ProductId @NVARCHAR(40) @NOT_NULL,                      -- Master
    CategoryId @NVARCHAR(40) @NOT_NULL,                     -- Lookup

    IsActive @BOOL default 1 @NOT_NULL,

    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (CategoryId) REFERENCES Category(Id),

    CONSTRAINT UQ_{TableName}_Product_Category UNIQUE (ProductId, CategoryId)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ProductUnitOfMeasure table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductUnitOfMeasure(SchemaVersion Version)
    {
        string TableName = "ProductUnitOfMeasure";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    ProductId @NVARCHAR(40) @NOT_NULL,                  -- Master
    UnitId @NVARCHAR(40) @NOT_NULL,                     -- Lookup

    Ratio @DECIMAL @NOT_NULL,                           -- ratio to primary unit

    Barcode @NVARCHAR(64) @NULL,

    IsSalesDefault @BOOL default 0 @NOT_NULL,
    IsPurchaseDefault @BOOL default 0 @NOT_NULL,

    IsActive @BOOL default 1 @NOT_NULL,

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Product_Unit UNIQUE (ProductId, UnitId),

    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (UnitId) REFERENCES UnitOfMeasure(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ProductBarcode table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductBarcode(SchemaVersion Version)
    {
        string TableName = "ProductBarcode";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    ProductId           @NVARCHAR(40) @NOT_NULL, -- Master

    Barcode             @NVARCHAR(512) @NOT_NULL,
    Name                @NVARCHAR(96) @NULL,

    IsDefault           @BOOL default 0 @NOT_NULL,
    IsActive            @BOOL default 1 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,       -- LargeMemo

    FOREIGN KEY (ProductId) REFERENCES Product(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the TaxOffice table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_TaxOffice(SchemaVersion Version)
    {
        string TableName = "TaxOffice";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the TaxBusinessGroup table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_TaxBusinessGroup(SchemaVersion Version)
    {
        string TableName = "TaxBusinessGroup";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,              -- -- Primary identifier

    Code @NVARCHAR(40) @NOT_NULL,                        -- -- Stable business code
    Name @NVARCHAR(96) @NOT_NULL,                        -- -- Display title

    IsActive @BOOL default 1 @NOT_NULL,                  -- -- Indicates whether the group may be assigned

    Remarks @NBLOB_TEXT @NULL,                           -- LargeMemo; -- Internal notes

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the PersonRoleType table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PersonRoleType(SchemaVersion Version)
    {
        string TableName = "PersonRoleType";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,

    Color @NVARCHAR(32) @NULL,
    IconName @NVARCHAR(96) @NULL,

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ContactType table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ContactType(SchemaVersion Version)
    {
        string TableName = "ContactType";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    Name                @NVARCHAR(96) @NOT_NULL,
    IsActive            @BOOL default 1 @NOT_NULL
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Person table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Person(SchemaVersion Version)
    {
        string TableName = "Person";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,

    Name @NVARCHAR(96) @NOT_NULL,
    Title @NVARCHAR(160) @NULL,

    TaxNumber @NVARCHAR(32) @NULL,                  -- Group Tax
    TaxOfficeId @NVARCHAR(40) @NULL,                -- Lookup; Group Tax
    TaxBusinessGroupId @NVARCHAR(40) @NULL,         -- Lookup; Group Tax -- Default business party classification used by tax determination

    CountryId @NVARCHAR(40) @NULL,                  -- Lookup; Group Preferences
    CurrencyId @NVARCHAR(40) @NULL,                 -- Lookup; Group Preferences
    LanguageId @NVARCHAR(40) @NULL,                 -- Lookup; Group Preferences -- preferred language

    AddressLine1 @NVARCHAR(160) @NULL,              -- Group Address
    AddressLine2 @NVARCHAR(160) @NULL,              -- Group Address
    City @NVARCHAR(96) @NULL,                       -- Group Address
    PostalCode @NVARCHAR(16) @NULL,                 -- Group Address

    Phone @NVARCHAR(32) @NULL,                      -- Group Address
    Mobile @NVARCHAR(32) @NULL,                     -- Group Address
    Email @NVARCHAR(96) @NULL,                      -- Group Address
    Website @NVARCHAR(96) @NULL,                    -- Group Address

    ContactPerson @NVARCHAR(96) @NULL,              -- Group Address

    Notes @NBLOB_TEXT @NULL,                        -- LargeMemo; Group Notes

    IsCompany @BOOL default 1 @NOT_NULL,
    IsActive @BOOL default 1 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,                      -- Group Appearance
    IconName @NVARCHAR(96) @NULL,                   -- Group Appearance

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (TaxOfficeId) REFERENCES TaxOffice(Id),
    FOREIGN KEY (TaxBusinessGroupId) REFERENCES TaxBusinessGroup(Id),
    FOREIGN KEY (CountryId) REFERENCES Country(Id),
    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id),
    FOREIGN KEY (LanguageId) REFERENCES {DbConfig.SysLangTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the PersonRole table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PersonRole(SchemaVersion Version)
    {
        string TableName = "PersonRole";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    PersonId @NVARCHAR(40) @NOT_NULL,           -- Master
    RoleTypeId @NVARCHAR(40) @NOT_NULL,         -- Lookup

    Remarks @NBLOB_TEXT @NULL,

    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (RoleTypeId) REFERENCES PersonRoleType(Id),

    CONSTRAINT UQ_{TableName}_Person_Role UNIQUE (PersonId, RoleTypeId)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the PersonContact table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PersonContact(SchemaVersion Version)
    {
        string TableName = "PersonContact";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    PersonId            @NVARCHAR(40) @NOT_NULL,                -- Master
    ContactTypeId       @NVARCHAR(40) @NOT_NULL,                -- Lookup

    Name                @NVARCHAR(96) @NOT_NULL,
    JobTitle            @NVARCHAR(96) @NULL,

    Phone               @NVARCHAR(40) @NULL,
    Mobile              @NVARCHAR(40) @NULL,
    Email               @NVARCHAR(96) @NULL,

    IsDefault           @BOOL default 0 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,                      -- LargeMemo


    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (ContactTypeId) REFERENCES ContactType(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Provides the initial role and contact types from TinyERP.
    /// </summary>
    static void RegisterInitialTypes(SchemaVersion Version)
    {
        Version.StatementsAfter.Add(@"insert into PersonRoleType (Id, Code, Name, Color, IconName)
values ('d5db7266-37e2-41c6-841b-21e416d2d640', 'CUS', 'Customer', '#2563EB', 'UserRound')");
        Version.StatementsAfter.Add(@"insert into PersonRoleType (Id, Code, Name, Color, IconName)
values ('bd07b0c5-ccf3-4b71-8ee0-4dd67a1fa5f9', 'SUP', 'Supplier', '#16A34A', 'Truck')");
        Version.StatementsAfter.Add(@"insert into PersonRoleType (Id, Code, Name, Color, IconName)
values ('7fa7d45c-8b04-432d-8d82-253161fc42c8', 'CAR', 'Carrier', '#F59E0B', 'PackageCheck')");
        Version.StatementsAfter.Add(@"insert into PersonRoleType (Id, Code, Name, Color, IconName)
values ('f0ed43b4-2bab-422b-9270-672922825314', 'EMP', 'Employee', '#0EA5E9', 'UserRoundCheck')");
        Version.StatementsAfter.Add(@"insert into PersonRoleType (Id, Code, Name, Color, IconName)
values ('f5e560a0-e442-4135-af13-608ef93e8896', 'MGR', 'Manager', '#7C3AED', 'UserRoundCog')");
        Version.StatementsAfter.Add(@"insert into ContactType (Id, Name, IsActive)
values ('7d6681fc-0a07-465d-8532-be8d5402b549', 'Sales', 1)");
        Version.StatementsAfter.Add(@"insert into ContactType (Id, Name, IsActive)
values ('4538603f-979d-445a-95bc-037ca4c7c767', 'Accounting', 1)");
        Version.StatementsAfter.Add(@"insert into ContactType (Id, Name, IsActive)
values ('be1d9202-d8a4-4762-8949-5a875a517186', 'Technical', 1)");
        Version.StatementsAfter.Add(@"insert into ContactType (Id, Name, IsActive)
values ('a25dcdde-a1d7-4d99-87d8-a8ebbe680007', 'Logistics', 1)");
    }
    /// <summary>
    /// Registers the Bank table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Bank(SchemaVersion Version)
    {
        string TableName = "Bank";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the PersonAddress table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PersonAddress(SchemaVersion Version)
    {
        string TableName = "PersonAddress";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    PersonId            @NVARCHAR(40) @NOT_NULL,                -- Master
    AddressTypeId       int @NOT_NULL,                          -- Enum AddressType
    Code                @NVARCHAR(40) @NULL,                    -- Code ADR-XXXXXX

    Name                @NVARCHAR(96) @NULL,
    CountryId           @NVARCHAR(40) @NULL,                    -- Lookup
    Region              @NVARCHAR(96) @NULL,
    City                @NVARCHAR(96) @NULL,
    PostalCode          @NVARCHAR(40) @NULL,

    AddressLine1        @NVARCHAR(96) @NULL,
    AddressLine2        @NVARCHAR(96) @NULL,

    IsDefault           @BOOL default 0 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,                      -- LargeMemo

    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (CountryId) REFERENCES Country(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the PersonBankAccount table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PersonBankAccount(SchemaVersion Version)
    {
        string TableName = "PersonBankAccount";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    PersonId            @NVARCHAR(40) @NOT_NULL,                -- Master

    BankId              @NVARCHAR(40) @NOT_NULL,                -- Lookup
    Name                @NVARCHAR(96) @NOT_NULL,

    Iban                @NVARCHAR(40) @NULL,
    SwiftCode           @NVARCHAR(40) @NULL,

    IsDefault           @BOOL default 0 @NOT_NULL,
    IsActive            @BOOL default 1 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,                      -- LargeMemo

    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (BankId) REFERENCES Bank(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the ProductGroup table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductGroup(SchemaVersion Version)
    {
        string TableName = "ProductGroup";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL, -- business code
    Name @NVARCHAR(96) @NOT_NULL, -- display title

    IsSystem @BOOL default 0 @NOT_NULL, -- protected/system group
    IsActive @BOOL default 1 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,     -- ui display color
    IconName @NVARCHAR(96) @NULL,  -- ui icon

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ProductGroups table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductGroups(SchemaVersion Version)
    {
        string TableName = "ProductGroups";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    ProductId @NVARCHAR(40) @NOT_NULL,  -- Master
    GroupId @NVARCHAR(40) @NOT_NULL,    -- Lookup

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Product_Group UNIQUE (ProductId, GroupId),

    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (GroupId) REFERENCES ProductGroup(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ProductSupplier table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductSupplier(SchemaVersion Version)
    {
        string TableName = "ProductSupplier";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    ProductId           @NVARCHAR(40) @NOT_NULL, -- Master

    SupplierId          @NVARCHAR(40) @NOT_NULL, -- Locator Supplier
    SupplierCode        @NVARCHAR(96) @NULL,     -- TitleKey Supplier Product Code

    LeadDays            int @NULL,
    LastCost            @DECIMAL_(18, 4) @NULL,

    IsDefault           @BOOL default 0 @NOT_NULL,
    IsActive            @BOOL default 1 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,       -- LargeMemo


    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (SupplierId) REFERENCES Person(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the Company table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Company(SchemaVersion Version)
    {
        string TableName = "Company";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,           -- Code XXXXXX
    Name @NVARCHAR(96) @NOT_NULL,
    Title @NVARCHAR(160) @NULL,
    TaxNumber @NVARCHAR(32) @NOT_NULL,
    TaxOfficeId @NVARCHAR(40) @NULL,        -- Lookup
    CountryId @NVARCHAR(40) @NULL,      -- Lookup
    CurrencyId @NVARCHAR(40) @NULL,     -- Lookup
    AddressLine1 @NVARCHAR(160) @NULL,
    AddressLine2 @NVARCHAR(160) @NULL,
    City @NVARCHAR(96) @NULL,
    PostalCode @NVARCHAR(16) @NULL,
    Phone @NVARCHAR(32) @NULL,
    Email @NVARCHAR(96) @NULL,
    Website @NVARCHAR(96) @NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (TaxOfficeId) REFERENCES TaxOffice(Id),
    FOREIGN KEY (CountryId) REFERENCES Country(Id),
    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the CompanyBranch table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_CompanyBranch(SchemaVersion Version)
    {
        string TableName = "CompanyBranch";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    CompanyId @NVARCHAR(40) @NOT_NULL,          -- Master
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    AddressLine1 @NVARCHAR(160) @NULL,
    AddressLine2 @NVARCHAR(160) @NULL,
    City @NVARCHAR(96) @NULL,
    PostalCode @NVARCHAR(16) @NULL,
    CountryId @NVARCHAR(40) @NOT_NULL,          -- Lookup
    Phone @NVARCHAR(32) @NULL,
    Email @NVARCHAR(96) @NULL,
    IsPrimary int default 0 @NOT_NULL,
    IsActive int default 1 @NOT_NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (CompanyId) REFERENCES Company(Id),
    FOREIGN KEY (CountryId) REFERENCES Country(Id),
    CONSTRAINT UQ_{TableName}_CompanyId_Code UNIQUE (CompanyId, Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the CompanyBankAccount table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_CompanyBankAccount(SchemaVersion Version)
    {
        string TableName = "CompanyBankAccount";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    CompanyId @NVARCHAR(40) @NOT_NULL,              -- Master
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    BankName @NVARCHAR(96) @NOT_NULL,
    Iban @NVARCHAR(40) @NOT_NULL,
    SwiftBic @NVARCHAR(16) @NULL,
    CurrencyId @NVARCHAR(40) @NOT_NULL,             -- Lookup
    IsDefault int default 0 @NOT_NULL,
    IsActive int default 1 @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    FOREIGN KEY (CompanyId) REFERENCES Company(Id),
    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id),
    CONSTRAINT UQ_{TableName}_CompanyId_Code UNIQUE (CompanyId, Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Warehouse table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Warehouse(SchemaVersion Version)
    {
        string TableName = "Warehouse";
        string SqlText = $@"
CREATE TABLE {TableName} (
                             Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,                       -- Code WH-XXXXXX -- business code
    Name @NVARCHAR(96) @NOT_NULL,                       -- display title

    CompanyId @NVARCHAR(40) @NOT_NULL,                  -- Lookup -- owner company
    BranchId @NVARCHAR(40) @NULL,                       -- Lookup -- optional company branch

    WarehouseTypeId integer default 0 @NOT_NULL,        -- Enum -- Main, Store, Transit, Production, Scrap, Virtual

    AddressLine1 @NVARCHAR(160) @NULL,                  -- Group Address
    AddressLine2 @NVARCHAR(160) @NULL,                  -- Group Address
    City @NVARCHAR(96) @NULL,                           -- Group Address
    PostalCode @NVARCHAR(16) @NULL,                     -- Group Address
    CountryId @NVARCHAR(40) @NULL,                      -- Lookup; Group Address

    Phone @NVARCHAR(32) @NULL,                          -- Group Address
    Email @NVARCHAR(96) @NULL,                          -- Group Address

    ResponsiblePersonId @NVARCHAR(40) @NULL,            -- Locator Employee; Group Settings -- person responsible for warehouse

    IsActive @BOOL default 1 @NOT_NULL,                 -- Group Settings
    IsVirtual @BOOL default 0 @NOT_NULL,                -- Group Settings -- logical/non-physical warehouse
    AllowNegativeStock @BOOL default 0 @NOT_NULL,       -- Group Settings -- allow stock below zero
    AffectsAvailability @BOOL default 1 @NOT_NULL,      -- Group Settings -- participates in available stock

    Color @NVARCHAR(32) @NULL,                          -- Group Appearance -- ui display color
    IconName @NVARCHAR(96) @NULL,                       -- Group Appearance -- ui icon

    Remarks @NBLOB_TEXT @NULL,                          -- LargeMemo; Group Notes

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (CompanyId) REFERENCES Company(Id),
    FOREIGN KEY (BranchId) REFERENCES CompanyBranch(Id),
    FOREIGN KEY (CountryId) REFERENCES Country(Id),
    FOREIGN KEY (ResponsiblePersonId) REFERENCES Person(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the WarehouseLocation table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_WarehouseLocation(SchemaVersion Version)
    {
        string TableName = "WarehouseLocation";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    WarehouseId         @NVARCHAR(40) @NOT_NULL, -- Master

    Code                @NVARCHAR(40) @NOT_NULL, -- Code LOC-XXXXXX
    Name                @NVARCHAR(96) @NOT_NULL,

    Zone                @NVARCHAR(40) @NULL,
    Aisle               @NVARCHAR(40) @NULL,
    Rack                @NVARCHAR(40) @NULL,
    Shelf               @NVARCHAR(40) @NULL,
    Bin                 @NVARCHAR(40) @NULL,

    IsActive            @BOOL default 1 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,       -- LargeMemo


    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ProductWarehouse table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductWarehouse(SchemaVersion Version)
    {
        string TableName = "ProductWarehouse";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    ProductId           @NVARCHAR(40) @NOT_NULL, -- Master

    WarehouseId         @NVARCHAR(40) @NOT_NULL, -- Lookup

    MinStock            @DECIMAL_(18, 4) @NULL,
    MaxStock            @DECIMAL_(18, 4) @NULL,
    ReorderPoint        @DECIMAL_(18, 4) @NULL,

    IsDefault           @BOOL default 0 @NOT_NULL,
    IsActive            @BOOL default 1 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,       -- LargeMemo


    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the ProductAttributeGroup table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductAttributeGroup(SchemaVersion Version)
    {
        string TableName = "ProductAttributeGroup";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Name @NVARCHAR(96) @NOT_NULL,

    DisplayOrder int default 0 @NOT_NULL,

    IsActive @BOOL default 1 @NOT_NULL,

    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the ProductAttribute table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductAttribute(SchemaVersion Version)
    {
        string TableName = "ProductAttribute";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    ProductId @NVARCHAR(40) @NOT_NULL,              -- Master
    ProductAttributeGroupId @NVARCHAR(40) @NULL,    -- Lookup

    Name @NVARCHAR(96) @NOT_NULL,
    TypeId int @NOT_NULL,                           -- Enum ProductAttributeType -- Text, Integer, Decimal, Option
    TextValue @NVARCHAR(512) @NOT_NULL,

    UnitOfMeasure @NVARCHAR(30) @NULL,

    DisplayOrder int default 0 @NOT_NULL,
    IsSpec @BOOL default 1 @NOT_NULL,
    IsFilter @BOOL default 0 @NOT_NULL,
    IsActive @BOOL default 1 @NOT_NULL,

    CONSTRAINT UQ_{TableName}_Product_Name UNIQUE (ProductId, Name),

    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (ProductAttributeGroupId) REFERENCES ProductAttributeGroup(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the BillOfMaterial table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_BillOfMaterial(SchemaVersion Version)
    {
        string TableName = "BillOfMaterial";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    ProductId           @NVARCHAR(40) @NOT_NULL, -- Master

    Code                @NVARCHAR(40) @NOT_NULL, -- Code BOM-XXXXXX
    Name                @NVARCHAR(96) @NOT_NULL,

    Quantity            @DECIMAL_(18, 4) @NOT_NULL,

    IsDefault           @BOOL default 0 @NOT_NULL,
    IsActive            @BOOL default 1 @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,       -- LargeMemo


    FOREIGN KEY (ProductId) REFERENCES Product(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the BillOfMaterialLine table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_BillOfMaterialLine(SchemaVersion Version)
    {
        string TableName = "BillOfMaterialLine";
        string SqlText = $@"
CREATE TABLE {TableName}
(
    Id                  @NVARCHAR(40) @NOT_NULL primary key,
    BillOfMaterialId    @NVARCHAR(40) @NOT_NULL, -- Master

    ProductId           @NVARCHAR(40) @NOT_NULL, -- Locator Product

    Quantity            @DECIMAL_(18, 4) @NOT_NULL,
    Notes               @NBLOB_TEXT @NULL,       -- LargeMemo

    FOREIGN KEY (BillOfMaterialId) REFERENCES BillOfMaterial(Id),
    FOREIGN KEY (ProductId) REFERENCES Product(Id)
)
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the product image table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_ProductImage(SchemaVersion Version)
    {
        string TableName = "ProductImage";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    ProductId @NVARCHAR(40) @NOT_NULL,            -- Master

    Name @NVARCHAR(96) @NOT_NULL,

    ImageBlob @BLOB @NULL,

    IsDefault @BOOL default 0 @NOT_NULL,
    IsActive @BOOL default 1 @NOT_NULL,
    DisplayOrder int default 0 @NOT_NULL,

    Remarks @NBLOB_TEXT @NULL,

    FOREIGN KEY (ProductId) REFERENCES Product(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the PaymentTerm table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PaymentTerm(SchemaVersion Version)
    {
        string TableName = "PaymentTerm";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,    -- business code
    Name @NVARCHAR(96) @NOT_NULL,    -- display title

    Days integer @NOT_NULL,          -- payment due days

    IsActive @BOOL default 1 @NOT_NULL,

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the PaymentMethod table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PaymentMethod(SchemaVersion Version)
    {
        string TableName = "PaymentMethod";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id  @NVARCHAR(40)  @NOT_NULL primary key,
    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,
    IsActive @BOOL default 1 @NOT_NULL,
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the CostCenter table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_CostCenter(SchemaVersion Version)
    {
        string TableName = "CostCenter";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,                   -- business code
    Name @NVARCHAR(96) @NOT_NULL,                   -- display title

    ParentCostCenterId @NVARCHAR(40) @NULL,         -- Lookup   -- optional hierarchy parent
    ManagerPersonId @NVARCHAR(40) @NULL,            -- Locator Manager  -- responsible person

    StartDate @DATE @NULL,                          -- activation date
    EndDate @DATE @NULL,                            -- deactivation date

    IsActive @BOOL default 1 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,                      -- ui display color
    IconName @NVARCHAR(96) @NULL,                   -- ui icon

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (ParentCostCenterId) REFERENCES CostCenter(Id),
    FOREIGN KEY (ManagerPersonId) REFERENCES Person(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Project table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Project(SchemaVersion Version)
    {
        string TableName = "Project";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,                   -- Code YYYY-XXXX -- business code
    Name @NVARCHAR(96) @NOT_NULL,                   -- display title

    CustomerId @NVARCHAR(40) @NULL,                 -- Locator Customer    -- customer/person owner

    ProjectStatusId integer default 0 @NOT_NULL,    -- Enum         -- Draft, Active, Completed, Cancelled

    StartDate @DATE @NULL,
    EndDate @DATE @NULL,

    CostCenterId @NVARCHAR(40) @NULL,

    ManagerPersonId @NVARCHAR(40) @NULL,            -- Locator Manager     -- responsible person

    IsActive @BOOL default 1 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,                      -- ui display color
    IconName @NVARCHAR(96) @NULL,                   -- ui icon

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (CustomerId) REFERENCES Person(Id),
    FOREIGN KEY (CostCenterId) REFERENCES CostCenter(Id),
    FOREIGN KEY (ManagerPersonId) REFERENCES Person(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the PriceListType table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PriceListType(SchemaVersion Version)
    {
        string TableName = "PriceListType";
        string SqlText = $@"
CREATE TABLE {TableName} (
     Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,

    CurrencyId @NVARCHAR(40) @NOT_NULL,             -- Lookup

    IsTaxIncluded @BOOL default 1 @NOT_NULL,
    IsDefault @BOOL default 0 @NOT_NULL,

    IsActive @BOOL default 1 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,
    IconName @NVARCHAR(96) @NULL,

    Remarks @NBLOB_TEXT @NULL,

    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),
    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),

    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the TaxJurisdiction table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_TaxJurisdiction(SchemaVersion Version)
    {
        string TableName = "TaxJurisdiction";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,              -- -- Primary identifier

    ParentId @NVARCHAR(40) @NULL,                        -- Lookup -- Parent jurisdiction in the geographic hierarchy
    CountryId @NVARCHAR(40) @NULL,                       -- Lookup -- Country represented by this jurisdiction; null for a multi-country tax zone

    Code @NVARCHAR(40) @NOT_NULL,                        -- -- Stable business code
    Name @NVARCHAR(96) @NOT_NULL,                        -- -- Display title
    JurisdictionTypeId int default 1 @NOT_NULL,          -- Enum TaxJurisdictionType -- Country, State, County, City, Special, TaxZone
    RegionCode @NVARCHAR(40) @NULL,                      -- -- State, province, or region code used for address matching
    PostalCodePattern @NVARCHAR(40) @NULL,               -- -- Optional postal code pattern used for detailed matching

    IsActive @BOOL default 1 @NOT_NULL,                  -- -- Indicates whether the jurisdiction participates in tax resolution

    Remarks @NBLOB_TEXT @NULL,                           -- LargeMemo; -- Internal notes

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),

    FOREIGN KEY (ParentId) REFERENCES TaxJurisdiction(Id),
    FOREIGN KEY (CountryId) REFERENCES Country(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    // ● protected
    /// <summary>
    /// Registers tables in dependency order and adds the initial reference data.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        RegisterTable_Country(Version);
        RegisterTable_Currency(Version);
        RegisterTable_CustomerCategory(Version);
        RegisterTable_TaxProductGroup(Version);
        RegisterTable_Category(Version);
        RegisterTable_UnitOfMeasure(Version);
        RegisterTable_Product(Version);
        RegisterTable_ProductCategory(Version);
        RegisterTable_ProductUnitOfMeasure(Version);
        RegisterTable_ProductBarcode(Version);

        string NumberSeriesTable = DbConfig.SysNumberSeriesTableName;
        DataTableDef.ValidateIdentifier(NumberSeriesTable);
        Version.StatementsAfter.Add($@"
insert into {NumberSeriesTable} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('MINIERP-PRODUCT', 'Product', 'Product', '{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {NumberSeriesTable} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('MINIERP-PROJECT', 'Project', 'Project', '{{YYYY}}-{{XXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {NumberSeriesTable} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('MINIERP-WAREHOUSE', 'Warehouse', 'Warehouse', 'WH-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {NumberSeriesTable} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('MINIERP-COMPANY', 'Company', 'Company', '{{XXXXXX}}', 0, 2, null, 1)");
        DataTableDef.ValidateIdentifier(DbConfig.SysLangTableName);
        RegisterTable_TaxOffice(Version);
        RegisterTable_TaxBusinessGroup(Version);
        RegisterTable_PersonRoleType(Version);
        RegisterTable_ContactType(Version);
        RegisterTable_Person(Version);
        RegisterTable_PersonRole(Version);
        RegisterTable_PersonContact(Version);
        RegisterInitialTypes(Version);
        RegisterTable_Bank(Version);
        RegisterTable_PersonAddress(Version);
        RegisterTable_PersonBankAccount(Version);
        RegisterTable_ProductGroup(Version);
        RegisterTable_ProductGroups(Version);
        RegisterTable_ProductSupplier(Version);
        RegisterTable_Company(Version);
        Version.StatementsAfter.Add($@"
insert into Company (Id, Code, Name, Title, TaxNumber)
values ('{SystemSchema.DefaultCompanyId}', '000001', 'Tripous Demo SA', 'Tripous Demo Company', '0123456789')");
        RegisterTable_CompanyBranch(Version);
        RegisterTable_CompanyBankAccount(Version);
        RegisterTable_Warehouse(Version);
        RegisterTable_WarehouseLocation(Version);
        RegisterTable_ProductWarehouse(Version);
        RegisterTable_ProductAttributeGroup(Version);
        RegisterTable_ProductAttribute(Version);
        RegisterTable_BillOfMaterial(Version);
        RegisterTable_BillOfMaterialLine(Version);
        RegisterTable_ProductImage(Version);
        RegisterTable_PaymentTerm(Version);
        RegisterTable_PaymentMethod(Version);
        RegisterTable_CostCenter(Version);
        RegisterTable_Project(Version);
        RegisterTable_PriceListType(Version);
        RegisterTable_TaxJurisdiction(Version);
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 1;
}
