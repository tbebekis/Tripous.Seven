namespace MiniErp.Lib;

/// <summary>
/// Posts sales deliveries and records fulfilled quantities on their source orders.
/// </summary>
[TypeStore]
public sealed class SalesDeliveryNoteDataModule : SalesStockDataModule
{
    /// <summary>
    /// Updates the source order and records movements in the same posting transaction.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        CompleteSourceOrder(Transaction, "SAL-ORD");
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Creates an invoice draft from quantities still to be invoiced.
    /// </summary>
    public SalesInvoiceDataModule CreateInvoice()
    {
        return (SalesInvoiceDataModule)CreateTransformedDocument("SalesInvoice", "InvoicedQuantity");
    }

    /// <summary>
    /// Creates a return draft from quantities still available to return.
    /// </summary>
    public SalesReturnDataModule CreateReturn()
    {
        return (SalesReturnDataModule)CreateTransformedDocument("SalesReturn", "ReturnedQuantity");
    }

    /// <summary>
    /// Indicates whether the posted delivery can still be invoiced.
    /// </summary>
    public bool CanCreateInvoice => CanTransformQuantity("InvoicedQuantity");

    /// <summary>
    /// Indicates whether the posted delivery can still be returned.
    /// </summary>
    public bool CanCreateReturn => CanTransformQuantity("ReturnedQuantity");

    /// <summary>
    /// Resolves the installed document type both for a fresh database and for existing sample data.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("SAL-DN");
}
