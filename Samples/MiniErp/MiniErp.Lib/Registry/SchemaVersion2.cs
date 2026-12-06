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

    /// <summary>
    /// Registers the TradeTax table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_TradeTax(SchemaVersion Version)
    {
        string TableName = "TradeTax";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,              -- -- Primary identifier

    TradeId @NVARCHAR(40) @NOT_NULL,                     -- Master -- Owning commercial document
    TaxRuleId @NVARCHAR(40) @NOT_NULL,                   -- Lookup -- Applied tax rule
    TaxRateId @NVARCHAR(40) @NOT_NULL,                   -- Lookup -- Applied tax rate
    TaxRatePercent @DECIMAL_(9,4) default 0 @NOT_NULL,   -- Snapshot TaxRate.Percent -- Percentage at calculation time

    TaxableAmount @DECIMAL default 0 @NOT_NULL,          -- -- Sum of taxable amounts for this rule
    TaxAmount @DECIMAL default 0 @NOT_NULL,              -- -- Sum of tax amounts for this rule
    TotalAmount @DECIMAL default 0 @NOT_NULL,            -- -- TaxableAmount plus TaxAmount

    CONSTRAINT UQ_{TableName}_Trade_TaxRule UNIQUE (TradeId, TaxRuleId),

    FOREIGN KEY (TradeId) REFERENCES Trade(Id),
    FOREIGN KEY (TaxRuleId) REFERENCES TaxRule(Id),
    FOREIGN KEY (TaxRateId) REFERENCES TaxRate(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the TradeLineTax table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_TradeLineTax(SchemaVersion Version)
    {
        string TableName = "TradeLineTax";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL primary key,              -- -- Primary identifier

    TradeLineId @NVARCHAR(40) @NOT_NULL,                 -- Master -- Owning commercial document line
    TaxRuleId @NVARCHAR(40) @NOT_NULL,                   -- Lookup -- Rule that produced this component
    TaxRateId @NVARCHAR(40) @NOT_NULL,                   -- Lookup -- Rate selected by the rule
    TaxJurisdictionId @NVARCHAR(40) @NOT_NULL,           -- Lookup -- Geographic authority that imposed this component
    TaxClauseId @NVARCHAR(40) @NULL,                     -- Lookup -- Legal explanation for exemption or special treatment

    SequenceNo int default 0 @NOT_NULL,                  -- -- Calculation order for compound tax components
    TaxCalculationTypeId int default 1 @NOT_NULL,        -- Enum TaxCalculationType -- Snapshot of the calculation method
    TaxRatePercent @DECIMAL_(9,4) default 0 @NOT_NULL,   -- Snapshot TaxRate.Percent -- Percentage at calculation time
    TaxableAmount @DECIMAL default 0 @NOT_NULL,          -- -- Amount on which this tax component was calculated
    TaxAmount @DECIMAL default 0 @NOT_NULL,              -- -- Calculated monetary value of this tax component

    IsExempt @BOOL default 0 @NOT_NULL,                  -- -- Snapshot indicating an exempt component
    IsReverseCharge @BOOL default 0 @NOT_NULL,           -- -- Snapshot indicating recipient tax liability
    TaxClauseText @NVARCHAR(512) @NULL,                  -- -- Snapshot of the printed legal explanation

    CONSTRAINT UQ_{TableName}_TradeLine_TaxRule UNIQUE (TradeLineId, TaxRuleId),

    FOREIGN KEY (TradeLineId) REFERENCES TradeLine(Id),
    FOREIGN KEY (TaxRuleId) REFERENCES TaxRule(Id),
    FOREIGN KEY (TaxRateId) REFERENCES TaxRate(Id),
    FOREIGN KEY (TaxJurisdictionId) REFERENCES TaxJurisdiction(Id),
    FOREIGN KEY (TaxClauseId) REFERENCES TaxClause(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the StockReservation table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_StockReservation(SchemaVersion Version)
    {
        string TableName = "StockReservation";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    ProductId @NVARCHAR(40) @NOT_NULL,                  -- Locator Product
    WarehouseId @NVARCHAR(40) @NOT_NULL,                -- Lookup

    ReservedQuantity @DECIMAL DEFAULT 0 @NOT_NULL,
    ExecutedQuantity @DECIMAL DEFAULT 0 @NOT_NULL,

    SourceModule @NVARCHAR(96) @NOT_NULL,
    SourceTable @NVARCHAR(96) @NOT_NULL,
    SourceId @NVARCHAR(40) @NOT_NULL,
    SourceLineId @NVARCHAR(40) @NOT_NULL,

    CreatedAt @DATE_TIME @NOT_NULL,                   -- [ReadOnlyUI]

    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),

    CONSTRAINT UQ_{TableName}_SourceLine UNIQUE (SourceLineId)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the Account table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Account(SchemaVersion Version)
    {
        string TableName = "Account";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    Code @NVARCHAR(40) @NOT_NULL,
    Name @NVARCHAR(96) @NOT_NULL,

    ParentAccountId @NVARCHAR(40) @NULL,              -- Lookup Account

    AccountTypeId int @NOT_NULL,                      -- Enum AccountType
    NormalBalanceId int @NOT_NULL,                    -- Enum NormalBalance

    IsPosting @BOOL DEFAULT 1 @NOT_NULL,
    IsActive @BOOL DEFAULT 1 @NOT_NULL,

    Remarks @NBLOB_TEXT @NULL,                        -- LargeMemo

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT UQ_{TableName}_Name UNIQUE (Name),

    FOREIGN KEY (ParentAccountId) REFERENCES Account(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the Asset table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Asset(SchemaVersion Version)
    {
        string TableName = "Asset";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    Code @NVARCHAR(40) @NOT_NULL,                  -- Code AST-XXXXXX Asset
    Name @NVARCHAR(96) @NOT_NULL,

    AssetCategoryId @NVARCHAR(40) @NOT_NULL,       -- Lookup; Group Classification
    AssetLocationId @NVARCHAR(40) @NULL,           -- Lookup; Group Classification

    StatusId int DEFAULT 1 @NOT_NULL,              -- Enum AssetStatus; [ReadOnlyUI]

    AcquisitionDate @DATE @NOT_NULL,               -- Group Acquisition
    InServiceDate @DATE @NULL,                     -- Group Acquisition

    AcquisitionCost @DECIMAL @NOT_NULL,            -- Group Acquisition

    DepreciationMethodId @NVARCHAR(40) @NOT_NULL,  -- Lookup; Group Depreciation
    UsefulLifeMonths int @NOT_NULL,                -- Group Depreciation
    SalvageValue @DECIMAL DEFAULT 0 @NOT_NULL,     -- Group Depreciation

    AccumulatedDepreciation @DECIMAL DEFAULT 0 @NOT_NULL, -- Group Depreciation
    BookValue @DECIMAL DEFAULT 0 @NOT_NULL,        -- Group Depreciation

    SerialNumber @NVARCHAR(96) @NULL,              -- Group Classification

    SupplierId @NVARCHAR(40) @NULL,                -- Locator Supplier; Group Supplier

    Remarks @NBLOB_TEXT @NULL,                     -- LargeMemo; Group Notes

    CreatedAt @DATE_TIME @NOT_NULL,                -- Group Audit; [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,             --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    ModifiedAt @DATE_TIME @NULL,                   -- Group Audit; [ReadOnlyUI]
    ModifiedBy @NVARCHAR(40) @NULL,                --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),

    FOREIGN KEY (AssetCategoryId) REFERENCES AssetCategory(Id),
    FOREIGN KEY (AssetLocationId) REFERENCES AssetLocation(Id),
    FOREIGN KEY (DepreciationMethodId) REFERENCES AssetDepreciationMethod(Id),
    FOREIGN KEY (SupplierId) REFERENCES ProductSupplier(Id),
    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (ModifiedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the StockTrade table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_StockTrade(SchemaVersion Version)
    {
        string TableName = "StockTrade";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    DocumentTypeId @NVARCHAR(40) @NOT_NULL,             -- Lookup; [ReadOnlyUI] -- controls numbering and posting behavior
    Code @NVARCHAR(40) @NOT_NULL,                       -- Code Draft STK-YYYY-XXXXXX StockTrade; [ReadOnlyUI]
    TradeTypeId int default 0 @NOT_NULL,                -- Enum TradeType; [ReadOnlyUI]
    OperationTypeId int default 1 @NOT_NULL,            -- Enum StockTradeOperation
    StatusId int default 1 @NOT_NULL,                   -- Enum TradeStatus; [ReadOnlyUI]

    WarehouseId @NVARCHAR(40) @NOT_NULL,                -- Lookup -- main/source warehouse
    ToWarehouseId @NVARCHAR(40) @NULL,                  -- Lookup -- destination warehouse, used only for transfers

    DocumentDate @DATE @NOT_NULL,                       --
    PostingDate @DATE @NULL,                            -- [ReadOnlyUI] -- date used for generated stock movements

    IsLocked @BOOL DEFAULT 0 @NOT_NULL,                 -- [ReadOnlyUI]
    IsCancelled @BOOL DEFAULT 0 @NOT_NULL,              -- [ReadOnlyUI]

    TotalCostAmount @DECIMAL DEFAULT 0 @NOT_NULL,       -- Group Totals; [ReadOnlyUI] -- total internal stock cost value posted by this document

    Remarks @NVARCHAR(512) @NULL,                       -- Memo; Group Notes -- internal notes

    CancelsStockTradeId @NVARCHAR(40) @NULL,            -- Locator StockTrade; Group Relations; [ReadOnlyUI] -- original document cancelled by this one
    CancelledByStockTradeId @NVARCHAR(40) @NULL,        -- Locator StockTrade; Group Relations; [ReadOnlyUI] -- reverse/cancellation document

    CreatedAt @DATE_TIME @NOT_NULL,                     -- Group Audit; [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,                  --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    ModifiedAt @DATE_TIME @NULL,                        -- Group Audit; [ReadOnlyUI]
    ModifiedBy @NVARCHAR(40) @NULL,                     --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    PostedAt @DATE_TIME @NULL,                          -- Group Audit; [ReadOnlyUI]
    PostedBy @NVARCHAR(40) @NULL,                       --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    CancelledAt @DATE_TIME @NULL,                       -- Group Audit; [ReadOnlyUI]
    CancelledBy @NVARCHAR(40) @NULL,                    --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]

    CONSTRAINT UQ_{TableName}_DocumentType_Code UNIQUE (DocumentTypeId, Code),

    FOREIGN KEY (DocumentTypeId) REFERENCES DocumentType(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),
    FOREIGN KEY (ToWarehouseId) REFERENCES Warehouse(Id),

    FOREIGN KEY (CancelsStockTradeId) REFERENCES StockTrade(Id),
    FOREIGN KEY (CancelledByStockTradeId) REFERENCES StockTrade(Id),

    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (ModifiedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (PostedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (CancelledBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the StockMovement table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_StockMovement(SchemaVersion Version)
    {
        string TableName = "StockMovement";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    TradeTypeId int default 0 @NOT_NULL,                -- Enum; [ReadOnlyUI]

    ProductId @NVARCHAR(40) @NOT_NULL,                  -- Locator Product; [ReadOnlyUI]
    WarehouseId @NVARCHAR(40) @NOT_NULL,                -- Lookup; [ReadOnlyUI]

    MovementDate @DATE @NOT_NULL,                       -- [ReadOnlyUI] -- stock ledger date
    Direction int @NOT_NULL,                            -- 1=in, -1=out; [ReadOnlyUI]

    Quantity @DECIMAL DEFAULT 0 @NOT_NULL,              -- [ReadOnlyUI] -- always positive, in movement unit
    PrimaryQuantity @DECIMAL DEFAULT 0 @NOT_NULL,       -- [ReadOnlyUI] -- quantity in product primary unit

    UnitOfMeasureId @NVARCHAR(40) @NOT_NULL,            -- Lookup; [ReadOnlyUI]
    UnitOfMeasureName @NVARCHAR(40) @NOT_NULL,          -- Snapshot UnitOfMeasure.Name; [ReadOnlyUI]
    UnitRatio @DECIMAL DEFAULT 1 @NOT_NULL,             -- [ReadOnlyUI] -- ratio to primary unit, ProductUnitOfMeasure.Ratio, converts line quantity to primary/base quantity

    UnitCost @DECIMAL DEFAULT 0 @NOT_NULL,              -- [ReadOnlyUI] -- internal stock cost per primary unit at movement time
    CostAmount @DECIMAL DEFAULT 0 @NOT_NULL,            -- [ReadOnlyUI] -- total stock cost posted by the movement

    SourceModule @NVARCHAR(64) @NOT_NULL,               -- [ReadOnlyUI] -- source module name, e.g. Trade or StockTrade
    SourceTable @NVARCHAR(64) @NOT_NULL,                -- [ReadOnlyUI] -- source line table, e.g. TradeLine or StockTradeLine
    SourceId @NVARCHAR(40) @NOT_NULL,                   -- [ReadOnlyUI] -- source line Id

    DocumentTypeId @NVARCHAR(40) @NOT_NULL,             -- Lookup; [ReadOnlyUI] -- source document type
    DocumentCode @NVARCHAR(40) @NOT_NULL,               -- [ReadOnlyUI] -- source document code snapshot
    DocumentDate @DATE @NOT_NULL,                       -- [ReadOnlyUI] -- source document date snapshot

    CreatedAt @DATE_TIME @NOT_NULL,                     -- [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,                  --  Lookup {DbConfig.SysAppUserTableName}; [ReadOnlyUI]

    CONSTRAINT CHK_{TableName}_Direction CHECK (Direction IN (1, -1)),
    CONSTRAINT CHK_{TableName}_Quantity CHECK (Quantity >= 0),
    CONSTRAINT CHK_{TableName}_PrimaryQuantity CHECK (PrimaryQuantity >= 0),

    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),
    FOREIGN KEY (UnitOfMeasureId) REFERENCES UnitOfMeasure(Id),
    FOREIGN KEY (DocumentTypeId) REFERENCES DocumentType(Id),
    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the StockCount table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_StockCount(SchemaVersion Version)
    {
        string TableName = "StockCount";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    DocumentTypeId @NVARCHAR(40) @NOT_NULL,           -- Lookup; [ReadOnlyUI] -- controls numbering, posting behavior and movement direction
    Code @NVARCHAR(40) @NOT_NULL,                     -- Code Draft SC-YYYY-XXXXXX StockCount; [ReadOnlyUI]
    TradeTypeId int default 0 @NOT_NULL,              -- Enum TradeType; [ReadOnlyUI]
    StatusId int DEFAULT 1 @NOT_NULL,                 -- Enum TradeStatus; [ReadOnlyUI]

    WarehouseId @NVARCHAR(40) @NOT_NULL,              -- Lookup

    CountDate @DATE @NOT_NULL,

    Remarks @NBLOB_TEXT @NULL,                        -- LargeMemo; Group Notes

    CancelledDocumentId @NVARCHAR(40) @NULL,          -- Locator StockCount; Group Relations; [ReadOnlyUI]
    CancellationDocumentId @NVARCHAR(40) @NULL,       -- Locator StockCount; Group Relations; [ReadOnlyUI]

    CreatedAt @DATE_TIME @NOT_NULL,                   -- Group Audit; [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,                --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    ModifiedAt @DATE_TIME @NULL,                      -- Group Audit; [ReadOnlyUI]
    ModifiedBy @NVARCHAR(40) @NULL,                   --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]

    FOREIGN KEY (DocumentTypeId) REFERENCES DocumentType(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),
    FOREIGN KEY (CancelledDocumentId) REFERENCES StockCount(Id),
    FOREIGN KEY (CancellationDocumentId) REFERENCES StockCount(Id),
    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (ModifiedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the FinanceMovement table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_FinanceMovement(SchemaVersion Version)
    {
        string TableName = "FinanceMovement";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    TradeTypeId int default 0 @NOT_NULL,              -- Enum; [ReadOnlyUI]
    DocumentTypeId @NVARCHAR(40) @NOT_NULL,          -- Lookup; [ReadOnlyUI]
    DocumentCode @NVARCHAR(40) @NOT_NULL,            -- [ReadOnlyUI]

    PersonId @NVARCHAR(40) @NULL,                     -- Lookup; [ReadOnlyUI]
    CashAccountId @NVARCHAR(40) @NULL,                -- Lookup; [ReadOnlyUI]
    CompanyBankAccountId @NVARCHAR(40) @NULL,         -- Lookup; [ReadOnlyUI]

    CurrencyId @NVARCHAR(40) @NOT_NULL,              -- Lookup; [ReadOnlyUI]
    ExchangeRate @DECIMAL DEFAULT 1 @NOT_NULL,       -- [ReadOnlyUI]

    MovementDate @DATE @NOT_NULL,                    -- [ReadOnlyUI]
    DocumentDate @DATE @NOT_NULL,                    -- [ReadOnlyUI]

    Direction int @NOT_NULL,                         -- 1=in, -1=out; [ReadOnlyUI]
    Amount @DECIMAL DEFAULT 0 @NOT_NULL,             -- [ReadOnlyUI]

    SourceModule @NVARCHAR(64) @NOT_NULL,            -- [ReadOnlyUI]
    SourceTable @NVARCHAR(64) @NOT_NULL,             -- [ReadOnlyUI]
    SourceId @NVARCHAR(40) @NOT_NULL,                -- [ReadOnlyUI]

    CancelledMovementId @NVARCHAR(40) @NULL,         -- Locator FinanceMovement; [ReadOnlyUI]
    CancellationMovementId @NVARCHAR(40) @NULL,      -- Locator FinanceMovement; [ReadOnlyUI]

    Remarks @NVARCHAR(512) @NULL,                    -- [ReadOnlyUI]

    CreatedAt @DATE_TIME @NOT_NULL,                  -- [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,               --  Lookup {DbConfig.SysAppUserTableName}; [ReadOnlyUI]

    CONSTRAINT CHK_{TableName}_Direction CHECK (Direction IN (1, -1)),
    CONSTRAINT CHK_{TableName}_Amount CHECK (Amount >= 0),
    CONSTRAINT CHK_{TableName}_Owner CHECK (
        (PersonId IS NOT NULL AND CashAccountId IS NULL AND CompanyBankAccountId IS NULL)
        OR (PersonId IS NULL AND CashAccountId IS NOT NULL AND CompanyBankAccountId IS NULL)
        OR (PersonId IS NULL AND CashAccountId IS NULL AND CompanyBankAccountId IS NOT NULL)
    ),

    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (CashAccountId) REFERENCES CashAccount(Id),
    FOREIGN KEY (CompanyBankAccountId) REFERENCES CompanyBankAccount(Id),
    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id),
    FOREIGN KEY (DocumentTypeId) REFERENCES DocumentType(Id),
    FOREIGN KEY (CancelledMovementId) REFERENCES FinanceMovement(Id),
    FOREIGN KEY (CancellationMovementId) REFERENCES FinanceMovement(Id),
    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the Payment table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_Payment(SchemaVersion Version)
    {
        string TableName = "Payment";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    DocumentTypeId @NVARCHAR(40) @NOT_NULL,             -- Lookup; [ReadOnlyUI]
    Code @NVARCHAR(40) @NOT_NULL,                       -- Code; [ReadOnlyUI]
    TradeTypeId int DEFAULT 4 @NOT_NULL,                -- Enum TradeType; [ReadOnlyUI]
    PartnerTradeTypeId int DEFAULT 0 @NOT_NULL,         -- Enum TradeType; [ReadOnlyUI]

    StatusId int DEFAULT 1 @NOT_NULL,                   -- Enum TradeStatus; [ReadOnlyUI]

    PersonId @NVARCHAR(40) @NOT_NULL,                   -- Locator Person
    PaymentMethodId @NVARCHAR(40) @NULL,                -- Lookup

    CashAccountId @NVARCHAR(40) @NULL,                  -- Lookup
    CompanyBankAccountId @NVARCHAR(40) @NULL,           -- Lookup

    CurrencyId @NVARCHAR(40) @NOT_NULL,                 -- Lookup
    ExchangeRate @DECIMAL DEFAULT 1 @NOT_NULL,

    PaymentDate @DATE @NOT_NULL,
    PostingDate @DATE @NULL,                            -- [ReadOnlyUI]

    Amount @DECIMAL DEFAULT 0 @NOT_NULL,

    IsLocked @BOOL DEFAULT 0 @NOT_NULL,                 -- [ReadOnlyUI]
    IsCancelled @BOOL DEFAULT 0 @NOT_NULL,              -- [ReadOnlyUI]

    SettledAmount @DECIMAL DEFAULT 0 @NOT_NULL,         -- Group Settlement; [ReadOnlyUI]
    UnappliedAmount @DECIMAL DEFAULT 0 @NOT_NULL,       -- Group Settlement; [ReadOnlyUI]

    ExternalRef @NVARCHAR(96) @NULL,
    Remarks @NBLOB_TEXT @NULL,                          -- LargeMemo; Group Notes

    CancelledPaymentId @NVARCHAR(40) @NULL,             -- Locator Payment; Group Relations; [ReadOnlyUI]
    CancellationPaymentId @NVARCHAR(40) @NULL,          -- Locator Payment; Group Relations; [ReadOnlyUI]

    CreatedAt @DATE_TIME @NOT_NULL,                     -- Group Audit; [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,                  --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    ModifiedAt @DATE_TIME @NULL,                        -- Group Audit; [ReadOnlyUI]
    ModifiedBy @NVARCHAR(40) @NULL,                     --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    PostedAt @DATE_TIME @NULL,                          -- Group Audit; [ReadOnlyUI]
    PostedBy @NVARCHAR(40) @NULL,                       --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    CancelledAt @DATE_TIME @NULL,                       -- Group Audit; [ReadOnlyUI]
    CancelledBy @NVARCHAR(40) @NULL,                    --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT CHK_{TableName}_Amount CHECK (Amount >= 0),
    CONSTRAINT CHK_{TableName}_Totals CHECK (Amount = SettledAmount + UnappliedAmount),
    CONSTRAINT CHK_{TableName}_Account CHECK (
        (CashAccountId IS NOT NULL AND CompanyBankAccountId IS NULL)
        OR (CashAccountId IS NULL AND CompanyBankAccountId IS NOT NULL)
    ),

    FOREIGN KEY (DocumentTypeId) REFERENCES DocumentType(Id),
    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (PaymentMethodId) REFERENCES PaymentMethod(Id),
    FOREIGN KEY (CashAccountId) REFERENCES CashAccount(Id),
    FOREIGN KEY (CompanyBankAccountId) REFERENCES CompanyBankAccount(Id),
    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id),
    FOREIGN KEY (CancelledPaymentId) REFERENCES Payment(Id),
    FOREIGN KEY (CancellationPaymentId) REFERENCES Payment(Id),
    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (ModifiedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (PostedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (CancelledBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the JournalEntry table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_JournalEntry(SchemaVersion Version)
    {
        string TableName = "JournalEntry";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    Code @NVARCHAR(40) @NOT_NULL,                     -- Code Draft JE-YYYY-XXXXXX JournalEntry; [ReadOnlyUI]

    DocumentTypeId @NVARCHAR(40) @NULL,               -- Lookup; [ReadOnlyUI]
    TradeTypeId int default 0 @NOT_NULL,              -- Enum; [ReadOnlyUI]

    StatusId int DEFAULT 1 @NOT_NULL,                 -- Enum TradeStatus; [ReadOnlyUI]

    EntryDate @DATE @NOT_NULL,
    DocumentDate @DATE @NULL,                         -- [ReadOnlyUI]

    IsLocked @BOOL DEFAULT 0 @NOT_NULL,               -- [ReadOnlyUI]
    IsCancelled @BOOL DEFAULT 0 @NOT_NULL,            -- [ReadOnlyUI]

    TotalDebit @DECIMAL DEFAULT 0 @NOT_NULL,          -- Group Totals; [ReadOnlyUI]
    TotalCredit @DECIMAL DEFAULT 0 @NOT_NULL,         -- Group Totals; [ReadOnlyUI]

    SourceModule @NVARCHAR(64) @NULL,                 -- Group Source; [ReadOnlyUI]
    SourceTable @NVARCHAR(64) @NULL,                  -- Group Source; [ReadOnlyUI]
    SourceId @NVARCHAR(40) @NULL,                     -- Group Source; [ReadOnlyUI]

    DocumentCode @NVARCHAR(40) @NULL,                 -- Group Document; [ReadOnlyUI]

    Remarks @NBLOB_TEXT @NULL,                        -- LargeMemo; Group Notes

    CancelledDocumentId @NVARCHAR(40) @NULL,          -- Locator JournalEntry; Group Relations; [ReadOnlyUI]
    CancellationDocumentId @NVARCHAR(40) @NULL,       -- Locator JournalEntry; Group Relations; [ReadOnlyUI]

    CreatedAt @DATE_TIME @NOT_NULL,                   -- Group Audit; [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,                --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    ModifiedAt @DATE_TIME @NULL,                      -- Group Audit; [ReadOnlyUI]
    ModifiedBy @NVARCHAR(40) @NULL,                   --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    PostedAt @DATE_TIME @NULL,                        -- Group Audit; [ReadOnlyUI]
    PostedBy @NVARCHAR(40) @NULL,                     --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]
    CancelledAt @DATE_TIME @NULL,                     -- Group Audit; [ReadOnlyUI]
    CancelledBy @NVARCHAR(40) @NULL,                  --  Lookup {DbConfig.SysAppUserTableName}; Group Audit; [ReadOnlyUI]

    CONSTRAINT UQ_{TableName}_Code UNIQUE (Code),
    CONSTRAINT CHK_{TableName}_Totals CHECK (TotalDebit = TotalCredit),

    FOREIGN KEY (DocumentTypeId) REFERENCES DocumentType(Id),
    FOREIGN KEY (CancelledDocumentId) REFERENCES JournalEntry(Id),
    FOREIGN KEY (CancellationDocumentId) REFERENCES JournalEntry(Id),
    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (ModifiedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (PostedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id),
    FOREIGN KEY (CancelledBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the StockBalance table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_StockBalance(SchemaVersion Version)
    {
        string TableName = "StockBalance";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    ProductId @NVARCHAR(40) @NOT_NULL,                  -- Locator Product; [ReadOnlyUI]
    WarehouseId @NVARCHAR(40) @NOT_NULL,                -- Lookup; [ReadOnlyUI]

    PrimaryQuantity @DECIMAL DEFAULT 0 @NOT_NULL,       -- [ReadOnlyUI] -- current stock in product primary unit
    TotalCostAmount @DECIMAL DEFAULT 0 @NOT_NULL,       -- [ReadOnlyUI] -- current total stock value
    AverageUnitCost @DECIMAL DEFAULT 0 @NOT_NULL,       -- [ReadOnlyUI] -- TotalCostAmount / PrimaryQuantity

    LastMovementDate @DATE @NULL,                       -- [ReadOnlyUI]
    LastMovementId @NVARCHAR(40) @NULL,                 -- Locator StockMovement; [ReadOnlyUI]

    CONSTRAINT UQ_{TableName}_Product_Warehouse UNIQUE (ProductId, WarehouseId),

    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),
    FOREIGN KEY (LastMovementId) REFERENCES StockMovement(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the StockCountLine table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_StockCountLine(SchemaVersion Version)
    {
        string TableName = "StockCountLine";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    StockCountId @NVARCHAR(40) @NOT_NULL,               -- Master

    DisplayOrder int @NOT_NULL,

    ProductId @NVARCHAR(40) @NOT_NULL,                  -- Locator Product
    ProductCode @NVARCHAR(40) @NOT_NULL,                -- Snapshot Product.Code
    ProductName @NVARCHAR(96) @NOT_NULL,                -- Snapshot Product.Name

    UnitOfMeasureId @NVARCHAR(40) @NOT_NULL,          -- Lookup

    SystemQuantity @DECIMAL DEFAULT 0 @NOT_NULL,       -- [ReadOnlyUI]
    CountedQuantity @DECIMAL DEFAULT 0 @NOT_NULL,
    DifferenceQuantity @DECIMAL DEFAULT 0 @NOT_NULL,   -- [ReadOnlyUI]

    UnitCost @DECIMAL DEFAULT 0 @NOT_NULL,
    DifferenceCostAmount @DECIMAL DEFAULT 0 @NOT_NULL, -- [ReadOnlyUI]

    Remarks @NVARCHAR(512) @NULL,

    FOREIGN KEY (StockCountId) REFERENCES StockCount(Id),
    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (UnitOfMeasureId) REFERENCES UnitOfMeasure(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the FinanceBalance table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_FinanceBalance(SchemaVersion Version)
    {
        string TableName = "FinanceBalance";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    TradeTypeId int default 0 @NOT_NULL,              -- Enum; [ReadOnlyUI]
    CurrencyId @NVARCHAR(40) @NOT_NULL,               -- Lookup; [ReadOnlyUI]
    PersonId @NVARCHAR(40) @NULL,                     -- Lookup; [ReadOnlyUI]
    CashAccountId @NVARCHAR(40) @NULL,                -- Lookup; [ReadOnlyUI]
    CompanyBankAccountId @NVARCHAR(40) @NULL,         -- Lookup; [ReadOnlyUI]

    Balance @DECIMAL DEFAULT 0 @NOT_NULL,             -- [ReadOnlyUI]

    LastMovementDate @DATE @NULL,                     -- [ReadOnlyUI]
    LastMovementId @NVARCHAR(40) @NULL,               -- Locator FinanceMovement; [ReadOnlyUI]

    CONSTRAINT CHK_{TableName}_Owner CHECK (
        (PersonId IS NOT NULL AND CashAccountId IS NULL AND CompanyBankAccountId IS NULL)
        OR (PersonId IS NULL AND CashAccountId IS NOT NULL AND CompanyBankAccountId IS NULL)
        OR (PersonId IS NULL AND CashAccountId IS NULL AND CompanyBankAccountId IS NOT NULL)
    ),

    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id),
    FOREIGN KEY (PersonId) REFERENCES Person(Id),
    FOREIGN KEY (CashAccountId) REFERENCES CashAccount(Id),
    FOREIGN KEY (CompanyBankAccountId) REFERENCES CompanyBankAccount(Id),
    FOREIGN KEY (LastMovementId) REFERENCES FinanceMovement(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the PaymentSettlement table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_PaymentSettlement(SchemaVersion Version)
    {
        string TableName = "PaymentSettlement";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    PaymentId @NVARCHAR(40) @NOT_NULL,                 -- Master
    DisplayOrder int DEFAULT 0 @NOT_NULL,

    FinanceMovementId @NVARCHAR(40) @NOT_NULL,         -- Locator PaymentSettlementFinanceMovement ClassName:tERP.Data.PaymentSettlementFinanceMovementLocator
    Amount @DECIMAL DEFAULT 0 @NOT_NULL,

    Remarks @NVARCHAR(512) @NULL,

    CONSTRAINT UQ_{TableName}_Payment_Movement UNIQUE (PaymentId, FinanceMovementId),
    CONSTRAINT CHK_{TableName}_Amount CHECK (Amount > 0),

    FOREIGN KEY (PaymentId) REFERENCES Payment(Id),
    FOREIGN KEY (FinanceMovementId) REFERENCES FinanceMovement(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the JournalEntryLine table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_JournalEntryLine(SchemaVersion Version)
    {
        string TableName = "JournalEntryLine";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    JournalEntryId @NVARCHAR(40) @NOT_NULL,          -- Master

    DisplayOrder int @NOT_NULL,

    AccountId @NVARCHAR(40) @NOT_NULL,               -- Lookup

    DebitAmount @DECIMAL DEFAULT 0 @NOT_NULL,
    CreditAmount @DECIMAL DEFAULT 0 @NOT_NULL,

    CurrencyId @NVARCHAR(40) @NULL,                  -- Lookup
    ExchangeRate @DECIMAL DEFAULT 1 @NOT_NULL,

    ReferenceNo @NVARCHAR(40) @NULL,
    Remarks @NVARCHAR(512) @NULL,

    SourceModule @NVARCHAR(64) @NULL,
    SourceTable @NVARCHAR(64) @NULL,
    SourceId @NVARCHAR(40) @NULL,

    CONSTRAINT CHK_{TableName}_DebitAmount CHECK (DebitAmount >= 0),
    CONSTRAINT CHK_{TableName}_CreditAmount CHECK (CreditAmount >= 0),

    FOREIGN KEY (JournalEntryId) REFERENCES JournalEntry(Id),
    FOREIGN KEY (AccountId) REFERENCES Account(Id),
    FOREIGN KEY (CurrencyId) REFERENCES Currency(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the AssetDepreciationLine table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_AssetDepreciationLine(SchemaVersion Version)
    {
        string TableName = "AssetDepreciationLine";
        string SqlText = $@"
CREATE TABLE {TableName} (
   Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    AssetId @NVARCHAR(40) @NOT_NULL,                  -- Master

    DepreciationDate @DATE @NOT_NULL,

    DepreciationAmount @DECIMAL DEFAULT 0 @NOT_NULL,
    AccumulatedDepreciation @DECIMAL DEFAULT 0 @NOT_NULL,
    BookValueAfter @DECIMAL DEFAULT 0 @NOT_NULL,

    JournalEntryId @NVARCHAR(40) @NULL,               -- Lookup

    Remarks @NVARCHAR(512) @NULL,

    CreatedAt @DATE_TIME @NOT_NULL,                   -- [ReadOnlyUI]
    CreatedBy @NVARCHAR(40) @NOT_NULL,                --  Lookup {DbConfig.SysAppUserTableName}; [ReadOnlyUI]

    FOREIGN KEY (AssetId) REFERENCES Asset(Id),
    FOREIGN KEY (JournalEntryId) REFERENCES JournalEntry(Id),
    FOREIGN KEY (CreatedBy) REFERENCES  {DbConfig.SysAppUserTableName}(Id)
    )
";
        Version.Tables.Add(new SchemaItem { Name = TableName, SqlText = SqlText });
    }

    /// <summary>
    /// Registers the StockTradeLine table adapted from TinyERP.
    /// </summary>
    static void RegisterTable_StockTradeLine(SchemaVersion Version)
    {
        string TableName = "StockTradeLine";
        string SqlText = $@"
CREATE TABLE {TableName} (
    Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY,

    StockTradeId @NVARCHAR(40) @NOT_NULL,               -- Master
    DisplayOrder int @NOT_NULL,

    ProductId @NVARCHAR(40) @NOT_NULL,                  -- Locator Product
    ProductCode @NVARCHAR(40) @NOT_NULL,                -- Snapshot Product.Code
    ProductName @NVARCHAR(128) @NOT_NULL,               -- Snapshot Product.Name

    WarehouseId @NVARCHAR(40) @NULL,                    -- Lookup -- optional source warehouse override

    UnitOfMeasureId @NVARCHAR(40) @NOT_NULL,            -- Lookup
    UnitOfMeasureName @NVARCHAR(40) @NOT_NULL,          -- Snapshot UnitOfMeasure.Name
    UnitRatio @DECIMAL DEFAULT 1 @NOT_NULL,             -- ratio to primary unit, ProductUnitOfMeasure.Ratio, converts line quantity to primary/base quantity

    Quantity @DECIMAL DEFAULT 0 @NOT_NULL,              -- always positive, direction is determined by StockTrade.OperationTypeId
    PrimaryQuantity @DECIMAL DEFAULT 0 @NOT_NULL,       -- Quantity * UnitRatio

    UnitCost @DECIMAL DEFAULT 0 @NOT_NULL,              -- internal stock cost per primary unit
    CostAmount @DECIMAL DEFAULT 0 @NOT_NULL,            -- PrimaryQuantity * UnitCost

    SourceTradeLineId @NVARCHAR(40) @NULL,              -- optional source commercial line
    SourceStockTradeLineId @NVARCHAR(40) @NULL,         -- optional source stock line, e.g. reversal/copy/adjustment flow

    Remarks @NVARCHAR(512) @NULL,                       -- internal line notes

    FOREIGN KEY (StockTradeId) REFERENCES StockTrade(Id),
    FOREIGN KEY (ProductId) REFERENCES Product(Id),
    FOREIGN KEY (WarehouseId) REFERENCES Warehouse(Id),
    FOREIGN KEY (UnitOfMeasureId) REFERENCES UnitOfMeasure(Id),
    FOREIGN KEY (SourceTradeLineId) REFERENCES TradeLine(Id),
    FOREIGN KEY (SourceStockTradeLineId) REFERENCES StockTradeLine(Id)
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
        RegisterTable_DocumentType(Version);
        RegisterTable_StockReservation(Version);
        RegisterTable_Account(Version);
        RegisterTable_Asset(Version);
        RegisterTable_Trade(Version);
        RegisterTable_StockTrade(Version);
        RegisterTable_StockMovement(Version);
        RegisterTable_StockCount(Version);
        RegisterTable_FinanceMovement(Version);
        RegisterTable_Payment(Version);
        RegisterTable_JournalEntry(Version);
        RegisterTable_TradeTax(Version);
        RegisterTable_TradeLine(Version);
        RegisterTable_StockBalance(Version);
        RegisterTable_StockCountLine(Version);
        RegisterTable_FinanceBalance(Version);
        RegisterTable_PaymentSettlement(Version);
        RegisterTable_JournalEntryLine(Version);
        RegisterTable_AssetDepreciationLine(Version);
        RegisterTable_TradeLineTax(Version);
        RegisterTable_StockTradeLine(Version);
        DataTableDef.ValidateIdentifier(DbConfig.SysNumberSeriesTableName);
        DataTableDef.ValidateIdentifier(DbConfig.SysAppUserTableName);
        RegisterNumberSeries(Version);
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem)
values ('{SalesOrderDataModule.DocumentTypeId}', 'SAL-ORD', 'Sales Order', {SalesDataModule.SalesType}, '{SalesOrderDataModule.FinalSeriesId}', 'SalesOrder', 1)");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem, AffectsStock, StockDirection)
select '4e2ebfb2-8446-428e-8820-b90f2ccb99f9', 'SAL-DN', 'Sales Delivery Note', {SalesDataModule.SalesType}, Id, 'SalesDeliveryNote', 1, 1, -1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'SalesDeliveryNote'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection)
select 'f67f63fe-5a5a-4573-809d-6cf7923e4c49', 'SAL-INV', 'Sales Invoice', {SalesDataModule.SalesType}, Id,
    'SalesInvoice', 1, 1, 1, 1, 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'SalesInvoice'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem, AffectsStock, StockDirection)
select 'bbe524d6-6b50-4a2d-bada-3dfe3160a24f', 'SAL-RET', 'Sales Return', {SalesDataModule.SalesType}, Id, 'SalesReturn', 1, 1, 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'SalesReturn'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection)
select '3d507ade-7f86-45d0-a6f1-b57ec29317be', 'SAL-CN', 'Sales Credit Note', {SalesDataModule.SalesType}, Id,
    'SalesCreditNote', 1, 1, -1, 1, -1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'SalesCreditNote'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection, IsCancellation, CancellationTargetId)
select 'c0d553f5-09cb-4609-ac0d-145ab2a6f98b', 'SAL-CANCEL', 'Sales Cancellation', {SalesDataModule.SalesType},
    S.Id, 'SalesCancellation', 1, 1, -1, 1, -1, 1, D.Id
from {DbConfig.SysNumberSeriesTableName} S
cross join DocumentType D
where S.Code = 'SalesCancellation' and D.Code = 'SAL-INV'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection)
select '0136a410-d0df-40fc-aa60-504ac829623a', 'CUS-REC', 'Customer Receipt', {(int)TradeType.Financial}, Id,
    'CustomerReceipt', 1, 1, 1, 1, 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'CustomerReceipt'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection, IsCancellation, CancellationTargetId)
select 'ef710bd9-0f38-496b-bbb0-367a33cda5ae', 'CUS-REC-CANCEL', 'Customer Receipt Cancellation',
    {(int)TradeType.Financial}, S.Id, 'CustomerReceiptCancellation', 1, 1, -1, 1, -1, 1, D.Id
from {DbConfig.SysNumberSeriesTableName} S
cross join DocumentType D
where S.Code = 'CustomerReceiptCancellation' and D.Code = 'CUS-REC'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem)
select 'fc82ddb7-d55e-46ae-b584-cfc3940c747d', 'PUR-ORD', 'Purchase Order', {(int)TradeType.Purchases}, Id, 'PurchaseOrder', 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'PurchaseOrder'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem, AffectsStock, StockDirection)
select '6aebe164-f719-4b2d-92d4-db70d0f0b2f3', 'PUR-DN', 'Purchase Delivery Note', {(int)TradeType.Purchases},
    Id, 'PurchaseDeliveryNote', 1, 1, 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'PurchaseDeliveryNote'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection)
select 'a15fa602-8509-4598-abad-54d5879b87bf', 'PUR-INV', 'Purchase Invoice', {(int)TradeType.Purchases}, Id,
    'PurchaseInvoice', 1, 1, -1, 1, -1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'PurchaseInvoice'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem, AffectsStock, StockDirection)
select '9f16a7c7-d001-4fc7-a527-a55adcde507c', 'PUR-RET', 'Purchase Return', {(int)TradeType.Purchases},
    Id, 'PurchaseReturn', 1, 1, -1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'PurchaseReturn'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection)
select '893f1305-c371-4595-9d99-bae1c9f76866', 'PUR-CN', 'Purchase Credit Note', {(int)TradeType.Purchases}, Id,
    'PurchaseCreditNote', 1, 1, 1, 1, 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'PurchaseCreditNote'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection, IsCancellation, CancellationTargetId)
select '93e6c1fd-0cfd-43c2-9e45-ecc48b0ea4bf', 'PUR-CANCEL', 'Purchase Cancellation', {(int)TradeType.Purchases},
    S.Id, 'PurchaseCancellation', 1, 1, 1, 1, 1, 1, D.Id
from {DbConfig.SysNumberSeriesTableName} S
cross join DocumentType D
where S.Code = 'PurchaseCancellation' and D.Code = 'PUR-INV'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection)
select '93995263-6b16-41de-ae84-4bfc377130ae', 'SUP-PAY', 'Supplier Payment', {(int)TradeType.Financial}, Id,
    'SupplierPayment', 1, 1, -1, 1, -1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'SupplierPayment'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName,
    IsSystem, AffectsFinancial, FinancialDirection, AffectsAccounting, AccountingDirection, IsCancellation, CancellationTargetId)
select '48c2872a-bdb4-478e-b213-80c4d01ee372', 'SUP-PAY-CANCEL', 'Supplier Payment Cancellation',
    {(int)TradeType.Financial}, S.Id, 'SupplierPaymentCancellation', 1, 1, 1, 1, 1, 1, D.Id
from {DbConfig.SysNumberSeriesTableName} S
cross join DocumentType D
where S.Code = 'SupplierPaymentCancellation' and D.Code = 'SUP-PAY'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem, AffectsStock)
select '3d859c85-a0d4-45ee-a313-47b6d67116c4', 'STK-TRD', 'Stock Trade', {(int)TradeType.Warehouse},
       Id, 'StockTrade', 1, 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'StockTrade'");
        Version.StatementsAfter.Add($@"
insert into DocumentType (Id, Code, Name, TradeTypeId, NumberSeriesId, ModuleName, IsSystem, AffectsStock)
select '39d544d5-936e-4852-9d8d-383b888269c3', 'STK-CNT', 'Stock Count', {(int)TradeType.Warehouse},
       Id, 'StockCount', 1, 1
from {DbConfig.SysNumberSeriesTableName}
where Code = 'StockCount'");
    }

    // ● properties
    /// <summary>
    /// Gets the schema version number.
    /// </summary>
    public override int VersionNumber => 2;
}
