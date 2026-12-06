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
        Summary.AddString("TaxRuleId", MaxLength: 40, Flags: FieldFlags.Required);
        Summary.AddString("TaxRateId", MaxLength: 40, Flags: FieldFlags.Required);
        Summary.AddDecimal("TaxRatePercent", Decimals: 4);
        Summary.AddDecimal("TaxableAmount", Decimals: 4);
        Summary.AddDecimal("TaxAmount", Decimals: 4);
        Summary.AddDecimal("TotalAmount", Decimals: 4);

        TableDef Components = Lines.AddDetail("TradeLineTax", "Id", "TradeLineId");
        Components.IsUiVisible = false;
        Components.AddId();
        Components.AddString("TradeLineId", MaxLength: 40, Flags: FieldFlags.Required);
        Components.AddString("TaxRuleId", MaxLength: 40, Flags: FieldFlags.Required);
        Components.AddString("TaxRateId", MaxLength: 40, Flags: FieldFlags.Required);
        Components.AddString("TaxJurisdictionId", MaxLength: 40, Flags: FieldFlags.Required);
        Components.AddString("TaxClauseId", MaxLength: 40);
        Components.AddInteger("SequenceNo");
        Components.AddInteger("TaxCalculationTypeId");
        Components.AddDecimal("TaxRatePercent", Decimals: 4);
        Components.AddDecimal("TaxableAmount", Decimals: 4);
        Components.AddDecimal("TaxAmount", Decimals: 4);
        Components.AddBoolean("IsExempt");
        Components.AddBoolean("IsReverseCharge");
        Components.AddString("TaxClauseText", MaxLength: 512);
    }

    /// <summary>
    /// Registers the shared trade descriptor for sales and purchase documents.
    /// </summary>
    static void RegisterTradeDocument(string Name, string Title, Type ModuleClass, string DocumentCode, bool AffectsStock, bool Purchase = false)
    {
        string Partner = Purchase ? "Supplier" : "Customer";
        string SqlText = $@"
select T.Id, T.Code, T.TradeDate, T.DeliveryDate, T.ExternalRef,
       P.Name as {Partner}, C.Code as Currency, T.LinesAmount,
       T.TradeStatusId as Status
from Trade T
join DocumentType D on D.Id = T.DocumentTypeId
join Person P on P.Id = T.PersonId
join Currency C on C.Id = T.CurrencyId
where D.Code = '{DocumentCode}'
order by T.TradeDate desc, T.Code";
        ModuleDef Module = DataRegistry.AddModule(Name, TitleKey: Title,
            ClassName: ModuleClass.FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-" + Name;
        TableDef Table = Module.Table;
        Table.Name = "Trade";
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("TradeStatusId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddBoolean("IsCancelled", Flags: FieldFlags.Hidden).SetDefaultValue("false");
        Table.AddString("SourceId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("CancelsTradeId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI);
        Table.AddDate("TradeDate", TitleKey: Name.EndsWith("Order", StringComparison.Ordinal) ? "Order Date" : "Document Date", Flags: FieldFlags.Required);
        Table.AddDate("DeliveryDate");
        Table.AddDecimal("ExchangeRate", Flags: FieldFlags.Hidden).SetDefaultValue("1");
        Table.AddDate("PostingDate", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("TaxBusinessGroupId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("OriginTaxJurisdictionId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("DestinationTaxJurisdictionId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("PersonId", MaxLength: 40, TitleKey: Partner, Flags: FieldFlags.Required).Locator = Partner;
        TableDef PartnerTable = Table.AddJoin("PersonId", "Person", Partner, "Id");
        PartnerTable.AddString("Code", MaxLength: 40);
        PartnerTable.AddString("Name", MaxLength: 96);
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Currency";
        Table.AddString("WarehouseId", MaxLength: 40).LookupSource = "Warehouse";
        Table.AddString("PriceListTypeId", MaxLength: 40).LookupSource = "PriceListType";
        Table.AddString("PaymentMethodId", MaxLength: 40).LookupSource = "PaymentMethod";
        Table.AddString("PaymentTermId", MaxLength: 40).LookupSource = "PaymentTerm";
        Table.AddString("BranchId", MaxLength: 40).LookupSource = "CompanyBranch";
        Table.AddString("ProjectId", MaxLength: 40).LookupSource = "Project";
        Table.AddString("CostCenterId", MaxLength: 40).LookupSource = "CostCenter";
        Table.AddString("ExternalRef", MaxLength: 96, TitleKey: "Reference");
        Table.FieldGroups.AddRange(["Billing", "Shipping"]);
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
        Table.AddDecimal("LinesAmount", Decimals: 4, TitleKey: "Subtotal", Flags: FieldFlags.ReadOnlyUI);
        Table.AddDecimal("DiscountPercent", Decimals: 4, TitleKey: "Discount %").SetDefaultValue("0");
        Table.AddDecimal("DiscountAmount", Decimals: 4).SetDefaultValue("0");
        Table.AddDecimal("NetAmount", Flags: FieldFlags.Hidden);
        Table.AddDecimal("TaxAmount", Decimals: 4, TitleKey: "Tax", Flags: FieldFlags.ReadOnlyUI);
        Table.AddDecimal("TotalAmount", Decimals: 4, TitleKey: "Total", Flags: FieldFlags.ReadOnlyUI);
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddDateTime("ModifiedAt", Flags: FieldFlags.Hidden);
        Table.AddString("ModifiedBy", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.Memo).SetLargeMemo();

        TableDef Lines = Table.AddDetail("TradeLine", "Id", "TradeId");
        Lines.AddId();
        Lines.AddString("TradeId", MaxLength: 40, Flags: FieldFlags.Required);
        Lines.AddString("SourceTradeLineId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddString("WarehouseId", MaxLength: 40, Flags: AffectsStock ? FieldFlags.None : FieldFlags.Hidden).LookupSource = "Warehouse";
        Lines.AddString("UnitOfMeasureId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddString("UnitOfMeasureName", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddDecimal("UnitRatio", Flags: FieldFlags.Hidden).SetDefaultValue("1");
        Lines.AddDecimal("PrimaryUnitQuantity", Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("CreditedQuantity", Decimals: 4, Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("ReturnedQuantity", Decimals: 4, Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("InvoicedQuantity", Decimals: 4, Flags: FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddDecimal("ExecutedQuantity", Decimals: 4, Flags: Name.EndsWith("Order", StringComparison.Ordinal) ? FieldFlags.ReadOnlyUI : FieldFlags.Hidden).SetDefaultValue("0");
        Lines.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required).SetDefaultValue("0");
        Lines.AddInteger("LineTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required).SetDefaultValue("1");
        Lines.AddString("ProductId", MaxLength: 40, TitleKey: "Product", Flags: FieldFlags.Required).Locator = "Product";
        TableDef Product = Lines.AddJoin("ProductId", "Product", "Product", "Id");
        Product.AddString("Code", MaxLength: 40);
        Product.AddString("Name", MaxLength: 96);
        Lines.AddString("ProductCode", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddString("ProductName", MaxLength: 128, Flags: FieldFlags.Hidden);
        Lines.AddString("Description", MaxLength: 256);
        Lines.AddDecimal("Quantity", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("1");
        Lines.AddDecimal("UnitPrice", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("0");
        Lines.AddDecimal("GrossAmount", Decimals: 4, TitleKey: "Amount", Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("DiscountPercent", Decimals: 4, TitleKey: "Discount %").SetDefaultValue("0");
        Lines.AddDecimal("DiscountAmount", Decimals: 4).SetDefaultValue("0");
        Lines.AddDecimal("DocumentDiscountAmount", Flags: FieldFlags.Hidden);
        Lines.AddDecimal("NetAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("NetUnitPrice", Flags: FieldFlags.Hidden);
        Lines.AddString("TaxProductGroupId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Lines.AddDecimal("TaxPercent", Flags: FieldFlags.Hidden);
        Lines.AddBoolean("IsTaxExempt", Flags: FieldFlags.Hidden);
        Lines.AddBoolean("IsReverseCharge", Flags: FieldFlags.Hidden);
        Lines.AddDecimal("TaxAmount", Decimals: 4, TitleKey: "Tax", Flags: FieldFlags.ReadOnlyUI);
        Lines.AddDecimal("TotalAmount", Decimals: 4, TitleKey: "Total", Flags: FieldFlags.ReadOnlyUI);
        RegisterTaxDetails(Table, Lines);

        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeDate", FieldName: "TradeDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter(Partner, FieldName: Partner, FilterDataType: DataFieldType.String);
        Select.ColumnTypes["TradeDate"] = DataColumnType.Date;
        Select.ColumnTypes["DeliveryDate"] = DataColumnType.Date;
        Select.ColumnTypes["LinesAmount"] = DataColumnType.Decimal;
    }

    // ● public
    /// <summary>
    /// Registers the sales order and delivery note modules.
    /// </summary>
    public override void RegisterModules()
    {
        RegisterTradeDocument("SalesOrder", "Sales Orders", typeof(SalesOrderDataModule), "SAL-ORD", AffectsStock: false);
        RegisterTradeDocument("SalesDeliveryNote", "Sales Delivery Notes", typeof(SalesDeliveryNoteDataModule), "SAL-DN", AffectsStock: true);
        RegisterTradeDocument("SalesInvoice", "Sales Invoices", typeof(SalesInvoiceDataModule), "SAL-INV", AffectsStock: false);
        RegisterTradeDocument("SalesCreditNote", "Sales Credit Notes", typeof(SalesCreditNoteDataModule), "SAL-CN", AffectsStock: false);
        RegisterTradeDocument("SalesCancellation", "Sales Cancellations", typeof(SalesCancellationDataModule), "SAL-CANCEL", AffectsStock: false);
        RegisterTradeDocument("SalesReturn", "Sales Returns", typeof(SalesReturnDataModule), "SAL-RET", AffectsStock: true);
        RegisterTradeDocument("PurchaseOrder", "Purchase Orders", typeof(PurchaseOrderDataModule), "PUR-ORD", AffectsStock: false, Purchase: true);
        RegisterTradeDocument("PurchaseDeliveryNote", "Purchase Delivery Notes", typeof(PurchaseDeliveryNoteDataModule), "PUR-DN", AffectsStock: true, Purchase: true);
        RegisterTradeDocument("PurchaseInvoice", "Purchase Invoices", typeof(PurchaseInvoiceDataModule), "PUR-INV", AffectsStock: false, Purchase: true);
        RegisterTradeDocument("PurchaseReturn", "Purchase Returns", typeof(PurchaseReturnDataModule), "PUR-RET", AffectsStock: true, Purchase: true);
        RegisterTradeDocument("PurchaseCreditNote", "Purchase Credit Notes", typeof(PurchaseCreditNoteDataModule), "PUR-CN", AffectsStock: false, Purchase: true);
        RegisterTradeDocument("PurchaseCancellation", "Purchase Cancellations", typeof(PurchaseCancellationDataModule), "PUR-CANCEL", AffectsStock: false, Purchase: true);
        RegisterPayment("CustomerReceipt", "Customer Receipts", "CUS-REC", "Customer");
        RegisterPayment("CustomerReceiptCancellation", "Customer Receipt Cancellations", "CUS-REC-CANCEL", "Customer");
        RegisterPayment("SupplierPayment", "Supplier Payments", "SUP-PAY", "Supplier");
        RegisterPayment("SupplierPaymentCancellation", "Supplier Payment Cancellations", "SUP-PAY-CANCEL", "Supplier");
        RegisterStockTrade();
        RegisterStockCount();
    }
}
