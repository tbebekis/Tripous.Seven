namespace MiniErp.Lib;

/// <summary>
/// Posts supplier invoices and records invoiced quantities on their purchase delivery notes.
/// </summary>
[TypeStore]
public sealed class PurchaseInvoiceDataModule : PurchaseDataModule
{
    /// <summary>
    /// Updates the delivery note in the transaction that creates the financial and accounting entries.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        if (!CurrentRow.IsNull("SourceId"))
        {
            UpdateSourceQuantities(Transaction, "PUR-DN", "InvoicedQuantity");
        }
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Creates a credit note draft for the quantities not yet credited.
    /// </summary>
    public PurchaseCreditNoteDataModule CreateCreditNote()
    {
        return (PurchaseCreditNoteDataModule)CreateTransformedDocument("PurchaseCreditNote", "CreditedQuantity");
    }

    /// <summary>
    /// Creates a cancellation draft for the entire posted invoice.
    /// </summary>
    public PurchaseCancellationDataModule CreateCancellation()
    {
        return (PurchaseCancellationDataModule)CreateInvoiceCancellation("PurchaseCancellation");
    }

    /// <summary>
    /// Indicates whether the invoice still has quantities available to credit.
    /// </summary>
    public bool CanCreateCreditNote => CanTransformQuantity("CreditedQuantity");

    /// <summary>
    /// Indicates whether the entire invoice can be cancelled.
    /// </summary>
    public bool CanCreateCancellation => CanCancelInvoice;

    /// <summary>
    /// Creates a supplier payment draft for the open invoice amount.
    /// </summary>
    public PaymentDataModule CreateSupplierPayment()
    {
        return CreateInvoicePayment("SupplierPayment");
    }

    /// <summary>
    /// Indicates whether the invoice has an open amount to pay.
    /// </summary>
    public bool CanCreateSupplierPayment => HasOpenInvoiceAmount;

    /// <summary>
    /// Resolves the installed purchase invoice type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("PUR-INV");
}
