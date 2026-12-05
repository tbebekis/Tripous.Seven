namespace MiniErp.Lib;

/// <summary>
/// Adds document types, commercial documents, and their lines.
/// </summary>
public partial class SchemaVersion2 : SchemaVersionDef
{
    // ● private
    /// <summary>
    /// Registers the DocumentType table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_DocumentType(SchemaVersion Version)
    {
        string TableName = "DocumentType";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,

    TradeTypeId int @NOT_NULL,                         -- Enum TradeType

    NumberSeriesId @NVARCHAR(40) @NOT_NULL,            -- Lookup
    ModuleName @NVARCHAR(96) @NOT_NULL,                -- Lookup ModuleName ClassName:DocumentModuleLookupSource -- Module Name

    IsActive @BOOL default 1 @NOT_NULL,
    IsSystem @BOOL default 0 @NOT_NULL,                -- system defined and protected type
    AllowManualNumber @BOOL default 0 @NOT_NULL,
    AutoComplete @BOOL default 0 @NOT_NULL,

    AffectsStock @BOOL default 0 @NOT_NULL,            -- Group Posting
    AffectsFinancial @BOOL default 0 @NOT_NULL,        -- Group Posting
    AffectsAccounting @BOOL default 0 @NOT_NULL,       -- Group Posting

    StockDirection int default 0 @NOT_NULL,            -- Group Posting
    FinancialDirection int default 0 @NOT_NULL,        -- Group Posting
    AccountingDirection int default 0 @NOT_NULL,       -- Group Posting

    IsCancellation @BOOL default 0 @NOT_NULL,          -- Group Cancellation
    CancellationTargetId @NVARCHAR(40) @NULL,          -- Lookup; Group Cancellation -- what document type may cancel

    PrintTemplate @NVARCHAR(96) @NULL,                 -- Group Output
    ReportName @NVARCHAR(96) @NULL,                    -- Group Output

    DisplayOrder int default 0 @NOT_NULL,

    Color @NVARCHAR(32) @NULL,                         -- Group Appearance -- ui display color
    IconName @NVARCHAR(96) @NULL,                      -- Group Appearance -- ui icon

    Remarks @NBLOB_TEXT @NULL,                         -- LargeMemo; Group Notes

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (NumberSeriesId) REFERENCES {DbConfig.SysNumberSeriesTableName}(Id),
    FOREIGN KEY (CancellationTargetId) REFERENCES DocumentType(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the Trade table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Trade(SchemaVersion Version)
    {
        string TableName = "Trade";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,

    DocumentTypeId @NVARCHAR(40) @NOT_NULL,             -- Lookup; [ReadOnlyUI]
    Code @NVARCHAR(40) @NOT_NULL,                       -- Code; [ReadOnlyUI]
    TradeTypeId int default 0 @NOT_NULL,                -- Enum TradeType; [ReadOnlyUI]

    TradeStatusId int default 1 @NOT_NULL,              -- Enum TradeStatus; [ReadOnlyUI]

    PersonId @NVARCHAR(40) @NOT_NULL,                   -- Locator Person -- Customer, Supplier, etc
    WarehouseId @NVARCHAR(40) @NULL,                    -- Lookup

    PriceListTypeId @NVARCHAR(40) @NULL,                -- Lookup -- Price list type stored as a document snapshot
    CurrencyId @NVARCHAR(40) @NOT_NULL,                 -- Lookup
    ExchangeRate @DECIMAL default 1 @NOT_NULL,          -- Exchange Rate for base currency

    TradeDate @DATE @NOT_NULL,                          --
    PostingDate @DATE @NULL,                            -- [ReadOnlyUI]
    DeliveryDate @DATE @NULL,                           --
    DueDate @DATE @NULL,                                --

    TaxBusinessGroupId @NVARCHAR(40) @NULL,             -- Lookup -- Tax classification copied from Person and stored as a document snapshot
    OriginTaxJurisdictionId @NVARCHAR(40) @NULL,        -- Lookup -- Jurisdiction resolved from the company or branch address
    DestinationTaxJurisdictionId @NVARCHAR(40) @NULL,   -- Lookup -- Jurisdiction resolved from the transaction address or selected as an override

    ExternalRef @NVARCHAR(96) @NULL,                    -- e.g. ""Related to Order 123"", ""Your ref: PO-456""

    SalesPersonId @NVARCHAR(40) @NULL,                  -- Lookup Person; Group Organization
    ProjectId @NVARCHAR(40) @NULL,                      -- Lookup; Group Organization
    CostCenterId @NVARCHAR(40) @NULL,                   -- Lookup; Group Organization
    BranchId @NVARCHAR(40) @NULL,                       -- Lookup; Group Organization

    PaymentMethodId @NVARCHAR(40) @NULL,                -- Lookup
    PaymentTermId @NVARCHAR(40) @NULL,                  -- Lookup

    IsLocked @BOOL default 0 @NOT_NULL,                 -- [ReadOnlyUI] -- Lock document from editing
    IsCancelled @BOOL default 0 @NOT_NULL,              -- [ReadOnlyUI]

    BillingName @NVARCHAR(96) @NULL,                    -- Group Billing
    BillingAddressLine1 @NVARCHAR(128) @NULL,           -- Group Billing
    BillingAddressLine2 @NVARCHAR(128) @NULL,           -- Group Billing
    BillingCity @NVARCHAR(64) @NULL,                    -- Group Billing
    BillingRegion @NVARCHAR(64) @NULL,                  -- Group Billing -- State, province, or administrative region
    BillingPostalCode @NVARCHAR(20) @NULL,              -- Group Billing
    BillingCountryId @NVARCHAR(40) @NULL,               -- Lookup; Group Billing

    ShippingName @NVARCHAR(96) @NULL,                   -- Group Shipping
    ShippingAddressLine1 @NVARCHAR(128) @NULL,          -- Group Shipping
    ShippingAddressLine2 @NVARCHAR(128) @NULL,          -- Group Shipping
    ShippingCity @NVARCHAR(64) @NULL,                   -- Group Shipping
    ShippingRegion @NVARCHAR(64) @NULL,                 -- Group Shipping -- State, province, or administrative region
    ShippingPostalCode @NVARCHAR(20) @NULL,             -- Group Shipping
    ShippingCountryId @NVARCHAR(40) @NULL,              -- Lookup; Group Shipping

    SourceId @NVARCHAR(40) @NULL,                       -- Locator Trade; Group Relations; [ReadOnlyUI]
    CancelsTradeId @NVARCHAR(40) @NULL,                 -- Locator Trade; Group Relations; [ReadOnlyUI]
    CancelledByTradeId @NVARCHAR(40) @NULL,             -- Locator Trade; Group Relations; [ReadOnlyUI]

    LinesAmount @DECIMAL default 0 @NOT_NULL,           -- Group Totals; [ReadOnlyUI] -- sum of lines before header discounts/charges/taxes
    DiscountPercent @DECIMAL default 0 @NOT_NULL,       -- Group Totals -- Header Discount %
    DiscountAmount @DECIMAL default 0 @NOT_NULL,        -- Group Totals
    DiscountReason @NVARCHAR(256) @NULL,                -- Group Totals

    ChargesAmount @DECIMAL default 0 @NOT_NULL,         -- Group Totals

    NetAmount @DECIMAL default 0 @NOT_NULL,             -- Group Totals; [ReadOnlyUI] -- = LinesAmount - DiscountAmount + ChargesAmount
    TaxAmount @DECIMAL default 0 @NOT_NULL,             -- Group Totals; [ReadOnlyUI] -- Total tax amount from all line tax components
    TotalAmount @DECIMAL default 0 @NOT_NULL,           -- Group Totals; [ReadOnlyUI]

    CreatedAt @DATE_TIME @NOT_NULL,                     -- Group Audit; [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,                  --  Lookup SYS_APP_USER; Group Audit; [ReadOnlyUI]
    ModifiedAt @DATE_TIME @NULL,                        -- Group Audit; [ReadOnlyUI]
    ModifiedBy @NVARCHAR(40) @NULL,                     --  Lookup SYS_APP_USER; Group Audit; [ReadOnlyUI]
    PostedAt @DATE_TIME @NULL,                          -- Group Audit; [ReadOnlyUI]
    PostedBy @NVARCHAR(40) @NULL,                       --  Lookup SYS_APP_USER; Group Audit; [ReadOnlyUI]
    CancelledAt @DATE_TIME @NULL,                       -- Group Audit; [ReadOnlyUI]
    CancelledBy @NVARCHAR(40) @NULL,                    --  Lookup SYS_APP_USER; Group Audit; [ReadOnlyUI]

    Remarks @NVARCHAR(512) @NULL,                       -- Memo; Group Notes -- internal
    Comments @NVARCHAR(512) @NULL,                      -- Memo; Group Notes -- customer visible

    CONSTRAINT UQ_{TableName}_DocumentType_Code UNIQUE (DocumentTypeId, Code),

    FOREIGN KEY (DocumentTypeId) REFERENCES DocumentType(Id),

    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (TaxBusinessGroupId) REFERENCES TaxBusinessGroup(Id),
    FOREIGN KEY (OriginTaxJurisdictionId) REFERENCES TaxJurisdiction(Id),
    FOREIGN KEY (DestinationTaxJurisdictionId) REFERENCES TaxJurisdiction(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),

    FOREIGN KEY (SalesPersonId) REFERENCES Person(Id),
    FOREIGN KEY (ProjectId) REFERENCES Project(Id),
    FOREIGN KEY (CostCenterId) REFERENCES CostCenter(Id),
    FOREIGN KEY (BranchId) REFERENCES CompanyBranch(Id),

    FOREIGN KEY (PriceListTypeId) REFERENCES PriceListType(Id),
    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id),

    FOREIGN KEY (PaymentMethodId) REFERENCES PaymentMethod(Id),
    FOREIGN KEY (PaymentTermId) REFERENCES PaymentTerm(Id),

    FOREIGN KEY (BillingCountryId) REFERENCES Country(Id),
    FOREIGN KEY (ShippingCountryId) REFERENCES Country(Id),

    FOREIGN KEY (SourceId) REFERENCES Trade(Id),
    FOREIGN KEY (CancelsTradeId) REFERENCES Trade(Id),
    FOREIGN KEY (CancelledByTradeId) REFERENCES Trade(Id),

    FOREIGN KEY (CreatedBy) REFERENCES {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (ModifiedBy) REFERENCES {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (PostedBy) REFERENCES {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (CancelledBy) REFERENCES {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }
    /// <summary>
    /// Registers the TradeLine table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_TradeLine(SchemaVersion Version)
    {
        string TableName = "TradeLine";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,              -- Primary identifier

    TradeId @NVARCHAR(40) @NOT_NULL,                     -- Master; [ReadOnlyUI] -- Owning commercial document

    DisplayOrder int @NOT_NULL,                          -- User-visible line order

    LineTypeId int default 1 @NOT_NULL,                  -- Enum TradeLineType -- Item or Service

    ProductId @NVARCHAR(40) @NULL,                       -- Locator Product
    ProductCode @NVARCHAR(40) @NULL,                     -- Snapshot Product.Code
    ProductName @NVARCHAR(128) @NULL,                    -- Snapshot Product.Name
    TaxProductGroupId @NVARCHAR(40) @NULL,               -- Lookup -- Tax classification copied from Product and stored as a line snapshot

    Description @NVARCHAR(256) @NULL,                    -- Commercial line description

    WarehouseId @NVARCHAR(40) @NULL,                     -- Lookup -- Optional line-level warehouse override

    UnitOfMeasureId @NVARCHAR(40) @NULL,                 -- Lookup -- Transaction unit of measure
    UnitOfMeasureName @NVARCHAR(40) @NULL,               -- Snapshot UnitOfMeasure.Name; [ReadOnlyUI]
    UnitRatio @DECIMAL default 1 @NOT_NULL,              -- [ReadOnlyUI] -- Ratio to the product primary unit

    Quantity @DECIMAL default 0 @NOT_NULL,               -- Quantity expressed in UnitOfMeasureId
    PrimaryUnitQuantity @DECIMAL default 0 @NOT_NULL,    -- [ReadOnlyUI] -- Quantity converted to the product primary unit

    ReservedQuantity @DECIMAL default 0 @NOT_NULL,       -- [ReadOnlyUI] -- Quantity reserved by warehouse processes
    ExecutedQuantity @DECIMAL default 0 @NOT_NULL,       -- [ReadOnlyUI] -- Quantity already executed or fulfilled
    InvoicedQuantity @DECIMAL default 0 @NOT_NULL,       -- [ReadOnlyUI] -- Quantity already transformed into posted invoices
    ReturnedQuantity @DECIMAL default 0 @NOT_NULL,       -- [ReadOnlyUI] -- Quantity already transformed into posted returns
    CreditedQuantity @DECIMAL default 0 @NOT_NULL,       -- [ReadOnlyUI] -- Quantity already transformed into posted credit notes

    TaxPercent @DECIMAL_(9,4) default 0 @NOT_NULL,       -- [ReadOnlyUI] -- Aggregate effective percentage of all tax components
    IsTaxExempt @BOOL default 0 @NOT_NULL,               -- [ReadOnlyUI] -- Indicates that the resolved tax treatment is exempt
    IsReverseCharge @BOOL default 0 @NOT_NULL,           -- [ReadOnlyUI] -- Indicates that tax liability shifts to the recipient

    UnitPrice @DECIMAL default 0 @NOT_NULL,              -- Price per selected unit before discounts and taxes

    GrossAmount @DECIMAL default 0 @NOT_NULL,            -- [ReadOnlyUI] -- Quantity multiplied by UnitPrice

    DiscountPercent @DECIMAL default 0 @NOT_NULL,        -- Line discount percentage
    DiscountAmount @DECIMAL default 0 @NOT_NULL,         -- Line discount monetary value

    NetUnitPrice @DECIMAL default 0 @NOT_NULL,           -- [ReadOnlyUI] -- Unit price after line discount

    NetAmount @DECIMAL default 0 @NOT_NULL,              -- [ReadOnlyUI] -- GrossAmount minus DiscountAmount
    DocumentDiscountAmount @DECIMAL default 0 @NOT_NULL, -- [ReadOnlyUI] -- Allocated share of the document discount
    TaxAmount @DECIMAL default 0 @NOT_NULL,              -- [ReadOnlyUI] -- Sum of all TradeLineTax components
    TotalAmount @DECIMAL default 0 @NOT_NULL,            -- [ReadOnlyUI] -- NetAmount minus DocumentDiscountAmount plus TaxAmount

    SourceTradeLineId @NVARCHAR(40) @NULL,               -- Locator TradeLine; [ReadOnlyUI] -- Source line for copied or corrective documents

    FOREIGN KEY (TradeId) REFERENCES Trade(Id),
    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (TaxProductGroupId) REFERENCES TaxProductGroup(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),
    FOREIGN KEY (UnitOfMeasureId) REFERENCES UnitOfMeasure(Id),
    FOREIGN KEY (SourceTradeLineId) REFERENCES TradeLine(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    // ● protected
    /// <summary>
    /// Registers the sales-order tables, document type, and draft number series.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        DataTableDef.ValidateIdentifier(DbConfig.SysNumberSeriesTableName);
        DataTableDef.ValidateIdentifier(DbConfig.SysAppUserTableName);
        RegisterTable_DocumentType(Version);
        RegisterTable_Trade(Version);
        RegisterTable_TradeLine(Version);
        Version.StatementsAfter.Add($@"
insert into {DbConfig.SysNumberSeriesTableName} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{SalesOrderDataModule.DraftSeriesId}', '{SalesOrderDataModule.DraftSeriesCode}', 'Sales Order Draft', 'DRAFT-SO-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem)
values ('{SalesOrderDataModule.DocumentTypeId}', 'SAL-ORD', 'Sales Order', {SalesDataModule.SalesType}, '{SalesOrderDataModule.DraftSeriesId}', 'SalesOrder', 1)");
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 2;
}
