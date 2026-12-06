namespace MiniErp.Lib;

/// <summary>
/// Reverses a complete purchase invoice and releases its delivery quantities.
/// </summary>
[TypeStore]
public sealed class PurchaseCancellationDataModule : PurchaseDataModule
{
    /// <summary>
    /// Reverses the source purchase invoice in the posting transaction.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        CancelSourceInvoice(Transaction, DocumentType);
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Resolves the installed purchase cancellation type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("PUR-CANCEL");
}
