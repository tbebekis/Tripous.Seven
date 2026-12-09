namespace MiniErp.Lib;

/// <summary>
/// Defines the forms, navigation groups and read-only inquiries shared by MiniErp clients.
/// </summary>
static public class MiniErpForms
{
    /// <summary>
    /// Creates the form catalog in registration order.
    /// </summary>
    static public (string Name, string Group, bool IsReadOnly)[] Create()
    {
        return
        [
            ("SysAppUsers", "System", false),
            ("SysLang", "System", false),
            ("SysLog", "System", true),
            ("SysNumberSeries", "Setup", false),
            ("SalesOrder", "Sales", false),
            ("SalesDeliveryNote", "Sales", false),
            ("SalesInvoice", "Sales", false),
            ("CustomerReceipt", "Finance", false),
            ("SalesReturn", "Sales", false),
            ("SalesCreditNote", "Sales", false),
            ("SalesCancellation", "Sales", false),
            ("CustomerReceiptCancellation", "Finance", false),
            ("PurchaseOrder", "Purchases", false),
            ("PurchaseDeliveryNote", "Purchases", false),
            ("PurchaseInvoice", "Purchases", false),
            ("SupplierPayment", "Finance", false),
            ("PurchaseReturn", "Purchases", false),
            ("PurchaseCreditNote", "Purchases", false),
            ("PurchaseCancellation", "Purchases", false),
            ("SupplierPaymentCancellation", "Finance", false),
            ("StockTrade", "Inventory", false),
            ("StockCount", "Inventory", false),
            ("StockBalance", "Inventory", true),
            ("StockMovement", "Inventory", true),
            ("StockReservation", "Inventory", true),
            ("JournalEntry", "Accounting", false),
            ("Account", "Accounting", false),
            ("FinanceBalance", "Finance", true),
            ("FinanceMovement", "Finance", true),
            ("Asset", "Assets", false),
            ("FixedAsset", "Assets", false),
            ("Person", "People", false),
            ("Product", "Inventory", false),
            ("Warehouse", "Inventory", false),
            ("Category", "Inventory", false),
            ("ProductGroup", "Inventory", false),
            ("UnitOfMeasure", "Inventory", false),
            ("PersonRoleType", "People", false),
            ("ContactType", "Setup", false),
            ("AssetCategory", "Assets", false),
            ("AssetLocation", "Assets", false),
            ("AssetDepreciationMethod", "Assets", false),
            ("DocumentType", "Setup", false),
            ("Country", "Setup", false),
            ("Currency", "Setup", false),
            ("TaxOffice", "Setup", false),
            ("TaxRate", "Setup", false),
            ("Bank", "Setup", false),
            ("Company", "Company", false),
            ("FiscalYear", "Company", false),
            ("CostCenter", "Company", false),
            ("Project", "Projects", false),
            ("CustomerCategory", "Sales", false),
            ("DiscountCategory", "Sales", false),
            ("SalesPerson", "Sales", false),
            ("PaymentTerm", "Sales", false),
            ("PaymentMethod", "Sales", false),
            ("PriceListType", "Sales", false),
            ("PriceList", "Sales", false),
            ("SupplierCategory", "Purchases", false),
            ("Carrier", "Purchases", false),
            ("ProductAttributeGroup", "Inventory", false),
            ("ProductBrand", "Inventory", false),
            ("ProductDimension", "Inventory", false),
            ("StockReason", "Inventory", false),
            ("TaxProductGroup", "Accounting", false),
            ("TaxBusinessGroup", "Accounting", false),
            ("TaxJurisdiction", "Accounting", false),
            ("TaxClause", "Accounting", false),
            ("TaxRule", "Accounting", false),
            ("ExpenseCategory", "Accounting", false),
            ("CashAccount", "Finance", false),
        ];
    }
}
