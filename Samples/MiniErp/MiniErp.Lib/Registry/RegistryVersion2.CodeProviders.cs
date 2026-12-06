namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers codeproviders for this version.
    /// </summary>
    public override void RegisterCodeProviders()
    {
        DataRegistry.AddOrUpdateCodeProvider(SalesOrderDataModule.DraftSeriesCode);
        DataRegistry.AddOrUpdateCodeProvider("SalesOrder");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-SalesDeliveryNote");
        DataRegistry.AddOrUpdateCodeProvider("SalesDeliveryNote");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-SalesInvoice");
        DataRegistry.AddOrUpdateCodeProvider("SalesInvoice");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-SalesCreditNote");
        DataRegistry.AddOrUpdateCodeProvider("SalesCreditNote");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-SalesCancellation");
        DataRegistry.AddOrUpdateCodeProvider("SalesCancellation");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-SalesReturn");
        DataRegistry.AddOrUpdateCodeProvider("SalesReturn");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-CustomerReceipt");
        DataRegistry.AddOrUpdateCodeProvider("CustomerReceipt");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-CustomerReceiptCancellation");
        DataRegistry.AddOrUpdateCodeProvider("CustomerReceiptCancellation");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-PurchaseOrder");
        DataRegistry.AddOrUpdateCodeProvider("PurchaseOrder");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-PurchaseDeliveryNote");
        DataRegistry.AddOrUpdateCodeProvider("PurchaseDeliveryNote");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-PurchaseInvoice");
        DataRegistry.AddOrUpdateCodeProvider("PurchaseInvoice");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-PurchaseReturn");
        DataRegistry.AddOrUpdateCodeProvider("PurchaseReturn");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-PurchaseCreditNote");
        DataRegistry.AddOrUpdateCodeProvider("PurchaseCreditNote");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-PurchaseCancellation");
        DataRegistry.AddOrUpdateCodeProvider("PurchaseCancellation");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-SupplierPayment");
        DataRegistry.AddOrUpdateCodeProvider("SupplierPayment");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-SupplierPaymentCancellation");
        DataRegistry.AddOrUpdateCodeProvider("SupplierPaymentCancellation");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-StockTrade");
        DataRegistry.AddOrUpdateCodeProvider("StockTrade");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-StockCount");
        DataRegistry.AddOrUpdateCodeProvider("StockCount");
        DataRegistry.AddOrUpdateCodeProvider("DRAFT-JournalEntry");
        DataRegistry.AddOrUpdateCodeProvider("JournalEntry");
        DataRegistry.AddOrUpdateCodeProvider("Asset");
    }
}
