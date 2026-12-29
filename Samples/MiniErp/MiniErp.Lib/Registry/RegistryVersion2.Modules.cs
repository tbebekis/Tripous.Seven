namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>
    /// Registers the computed tax breakdown in the document item tree.
    /// </summary>
    static void RegisterTaxDetails(TableDef Table, TableDef Lines)
    {
        TableDef Summary = Table.AddDetail("TradeTax", "Id", "TradeId");
        Summary.TitleKey = "Tax Summary";
        Summary.IsUiVisible = false;
        Summary.AddId();
        Summary.AddString("TradeId", MaxLength: 40, Flags: FieldFlags.Required);
        Summary.AddString("TaxRuleId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "TaxRule";
        Summary.AddString("TaxRateId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "TaxRate";
        Summary.AddDecimal("TaxRatePercent", Decimals: 4).SetSnapshotOf("TaxRate.TaxPercent");
        Summary.AddDecimal("TaxableAmount", Decimals: 4);
        Summary.AddDecimal("TaxAmount", Decimals: 4);
        Summary.AddDecimal("TotalAmount", Decimals: 4);

        TableDef Components = Lines.AddDetail("TradeLineTax", "Id", "TradeLineId");
        Components.IsUiVisible = false;
        Components.AddId();
        Components.AddString("TradeLineId", MaxLength: 40, Flags: FieldFlags.Required);
        Components.AddString("TaxRuleId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "TaxRule";
        Components.AddString("TaxRateId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "TaxRate";
        Components.AddString("TaxJurisdictionId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "TaxJurisdiction";
        Components.AddString("TaxClauseId", MaxLength: 40).LookupSource = "TaxClause";
        Components.AddInteger("SequenceNo");
        Components.AddInteger("TaxCalculationTypeId").LookupSource = nameof(TaxCalculationType);
        Components.AddDecimal("TaxRatePercent", Decimals: 4).SetSnapshotOf("TaxRate.TaxPercent");
        Components.AddDecimal("TaxableAmount", Decimals: 4);
        Components.AddDecimal("TaxAmount", Decimals: 4);
        Components.AddBoolean("IsExempt");
        Components.AddBoolean("IsReverseCharge");
        Components.AddString("TaxClauseText", MaxLength: 512);
    }

    /// <summary>
    /// Registers the shared trade descriptor for sales and purchase documents.
    /// </summary>
    static void RegisterTradeDocument(string Name, string Title, Type ModuleClass, string DocumentCode, bool Purchase = false)
    {
        string Partner = Purchase ? "Supplier" : "Customer";
        string SqlText = $@"
select
   Trade.Id,
   Trade.DocumentTypeId,
   Trade.Code,
   Trade.TradeTypeId,
   case
      when Trade.TradeTypeId = 0 then 'None'
      when Trade.TradeTypeId = 1 then 'Sales'
      when Trade.TradeTypeId = 2 then 'Purchases'
      when Trade.TradeTypeId = 3 then 'Warehouse'
      when Trade.TradeTypeId = 4 then 'Financial'
      when Trade.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   Trade.TradeStatusId,
   case
      when Trade.TradeStatusId = 0 then 'None'
      when Trade.TradeStatusId = 1 then 'Draft'
      when Trade.TradeStatusId = 2 then 'Posted'
      when Trade.TradeStatusId = 3 then 'Cancelled'
      when Trade.TradeStatusId = 4 then 'Completed'
      else ''
   end as TradeStatus,
   Trade.PersonId,
   Trade.WarehouseId,
   Trade.PriceListTypeId,
   Trade.CurrencyId,
   Trade.ExchangeRate,
   Trade.TradeDate,
   Trade.PostingDate,
   Trade.DeliveryDate,
   Trade.DueDate,
   Trade.TaxBusinessGroupId,
   Trade.OriginTaxJurisdictionId,
   Trade.DestinationTaxJurisdictionId,
   Trade.ExternalRef,
   Trade.SalesPersonId,
   Trade.ProjectId,
   Trade.CostCenterId,
   Trade.BranchId,
   Trade.PaymentMethodId,
   Trade.PaymentTermId,
   Trade.IsLocked,
   Trade.IsCancelled,
   Trade.BillingName,
   Trade.BillingAddressLine1,
   Trade.BillingAddressLine2,
   Trade.BillingCity,
   Trade.BillingRegion,
   Trade.BillingPostalCode,
   Trade.BillingCountryId,
   Trade.ShippingName,
   Trade.ShippingAddressLine1,
   Trade.ShippingAddressLine2,
   Trade.ShippingCity,
   Trade.ShippingRegion,
   Trade.ShippingPostalCode,
   Trade.ShippingCountryId,
   Trade.SourceId,
   Trade.CancelsTradeId,
   Trade.CancelledByTradeId,
   Trade.LinesAmount,
   Trade.DiscountPercent,
   Trade.DiscountAmount,
   Trade.DiscountReason,
   Trade.ChargesAmount,
   Trade.NetAmount,
   Trade.TaxAmount,
   Trade.TotalAmount,
   Trade.CreatedAt,
   CreatedBy.UserName as CreatedBy,
   Trade.ModifiedAt,
   ModifiedBy.UserName as ModifiedBy,
   Trade.PostedAt,
   PostedBy.UserName as PostedBy,
   Trade.CancelledAt,
   CancelledBy.UserName as CancelledBy,
   Trade.Remarks,
   Trade.Comments,
   COALESCE(DocumentType.Code, '') as DocumentType__Code,
   COALESCE(DocumentType.Name, '') as DocumentType__Name,
   COALESCE(Person.Code, '') as Person__Code,
   COALESCE(Person.Name, '') as Person__Name,
   COALESCE(Person.Title, '') as Person__Title,
   COALESCE(TaxBusinessGroup.Code, '') as TaxBusinessGroup__Code,
   COALESCE(TaxBusinessGroup.Name, '') as TaxBusinessGroup__Name,
   COALESCE(OriginTaxJurisdiction.Code, '') as OriginTaxJurisdiction__Code,
   COALESCE(OriginTaxJurisdiction.Name, '') as OriginTaxJurisdiction__Name,
   COALESCE(DestinationTaxJurisdiction.Code, '') as DestinationTaxJurisdiction__Code,
   COALESCE(DestinationTaxJurisdiction.Name, '') as DestinationTaxJurisdiction__Name,
   COALESCE(Warehouse.Code, '') as Warehouse__Code,
   COALESCE(Warehouse.Name, '') as Warehouse__Name,
   COALESCE(SalesPerson.Code, '') as SalesPerson__Code,
   COALESCE(SalesPerson.Name, '') as SalesPerson__Name,
   COALESCE(SalesPerson.Title, '') as SalesPerson__Title,
   COALESCE(Project.Code, '') as Project__Code,
   COALESCE(Project.Name, '') as Project__Name,
   COALESCE(CostCenter.Code, '') as CostCenter__Code,
   COALESCE(CostCenter.Name, '') as CostCenter__Name,
   COALESCE(Branch.Code, '') as Branch__Code,
   COALESCE(Branch.Name, '') as Branch__Name,
   COALESCE(PriceListType.Code, '') as PriceListType__Code,
   COALESCE(PriceListType.Name, '') as PriceListType__Name,
   COALESCE(Currency.Code, '') as Currency__Code,
   COALESCE(Currency.Name, '') as Currency__Name,
   COALESCE(PaymentMethod.Code, '') as PaymentMethod__Code,
   COALESCE(PaymentMethod.Name, '') as PaymentMethod__Name,
   COALESCE(PaymentTerm.Code, '') as PaymentTerm__Code,
   COALESCE(PaymentTerm.Name, '') as PaymentTerm__Name,
   COALESCE(BillingCountry.Code, '') as BillingCountry__Code,
   COALESCE(BillingCountry.Name, '') as BillingCountry__Name,
   COALESCE(ShippingCountry.Code, '') as ShippingCountry__Code,
   COALESCE(ShippingCountry.Name, '') as ShippingCountry__Name,
   COALESCE(SourceTrade.Code, '') as Source__Code,
   COALESCE(CancelsTrade.Code, '') as CancelsTrade__Code,
   COALESCE(CancelledByTrade.Code, '') as CancelledByTrade__Code
from
  Trade
    left join Trade SourceTrade on SourceTrade.Id = Trade.SourceId
    left join Trade CancelsTrade on CancelsTrade.Id = Trade.CancelsTradeId
    left join Trade CancelledByTrade on CancelledByTrade.Id = Trade.CancelledByTradeId
    left join DocumentType DocumentType on DocumentType.Id = Trade.DocumentTypeId
    left join Person Person on Person.Id = Trade.PersonId
    left join TaxBusinessGroup TaxBusinessGroup on TaxBusinessGroup.Id = Trade.TaxBusinessGroupId
    left join TaxJurisdiction OriginTaxJurisdiction on OriginTaxJurisdiction.Id = Trade.OriginTaxJurisdictionId
    left join TaxJurisdiction DestinationTaxJurisdiction on DestinationTaxJurisdiction.Id = Trade.DestinationTaxJurisdictionId
    left join Warehouse Warehouse on Warehouse.Id = Trade.WarehouseId
    left join Person SalesPerson on SalesPerson.Id = Trade.SalesPersonId
    left join Project Project on Project.Id = Trade.ProjectId
    left join CostCenter CostCenter on CostCenter.Id = Trade.CostCenterId
    left join CompanyBranch Branch on Branch.Id = Trade.BranchId
    left join PriceListType PriceListType on PriceListType.Id = Trade.PriceListTypeId
    left join Currency Currency on Currency.Id = Trade.CurrencyId
    left join PaymentMethod PaymentMethod on PaymentMethod.Id = Trade.PaymentMethodId
    left join PaymentTerm PaymentTerm on PaymentTerm.Id = Trade.PaymentTermId
    left join Country BillingCountry on BillingCountry.Id = Trade.BillingCountryId
    left join Country ShippingCountry on ShippingCountry.Id = Trade.ShippingCountryId
    left join {DbConfig.SysAppUserTableName} CreatedBy on CreatedBy.Id = Trade.CreatedBy
    left join {DbConfig.SysAppUserTableName} ModifiedBy on ModifiedBy.Id = Trade.ModifiedBy
    left join {DbConfig.SysAppUserTableName} PostedBy on PostedBy.Id = Trade.PostedBy
    left join {DbConfig.SysAppUserTableName} CancelledBy on CancelledBy.Id = Trade.CancelledBy
where DocumentType.Code = '{DocumentCode}'
";
        ModuleDef Module = DataRegistry.AddModule(Name, TitleKey: Title,
            ClassName: ModuleClass.FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-" + Name;
        TableDef Table = Module.Table;
        Table.Name = "Trade";
        Table.FieldGroups.AddRange(["Totals", "Billing", "Shipping", "Organization", "Relations", "Audit", "Notes"]);
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, TitleKey: "Document Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = "DocumentType";
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI);
        Table.AddInteger("TradeTypeId", TitleKey: "Trade Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeType);
        Table.AddInteger("TradeStatusId", TitleKey: "Trade Status", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeStatus);
        Table.AddString("PersonId", MaxLength: 40, TitleKey: Partner, Flags: FieldFlags.Required).Locator = Partner;
        TableDef PartnerTable = Table.AddJoin("PersonId", "Person", Partner, "Id");
        PartnerTable.AddString("Code", MaxLength: 40);
        PartnerTable.AddString("Name", MaxLength: 96);
        Table.AddString("WarehouseId", MaxLength: 40).LookupSource = "Warehouse";
        Table.AddString("PriceListTypeId", MaxLength: 40).LookupSource = "PriceListType";
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Currency";
        Table.AddDecimal("ExchangeRate", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("1");
        Table.AddDate("TradeDate", Flags: FieldFlags.Required);
        Table.AddDate("PostingDate", Flags: FieldFlags.ReadOnlyUI);
        Table.AddDate("DeliveryDate");
        Table.AddDate("DueDate");
        Table.AddString("TaxBusinessGroupId", MaxLength: 40).LookupSource = "TaxBusinessGroup";
        Table.AddString("OriginTaxJurisdictionId", MaxLength: 40).LookupSource = "TaxJurisdiction";
        Table.AddString("DestinationTaxJurisdictionId", MaxLength: 40).LookupSource = "TaxJurisdiction";
        Table.AddString("ExternalRef", MaxLength: 96);
        Table.AddString("SalesPersonId", MaxLength: 40, Group: "Organization", TitleKey: "Sales Person").LookupSource = "Person";
        Table.AddString("ProjectId", MaxLength: 40, Group: "Organization").LookupSource = "Project";
        Table.AddString("CostCenterId", MaxLength: 40, Group: "Organization").LookupSource = "CostCenter";
        Table.AddString("BranchId", MaxLength: 40, Group: "Organization").LookupSource = "CompanyBranch";
        Table.AddString("PaymentMethodId", MaxLength: 40).LookupSource = "PaymentMethod";
        Table.AddString("PaymentTermId", MaxLength: 40).LookupSource = "PaymentTerm";
        Table.AddBoolean("IsLocked", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("false");
        Table.AddBoolean("IsCancelled", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("false");
        foreach (string Group in new[] { "Billing", "Shipping" })
        {
            Table.AddString(Group + "Name", MaxLength: 96, Group: Group, TitleKey: "Name");
            Table.AddString(Group + "AddressLine1", MaxLength: 128, Group: Group, TitleKey: "Address Line 1");
            Table.AddString(Group + "AddressLine2", MaxLength: 128, Group: Group, TitleKey: "Address Line 2");
            Table.AddString(Group + "City", MaxLength: 64, Group: Group, TitleKey: "City");
            Table.AddString(Group + "Region", MaxLength: 64, Group: Group, TitleKey: "Region");
            Table.AddString(Group + "PostalCode", MaxLength: 20, Group: Group, TitleKey: "Postal Code");
            Table.AddString(Group + "CountryId", MaxLength: 40, Group: Group, TitleKey: "Country").LookupSource = "Country";
        }
        foreach ((string Field, string Alias, string Label) in new[]
        {
            ("SourceId", "Source", "Source Document"),
            ("CancelsTradeId", "CancelsTrade", "Cancels Document"),
            ("CancelledByTradeId", "CancelledByTrade", "Cancelled By Document")
        })
        {
            Table.AddString(Field, MaxLength: 40, TitleKey: Label, Group: "Relations", Flags: FieldFlags.ReadOnlyUI).Locator = "Trade";
            TableDef Relation = Table.AddJoin(Field, "Trade", Alias, "Id");
            Relation.AddString("Code", MaxLength: 40);
        }
        Table.AddDecimal("LinesAmount", Group: "Totals", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddDecimal("DiscountPercent", Group: "Totals", Decimals: 4).SetDefaultValue("0");
        Table.AddDecimal("DiscountAmount", Group: "Totals", Decimals: 4).SetDefaultValue("0");
        Table.AddString("DiscountReason", MaxLength: 256, Group: "Totals");
        Table.AddDecimal("ChargesAmount", Group: "Totals", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("0");
        Table.AddDecimal("NetAmount", Group: "Totals", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddDecimal("TaxAmount", Group: "Totals", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddDecimal("TotalAmount", Group: "Totals", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddDateTime("CreatedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("ModifiedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("ModifiedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("PostedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("PostedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("CancelledAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("CancelledBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddString("Remarks", MaxLength: 512, Group: "Notes", Flags: FieldFlags.Memo);
        Table.AddString("Comments", MaxLength: 512, Group: "Notes", Flags: FieldFlags.Memo);

        TableDef Lines = Table.AddDetail("TradeLine", "Id", "TradeId");
        Lines.AddId();
        Lines.AddString("TradeId", MaxLength: 40, Flags: FieldFlags.Required);
        Lines.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required).SetDefaultValue("0");
        Lines.AddInteger("LineTypeId", TitleKey: "Line Type", Flags: FieldFlags.Required).SetDefaultValue("1")
            .LookupSource = nameof(TradeLineType);
        Lines.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).Locator = "Product";
        TableDef Product = Lines.AddJoin("ProductId", "Product", "Product", "Id");
        Product.AddString("Code", MaxLength: 40);
        Product.AddString("Name", MaxLength: 96);
        Lines.AddString("ProductCode", MaxLength: 40, Flags: FieldFlags.None).SetSnapshotOf("Product.Code");
        Lines.AddString("ProductName", MaxLength: 128, Flags: FieldFlags.None).SetSnapshotOf("Product.Name");
        Lines.AddString("UnitOfMeasureId", MaxLength: 40, TitleKey: "Unit of Measure").LookupSource = "UnitOfMeasure";
        Lines.AddString("UnitOfMeasureName", MaxLength: 40, Flags: FieldFlags.Hidden).SetSnapshotOf("UnitOfMeasure.Name");
        Lines.AddDecimal("Quantity", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("1");
        Lines.AddDecimal("UnitPrice", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("0");
        Lines.AddDecimal("GrossAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("DiscountPercent", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("DiscountAmount", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("DocumentDiscountAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Lines.AddDecimal("NetAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("TaxPercent", Decimals: 4, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("TaxAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("TotalAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddString("TaxProductGroupId", MaxLength: 40).LookupSource = "TaxProductGroup";
        Lines.AddString("WarehouseId", MaxLength: 40).LookupSource = "Warehouse";
        Lines.AddString("Description", MaxLength: 256);
        Lines.AddDecimal("ExecutedQuantity", Decimals: 4, Flags: Name.EndsWith("Order", StringComparison.Ordinal) ? FieldFlags.ReadOnlyUI : FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("ReservedQuantity", Decimals: 4, Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("UnitRatio", Flags: FieldFlags.Hidden).SetDefaultValue("1");
        Lines.AddDecimal("PrimaryUnitQuantity", Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("CreditedQuantity", Decimals: 4, Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("ReturnedQuantity", Decimals: 4, Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("InvoicedQuantity", Decimals: 4, Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("NetUnitPrice", Flags: FieldFlags.Hidden);
        Lines.AddBoolean("IsTaxExempt", Flags: FieldFlags.Hidden);
        Lines.AddBoolean("IsReverseCharge", Flags: FieldFlags.Hidden);
        Lines.AddString("SourceTradeLineId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).Locator = "TradeLine";
        TableDef SourceLine = Lines.AddJoin("SourceTradeLineId", "TradeLine", "SourceTradeLine", "Id");
        SourceLine.AddString("ProductCode", MaxLength: 40);
        SourceLine.AddString("ProductName", MaxLength: 128);
        SourceLine.AddString("UnitOfMeasureName", MaxLength: 40);
        RegisterTaxDetails(Table, Lines);

        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeDate", FieldName: "TradeDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("Person__Code", FieldName: "Person__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Person__Name", FieldName: "Person__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeStatus", FieldName: "TradeStatus", FilterDataType: DataFieldType.String);
        Select.AddFilter("ExternalRef", FieldName: "ExternalRef", FilterDataType: DataFieldType.String);
        Select.AddFilter("TotalAmount", FieldName: "TotalAmount", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Source__Code", FieldName: "Source__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelsTrade__Code", FieldName: "CancelsTrade__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelledByTrade__Code", FieldName: "CancelledByTrade__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("ModifiedBy", FieldName: "ModifiedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("PostedBy", FieldName: "PostedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelledBy", FieldName: "CancelledBy", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["TradeStatusId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeStatus"] = DataColumnType.Text;
        Select.ColumnTypes["PersonId"] = DataColumnType.Text;
        Select.ColumnTypes["WarehouseId"] = DataColumnType.Text;
        Select.ColumnTypes["PriceListTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        Select.ColumnTypes["ExchangeRate"] = DataColumnType.Decimal;
        Select.ColumnTypes["TradeDate"] = DataColumnType.Date;
        Select.ColumnTypes["PostingDate"] = DataColumnType.Date;
        Select.ColumnTypes["DeliveryDate"] = DataColumnType.Date;
        Select.ColumnTypes["DueDate"] = DataColumnType.Date;
        Select.ColumnTypes["TaxBusinessGroupId"] = DataColumnType.Text;
        Select.ColumnTypes["OriginTaxJurisdictionId"] = DataColumnType.Text;
        Select.ColumnTypes["DestinationTaxJurisdictionId"] = DataColumnType.Text;
        Select.ColumnTypes["ExternalRef"] = DataColumnType.Text;
        Select.ColumnTypes["SalesPersonId"] = DataColumnType.Text;
        Select.ColumnTypes["ProjectId"] = DataColumnType.Text;
        Select.ColumnTypes["CostCenterId"] = DataColumnType.Text;
        Select.ColumnTypes["BranchId"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentMethodId"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentTermId"] = DataColumnType.Text;
        Select.ColumnTypes["IsLocked"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsCancelled"] = DataColumnType.Boolean;
        Select.ColumnTypes["BillingName"] = DataColumnType.Text;
        Select.ColumnTypes["BillingAddressLine1"] = DataColumnType.Text;
        Select.ColumnTypes["BillingAddressLine2"] = DataColumnType.Text;
        Select.ColumnTypes["BillingCity"] = DataColumnType.Text;
        Select.ColumnTypes["BillingRegion"] = DataColumnType.Text;
        Select.ColumnTypes["BillingPostalCode"] = DataColumnType.Text;
        Select.ColumnTypes["BillingCountryId"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingName"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingAddressLine1"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingAddressLine2"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingCity"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingRegion"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingPostalCode"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingCountryId"] = DataColumnType.Text;
        Select.ColumnTypes["SourceId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelsTradeId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledByTradeId"] = DataColumnType.Text;
        Select.ColumnTypes["Source__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CancelsTrade__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledByTrade__Code"] = DataColumnType.Text;
        Select.ColumnTypes["LinesAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["DiscountPercent"] = DataColumnType.Decimal;
        Select.ColumnTypes["DiscountAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["DiscountReason"] = DataColumnType.Text;
        Select.ColumnTypes["ChargesAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["NetAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["TaxAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["TotalAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["ModifiedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["ModifiedBy"] = DataColumnType.Text;
        Select.ColumnTypes["PostedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["PostedBy"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CancelledBy"] = DataColumnType.Text;
        Select.ColumnTypes["Remarks"] = DataColumnType.Text;
        Select.ColumnTypes["Comments"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Title"] = DataColumnType.Text;
        Select.ColumnTypes["TaxBusinessGroup__Code"] = DataColumnType.Text;
        Select.ColumnTypes["TaxBusinessGroup__Name"] = DataColumnType.Text;
        Select.ColumnTypes["OriginTaxJurisdiction__Code"] = DataColumnType.Text;
        Select.ColumnTypes["OriginTaxJurisdiction__Name"] = DataColumnType.Text;
        Select.ColumnTypes["DestinationTaxJurisdiction__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DestinationTaxJurisdiction__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Warehouse__Name"] = DataColumnType.Text;
        Select.ColumnTypes["SalesPerson__Code"] = DataColumnType.Text;
        Select.ColumnTypes["SalesPerson__Name"] = DataColumnType.Text;
        Select.ColumnTypes["SalesPerson__Title"] = DataColumnType.Text;
        Select.ColumnTypes["Project__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Project__Name"] = DataColumnType.Text;
        Select.ColumnTypes["CostCenter__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CostCenter__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Branch__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Branch__Name"] = DataColumnType.Text;
        Select.ColumnTypes["PriceListType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["PriceListType__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Name"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentMethod__Code"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentMethod__Name"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentTerm__Code"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentTerm__Name"] = DataColumnType.Text;
        Select.ColumnTypes["BillingCountry__Code"] = DataColumnType.Text;
        Select.ColumnTypes["BillingCountry__Name"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingCountry__Code"] = DataColumnType.Text;
        Select.ColumnTypes["ShippingCountry__Name"] = DataColumnType.Text;
    }

    // ● public
    /// <summary>
    /// Registers the sales order and delivery note modules.
    /// </summary>
    public override void RegisterModules()
    {
        RegisterTradeDocument("SalesOrder", "Sales Orders", typeof(SalesOrderDataModule), "SAL-ORD");
        RegisterTradeDocument("SalesDeliveryNote", "Sales Delivery Notes", typeof(SalesDeliveryNoteDataModule), "SAL-DN");
        RegisterTradeDocument("SalesInvoice", "Sales Invoices", typeof(SalesInvoiceDataModule), "SAL-INV");
        RegisterTradeDocument("SalesCreditNote", "Sales Credit Notes", typeof(SalesCreditNoteDataModule), "SAL-CN");
        RegisterTradeDocument("SalesCancellation", "Sales Cancellations", typeof(SalesCancellationDataModule), "SAL-CANCEL");
        RegisterTradeDocument("SalesReturn", "Sales Returns", typeof(SalesReturnDataModule), "SAL-RET");
        RegisterTradeDocument("PurchaseOrder", "Purchase Orders", typeof(PurchaseOrderDataModule), "PUR-ORD", Purchase: true);
        RegisterTradeDocument("PurchaseDeliveryNote", "Purchase Delivery Notes", typeof(PurchaseDeliveryNoteDataModule), "PUR-DN", Purchase: true);
        RegisterTradeDocument("PurchaseInvoice", "Purchase Invoices", typeof(PurchaseInvoiceDataModule), "PUR-INV", Purchase: true);
        RegisterTradeDocument("PurchaseReturn", "Purchase Returns", typeof(PurchaseReturnDataModule), "PUR-RET", Purchase: true);
        RegisterTradeDocument("PurchaseCreditNote", "Purchase Credit Notes", typeof(PurchaseCreditNoteDataModule), "PUR-CN", Purchase: true);
        RegisterTradeDocument("PurchaseCancellation", "Purchase Cancellations", typeof(PurchaseCancellationDataModule), "PUR-CANCEL", Purchase: true);
        RegisterPayment("CustomerReceipt", "Customer Receipts", "CUS-REC", "Customer");
        RegisterPayment("CustomerReceiptCancellation", "Customer Receipt Cancellations", "CUS-REC-CANCEL", "Customer");
        RegisterPayment("SupplierPayment", "Supplier Payments", "SUP-PAY", "Supplier");
        RegisterPayment("SupplierPaymentCancellation", "Supplier Payment Cancellations", "SUP-PAY-CANCEL", "Supplier");
        RegisterStockTrade();
        RegisterStockCount();
        RegisterDocumentType();
        RegisterAccount();
        RegisterAsset();
        RegisterJournalEntry();
        RegisterFinanceBalance();
        RegisterFinanceMovement();
        RegisterStockBalance();
        RegisterStockMovement();
        RegisterStockReservation();
    }
}
