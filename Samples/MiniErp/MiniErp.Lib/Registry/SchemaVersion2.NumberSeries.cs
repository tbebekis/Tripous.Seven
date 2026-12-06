namespace MiniErp.Lib;

public partial class SchemaVersion2
{
    /// <summary>
    /// Registers the TinyERP numbering series using Seven pattern tokens.
    /// </summary>
    static void RegisterNumberSeries(SchemaVersion Version)
    {
        string Table = DbConfig.SysNumberSeriesTableName;
        DataTableDef.ValidateIdentifier(Table);
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'Asset', 'Asset', 'AST-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'CustomerReceipt', 'CustomerReceipt', 'CREC-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'CustomerReceiptCancellation', 'CustomerReceiptCancellation', 'CREC-CANCEL-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-CustomerReceipt', 'DRAFT-CustomerReceipt', 'DRAFT-CREC-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-CustomerReceiptCancellation', 'DRAFT-CustomerReceiptCancellation', 'DRAFT-CREC-CANCEL-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-JournalEntry', 'DRAFT-JournalEntry', 'DRAFT-JE-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-PurchaseCancellation', 'DRAFT-PurchaseCancellation', 'DRAFT-PCAN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-PurchaseCreditNote', 'DRAFT-PurchaseCreditNote', 'DRAFT-PCN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-PurchaseDeliveryNote', 'DRAFT-PurchaseDeliveryNote', 'DRAFT-PDN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-PurchaseInvoice', 'DRAFT-PurchaseInvoice', 'DRAFT-PINV-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-PurchaseOrder', 'DRAFT-PurchaseOrder', 'DRAFT-PO-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-PurchaseReturn', 'DRAFT-PurchaseReturn', 'DRAFT-PRET-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-SalesCancellation', 'DRAFT-SalesCancellation', 'DRAFT-SCAN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-SalesCreditNote', 'DRAFT-SalesCreditNote', 'DRAFT-SCN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-SalesDeliveryNote', 'DRAFT-SalesDeliveryNote', 'DRAFT-SDN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-SalesInvoice', 'DRAFT-SalesInvoice', 'DRAFT-SINV-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{SalesOrderDataModule.DraftSeriesId}', 'DRAFT-SalesOrder', 'DRAFT-SalesOrder', 'DRAFT-SO-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-SalesReturn', 'DRAFT-SalesReturn', 'DRAFT-SRET-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-StockCount', 'DRAFT-StockCount', 'DRAFT-SC-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-StockTrade', 'DRAFT-StockTrade', 'DRAFT-STK-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-SupplierPayment', 'DRAFT-SupplierPayment', 'DRAFT-SPAY-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'DRAFT-SupplierPaymentCancellation', 'DRAFT-SupplierPaymentCancellation', 'DRAFT-SPAY-CANCEL-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'JournalEntry', 'JournalEntry', 'JE-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'PurchaseCancellation', 'PurchaseCancellation', 'PCAN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'PurchaseCreditNote', 'PurchaseCreditNote', 'PCN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'PurchaseDeliveryNote', 'PurchaseDeliveryNote', 'PDN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'PurchaseInvoice', 'PurchaseInvoice', 'PINV-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'PurchaseOrder', 'PurchaseOrder', 'PO-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'PurchaseReturn', 'PurchaseReturn', 'PRET-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SalesCancellation', 'SalesCancellation', 'SCAN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SalesCreditNote', 'SalesCreditNote', 'SCN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SalesDeliveryNote', 'SalesDeliveryNote', 'SDN-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SalesInvoice', 'SalesInvoice', 'SINV-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{SalesOrderDataModule.FinalSeriesId}', 'SalesOrder', 'SalesOrder', 'SO-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SalesReturn', 'SalesReturn', 'SRET-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'StockCount', 'StockCount', 'SC-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'StockTrade', 'StockTrade', 'STK-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SupplierPayment', 'SupplierPayment', 'SPAY-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
        Version.StatementsAfter.Add($@"
insert into {Table} (Id, Code, Name, Pattern, ResetPeriodId, NextNumber, LastResetValue, IsActive)
values ('{Guid.NewGuid():D}', 'SupplierPaymentCancellation', 'SupplierPaymentCancellation', 'SPAY-CANCEL-{{YYYY}}-{{XXXXXX}}', 0, 1, null, 1)");
    }
}
