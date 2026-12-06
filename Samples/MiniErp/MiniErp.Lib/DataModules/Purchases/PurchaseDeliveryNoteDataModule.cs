namespace MiniErp.Lib;

/// <summary>
/// Receives purchases into stock and records quantities against the source order.
/// </summary>
[TypeStore]
public sealed class PurchaseDeliveryNoteDataModule : PurchaseStockDataModule
{
    /// <summary>
    /// Updates the source order and records stock movements in the same posting transaction.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        CompleteSourceOrder(Transaction, "PUR-ORD");
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Creates an invoice draft from the quantities remaining to invoice.
    /// </summary>
    public PurchaseInvoiceDataModule CreateInvoice()
    {
        return (PurchaseInvoiceDataModule)CreateTransformedDocument("PurchaseInvoice", "InvoicedQuantity");
    }

    /// <summary>
    /// Creates a return draft from the quantities remaining to return.
    /// </summary>
    public PurchaseReturnDataModule CreateReturn()
    {
        return (PurchaseReturnDataModule)CreateTransformedDocument("PurchaseReturn", "ReturnedQuantity");
    }

    /// <summary>
    /// Indicates whether any received quantity can still be invoiced.
    /// </summary>
    public bool CanCreateInvoice => CanTransformQuantity("InvoicedQuantity");

    /// <summary>
    /// Indicates whether any received quantity can still be returned.
    /// </summary>
    public bool CanCreateReturn => CanTransformQuantity("ReturnedQuantity");

    /// <summary>
    /// Resolves the installed purchase delivery note type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("PUR-DN");
}
