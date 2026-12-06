namespace MiniErp.Desktop;

/// <summary>
/// Registers desktop form definitions for MiniErp.
/// </summary>
public static class DesktopFormRegistry
{
    /// <summary>
    /// Registers the forms shared by the MiniErp desktop clients.
    /// </summary>
    public static void RegisterForms()
    {
        TypeStore.Register(typeof(ProductForm));
        TypeStore.Register(typeof(StockTradeForm));
        TypeStore.Register(typeof(StockCountForm));
        TypeStore.Register(typeof(TradeTypeDataForm));
        TypeStore.Register(typeof(JournalEntryForm));
        TypeStore.Register(typeof(AccountForm));
        TypeStore.Register(typeof(AssetForm));
        TypeStore.Register(typeof(TaxRateForm));
        TypeStore.Register(typeof(TaxRuleForm));
        TypeStore.Register(typeof(SalesOrderForm));
        TypeStore.Register(typeof(PurchaseOrderForm));
        TypeStore.Register(typeof(PurchaseDeliveryNoteForm));
        TypeStore.Register(typeof(PurchaseInvoiceForm));
        TypeStore.Register(typeof(PurchaseCreditNoteForm));
        TypeStore.Register(typeof(PurchaseCancellationForm));
        TypeStore.Register(typeof(PurchaseReturnForm));
        TypeStore.Register(typeof(SalesDeliveryNoteForm));
        TypeStore.Register(typeof(SalesInvoiceForm));
        TypeStore.Register(typeof(CustomerReceiptForm));
        TypeStore.Register(typeof(SupplierPaymentForm));
        TypeStore.Register(typeof(SupplierPaymentCancellationForm));
        TypeStore.Register(typeof(CustomerReceiptCancellationForm));
        TypeStore.Register(typeof(SalesCreditNoteForm));
        TypeStore.Register(typeof(SalesCancellationForm));
        TypeStore.Register(typeof(SalesReturnForm));

        SystemFormDefs.RegisterAppUsers(SystemDefs.RegisterAppUsersModule()).Group = "Setup";
        SystemFormDefs.RegisterLanguages(SystemDefs.RegisterLanguagesModule());
        SystemFormDefs.RegisterSysLog(SystemDefs.RegisterSysLogModule());
        SystemFormDefs.RegisterNumberSeries(SystemDefs.RegisterNumberSeriesModule());
        DesktopRegistry.AddForm("Country", TitleKey: "Countries", Module: "Country", Group: "Setup");
        DesktopRegistry.AddForm("Currency", TitleKey: "Currencies", Module: "Currency", Group: "Setup");
        DesktopRegistry.AddForm("CustomerCategory", TitleKey: "Customer Categories", Module: "CustomerCategory", Group: "Sales");
        DesktopRegistry.AddForm("TaxProductGroup", TitleKey: "Product Tax Groups", Module: "TaxProductGroup", Group: "Accounting");
        DesktopRegistry.AddForm("Category", TitleKey: "Product Categories", Module: "Category", Group: "Inventory");
        DesktopRegistry.AddForm("UnitOfMeasure", TitleKey: "Units of Measure", Module: "UnitOfMeasure", Group: "Inventory");
        DesktopRegistry.AddForm("ProductAttributeGroup", TitleKey: "Product Attribute Groups", Module: "ProductAttributeGroup", Group: "Inventory");
        DesktopRegistry.AddForm("ProductGroup", TitleKey: "Product Groups", Module: "ProductGroup", Group: "Inventory");
        FormDef Product = DesktopRegistry.AddForm("Product", TitleKey: "Products", Module: "Product", Group: "Inventory");
        Product.ClassName = typeof(ProductForm).FullName;
        DesktopRegistry.AddForm("TaxOffice", TitleKey: "Tax Offices", Module: "TaxOffice", Group: "Setup");
        DesktopRegistry.AddForm("TaxBusinessGroup", TitleKey: "Business Tax Groups", Module: "TaxBusinessGroup", Group: "Accounting");
        DesktopRegistry.AddForm("PersonRoleType", TitleKey: "Person Role Types", Module: "PersonRoleType", Group: "People");
        DesktopRegistry.AddForm("ContactType", TitleKey: "Contact Types", Module: "ContactType", Group: "Setup");
        DesktopRegistry.AddForm("Person", TitleKey: "People", Module: "Person", Group: "People");
        DesktopRegistry.AddForm("Bank", TitleKey: "Banks", Module: "Bank", Group: "Setup");
        DesktopRegistry.AddForm("Company", TitleKey: "Companies", Module: "Company", Group: "Company");
        DesktopRegistry.AddForm("Warehouse", TitleKey: "Warehouses", Module: "Warehouse", Group: "Inventory");
        DesktopRegistry.AddForm("PaymentTerm", TitleKey: "Payment Terms", Module: "PaymentTerm", Group: "Sales");
        DesktopRegistry.AddForm("PaymentMethod", TitleKey: "Payment Methods", Module: "PaymentMethod", Group: "Sales");
        DesktopRegistry.AddForm("CostCenter", TitleKey: "Cost Centers", Module: "CostCenter", Group: "Company");
        DesktopRegistry.AddForm("Project", TitleKey: "Projects", Module: "Project", Group: "Projects");
        DesktopRegistry.AddForm("PriceListType", TitleKey: "Price List Types", Module: "PriceListType", Group: "Sales");
        DesktopRegistry.AddForm("TaxJurisdiction", TitleKey: "Tax Jurisdictions", Module: "TaxJurisdiction", Group: "Accounting");
        FormDef SalesOrder = DesktopRegistry.AddForm("SalesOrder", TitleKey: "Sales Orders", Module: "SalesOrder", Group: "Sales");
        SalesOrder.ClassName = typeof(SalesOrderForm).FullName;
        FormDef SalesDeliveryNote = DesktopRegistry.AddForm("SalesDeliveryNote", TitleKey: "Sales Delivery Notes", Module: "SalesDeliveryNote", Group: "Sales");
        SalesDeliveryNote.ClassName = typeof(SalesDeliveryNoteForm).FullName;
        FormDef SalesInvoice = DesktopRegistry.AddForm("SalesInvoice", TitleKey: "Sales Invoices", Module: "SalesInvoice", Group: "Sales");
        SalesInvoice.ClassName = typeof(SalesInvoiceForm).FullName;
        FormDef SalesReturn = DesktopRegistry.AddForm("SalesReturn", TitleKey: "Sales Returns", Module: "SalesReturn", Group: "Sales");
        SalesReturn.ClassName = typeof(SalesReturnForm).FullName;
        FormDef SalesCreditNote = DesktopRegistry.AddForm("SalesCreditNote", TitleKey: "Sales Credit Notes", Module: "SalesCreditNote", Group: "Sales");
        SalesCreditNote.ClassName = typeof(SalesCreditNoteForm).FullName;
        FormDef SalesCancellation = DesktopRegistry.AddForm("SalesCancellation", TitleKey: "Sales Cancellations", Module: "SalesCancellation", Group: "Sales");
        SalesCancellation.ClassName = typeof(SalesCancellationForm).FullName;
        FormDef Receipt = DesktopRegistry.AddForm("CustomerReceipt", TitleKey: "Customer Receipts", Module: "CustomerReceipt", Group: "Finance");
        Receipt.ClassName = typeof(CustomerReceiptForm).FullName;
        FormDef ReceiptCancellation = DesktopRegistry.AddForm("CustomerReceiptCancellation", TitleKey: "Customer Receipt Cancellations",
            Module: "CustomerReceiptCancellation", Group: "Finance");
        ReceiptCancellation.ClassName = typeof(CustomerReceiptCancellationForm).FullName;
        FormDef PurchaseOrder = DesktopRegistry.AddForm("PurchaseOrder", TitleKey: "Purchase Orders", Module: "PurchaseOrder", Group: "Purchases");
        PurchaseOrder.ClassName = typeof(PurchaseOrderForm).FullName;
        FormDef PurchaseDelivery = DesktopRegistry.AddForm("PurchaseDeliveryNote", TitleKey: "Purchase Delivery Notes",
            Module: "PurchaseDeliveryNote", Group: "Purchases");
        PurchaseDelivery.ClassName = typeof(PurchaseDeliveryNoteForm).FullName;
        FormDef PurchaseInvoice = DesktopRegistry.AddForm("PurchaseInvoice", TitleKey: "Purchase Invoices",
            Module: "PurchaseInvoice", Group: "Purchases");
        PurchaseInvoice.ClassName = typeof(PurchaseInvoiceForm).FullName;
        FormDef PurchaseReturn = DesktopRegistry.AddForm("PurchaseReturn", TitleKey: "Purchase Returns",
            Module: "PurchaseReturn", Group: "Purchases");
        PurchaseReturn.ClassName = typeof(PurchaseReturnForm).FullName;
        FormDef PurchaseCreditNote = DesktopRegistry.AddForm("PurchaseCreditNote", TitleKey: "Purchase Credit Notes",
            Module: "PurchaseCreditNote", Group: "Purchases");
        PurchaseCreditNote.ClassName = typeof(PurchaseCreditNoteForm).FullName;
        FormDef PurchaseCancellation = DesktopRegistry.AddForm("PurchaseCancellation", TitleKey: "Purchase Cancellations",
            Module: "PurchaseCancellation", Group: "Purchases");
        PurchaseCancellation.ClassName = typeof(PurchaseCancellationForm).FullName;
        FormDef SupplierPayment = DesktopRegistry.AddForm("SupplierPayment", TitleKey: "Supplier Payments", Module: "SupplierPayment", Group: "Finance");
        SupplierPayment.ClassName = typeof(SupplierPaymentForm).FullName;
        FormDef SupplierCancellation = DesktopRegistry.AddForm("SupplierPaymentCancellation", TitleKey: "Supplier Payment Cancellations",
            Module: "SupplierPaymentCancellation", Group: "Finance");
        SupplierCancellation.ClassName = typeof(SupplierPaymentCancellationForm).FullName;
        FormDef StockTrade = DesktopRegistry.AddForm("StockTrade", TitleKey: "Stock Transactions", Module: "StockTrade", Group: "Inventory");
        StockTrade.ClassName = typeof(StockTradeForm).FullName;
        FormDef StockCount = DesktopRegistry.AddForm("StockCount", TitleKey: "Stock Counts", Module: "StockCount", Group: "Inventory");
        StockCount.ClassName = typeof(StockCountForm).FullName;
        DesktopRegistry.AddForm("StockBalance", TitleKey: "Stock Balances", Module: "StockBalance", Group: "Inventory", IsReadOnly: true);
        DesktopRegistry.AddForm("StockMovement", TitleKey: "Stock Movements", Module: "StockMovement",
            ClassName: typeof(TradeTypeDataForm).FullName, Group: "Inventory", IsReadOnly: true);
        DesktopRegistry.AddForm("StockReservation", TitleKey: "Stock Reservations", Module: "StockReservation", Group: "Inventory", IsReadOnly: true);
        DesktopRegistry.AddForm("FinanceBalance", TitleKey: "Finance Balances", Module: "FinanceBalance",
            ClassName: typeof(TradeTypeDataForm).FullName, Group: "Finance", IsReadOnly: true);
        DesktopRegistry.AddForm("FinanceMovement", TitleKey: "Finance Movements", Module: "FinanceMovement",
            ClassName: typeof(TradeTypeDataForm).FullName, Group: "Finance", IsReadOnly: true);
        DesktopRegistry.AddForm("AssetCategory", TitleKey: "Asset Categories", Module: "AssetCategory", Group: "Assets");
        DesktopRegistry.AddForm("AssetLocation", TitleKey: "Asset Locations", Module: "AssetLocation", Group: "Assets");
        DesktopRegistry.AddForm("AssetDepreciationMethod", TitleKey: "Asset Depreciation Methods",
            Module: "AssetDepreciationMethod", Group: "Assets");
        DesktopRegistry.AddForm("Asset", TitleKey: "Assets", Module: "Asset",
            ClassName: typeof(AssetForm).FullName, Group: "Assets", IsReadOnly: false);
        DesktopRegistry.AddForm("FixedAsset", TitleKey: "Fixed Assets", Module: "FixedAsset", Group: "Assets");
        DesktopRegistry.AddForm("Carrier", TitleKey: "Carriers", Module: "Carrier", Group: "Purchases");
        DesktopRegistry.AddForm("DiscountCategory", TitleKey: "Discount Categories", Module: "DiscountCategory", Group: "Sales");
        DesktopRegistry.AddForm("ExpenseCategory", TitleKey: "Expense Categories", Module: "ExpenseCategory", Group: "Accounting");
        DesktopRegistry.AddForm("ProductBrand", TitleKey: "Product Brands", Module: "ProductBrand", Group: "Inventory");
        DesktopRegistry.AddForm("SalesPerson", TitleKey: "Salespeople", Module: "SalesPerson", Group: "Sales");
        DesktopRegistry.AddForm("SupplierCategory", TitleKey: "Supplier Categories", Module: "SupplierCategory", Group: "Purchases");
        DesktopRegistry.AddForm("StockReason", TitleKey: "Stock Reasons", Module: "StockReason", Group: "Inventory");
        DesktopRegistry.AddForm("CashAccount", TitleKey: "Cash Accounts", Module: "CashAccount", Group: "Finance");
        DesktopRegistry.AddForm("FiscalYear", TitleKey: "Fiscal Years", Module: "FiscalYear", Group: "Company");
        DesktopRegistry.AddForm("PriceList", TitleKey: "Price Lists", Module: "PriceList", Group: "Sales");
        DesktopRegistry.AddForm("ProductDimension", TitleKey: "Product Dimensions", Module: "ProductDimension", Group: "Inventory");
        DesktopRegistry.AddForm("TaxClause", TitleKey: "Tax Clauses", Module: "TaxClause", Group: "Accounting");
        DesktopRegistry.AddForm("TaxRate", TitleKey: "Tax Rates", Module: "TaxRate",
            ClassName: typeof(TaxRateForm).FullName, Group: "Setup", IsReadOnly: false);
        DesktopRegistry.AddForm("TaxRule", TitleKey: "Tax Rules", Module: "TaxRule",
            ClassName: typeof(TaxRuleForm).FullName, Group: "Accounting", IsReadOnly: false);
        DesktopRegistry.AddForm("DocumentType", TitleKey: "Document Types", Module: "DocumentType",
            ClassName: typeof(TradeTypeDataForm).FullName, Group: "Documents", IsReadOnly: false);
        DesktopRegistry.AddForm("Account", TitleKey: "Accounts", Module: "Account",
            ClassName: typeof(AccountForm).FullName, Group: "Accounting", IsReadOnly: false);
        DesktopRegistry.AddForm("JournalEntry", TitleKey: "Journal Entries", Module: "JournalEntry",
            ClassName: typeof(JournalEntryForm).FullName, Group: "Accounting", IsReadOnly: false);
        DesktopRegistry.Forms.UpdateReferences();
    }
}
