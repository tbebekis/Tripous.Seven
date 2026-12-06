namespace MiniErp.Lib;

/// <summary>
/// Posts invoices and records invoiced quantities on their source delivery notes.
/// </summary>
[TypeStore]
public sealed class SalesInvoiceDataModule : SalesDataModule
{
    /// <summary>
    /// Updates the delivery note and posts the customer balance and journal entry.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        if (!CurrentRow.IsNull("SourceId"))
        {
            UpdateSourceQuantities(Transaction, "SAL-DN", "InvoicedQuantity");
        }
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Creates a draft for the quantities that have not yet been credited.
    /// </summary>
    public SalesCreditNoteDataModule CreateCreditNote()
    {
        return (SalesCreditNoteDataModule)CreateTransformedDocument("SalesCreditNote", "CreditedQuantity");
    }

    /// <summary>
    /// Creates a cancellation draft for the entire posted invoice.
    /// </summary>
    public SalesCancellationDataModule CreateCancellation()
    {
        return (SalesCancellationDataModule)CreateInvoiceCancellation("SalesCancellation");
    }

    /// <summary>
    /// Creates a receipt draft for the open amount of this invoice.
    /// </summary>
    public PaymentDataModule CreateCustomerReceipt()
    {
        return CreateInvoicePayment("CustomerReceipt");
    }

    /// <summary>
    /// Indicates whether the invoice has an open amount to receive.
    /// </summary>
    public bool CanCreateCustomerReceipt => HasOpenInvoiceAmount;

    /// <summary>
    /// Indicates whether any invoice quantity can be credited.
    /// </summary>
    public bool CanCreateCreditNote => CanTransformQuantity("CreditedQuantity");

    /// <summary>
    /// Indicates whether the entire invoice can be cancelled.
    /// </summary>
    public bool CanCreateCancellation => CanCancelInvoice;

    /// <summary>
    /// Resolves the installed sales invoice type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("SAL-INV");
}
