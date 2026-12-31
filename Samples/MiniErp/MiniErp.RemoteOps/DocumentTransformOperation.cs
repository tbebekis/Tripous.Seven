namespace MiniErp.RemoteOps;

/// <summary>
/// Prepares a draft using one of the MiniErp document transformations.
/// </summary>
[RemoteOperation("Document.Transform")]
public sealed class DocumentTransformOperation : DataModuleRemoteOperation
{
    /// <summary>
    /// Loads the source document and returns the unsaved target packet.
    /// </summary>
    protected override RemoteResponse ExecuteModule(RemoteRequest Request, DataModule Module)
    {
        if (Module is not DocumentDataModule Source)
        {
            throw new InvalidOperationException("The selected module does not support document transformations.");
        }

        string Id = GetStringParam(Request, "Id");
        string Target = GetStringParam(Request, "TargetModuleName");
        ArgumentException.ThrowIfNullOrWhiteSpace(Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(Target);
        if (!DataRegistry.Modules.Get(Target).CanAccess(UserContext?.CurrentUser))
        {
            throw new InvalidOperationException($"Access to module '{Target}' is denied.");
        }
        if (!Source.Edit(Id))
        {
            throw new KeyNotFoundException($"Document '{Id}' was not found in module '{Module.Name}'.");
        }

        DocumentDataModule Draft = (Source, Target.ToUpperInvariant()) switch
        {
            (SalesOrderDataModule Order, "SALESDELIVERYNOTE") => Order.CreateDeliveryNote(),
            (SalesDeliveryNoteDataModule Delivery, "SALESINVOICE") => Delivery.CreateInvoice(),
            (SalesDeliveryNoteDataModule Delivery, "SALESRETURN") => Delivery.CreateReturn(),
            (SalesInvoiceDataModule Invoice, "CUSTOMERRECEIPT") => Invoice.CreateCustomerReceipt(),
            (SalesInvoiceDataModule Invoice, "SALESCREDITNOTE") => Invoice.CreateCreditNote(),
            (SalesInvoiceDataModule Invoice, "SALESCANCELLATION") => Invoice.CreateCancellation(),
            (PurchaseOrderDataModule Order, "PURCHASEDELIVERYNOTE") => Order.CreateDeliveryNote(),
            (PurchaseDeliveryNoteDataModule Delivery, "PURCHASEINVOICE") => Delivery.CreateInvoice(),
            (PurchaseDeliveryNoteDataModule Delivery, "PURCHASERETURN") => Delivery.CreateReturn(),
            (PurchaseInvoiceDataModule Invoice, "SUPPLIERPAYMENT") => Invoice.CreateSupplierPayment(),
            (PurchaseInvoiceDataModule Invoice, "PURCHASECREDITNOTE") => Invoice.CreateCreditNote(),
            (PurchaseInvoiceDataModule Invoice, "PURCHASECANCELLATION") => Invoice.CreateCancellation(),
            (PaymentDataModule { Name: "CustomerReceipt" } Receipt, "CUSTOMERRECEIPTCANCELLATION") => Receipt.CreateCancellation(),
            (PaymentDataModule { Name: "SupplierPayment" } Payment, "SUPPLIERPAYMENTCANCELLATION") => Payment.CreateCancellation(),
            (StockTradeDataModule Stock, "STOCKTRADE") => Stock.CreateCancellation(),
            _ => throw new InvalidOperationException($"Module '{Source.Name}' cannot create a '{Target}' draft.")
        };
        return CreateDataModuleResponse(new JsonDataModule(Draft));
    }
}
