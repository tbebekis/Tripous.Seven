namespace MiniErp.Lib;

/// <summary>
/// Reverses a complete sales invoice and releases its delivery quantities.
/// </summary>
[TypeStore]
public sealed class SalesCancellationDataModule : SalesDataModule
{
    /// <summary>
    /// Reverses the source sales invoice in the posting transaction.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        CancelSourceInvoice(Transaction, DocumentType);
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Resolves the installed sales cancellation type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("SAL-CANCEL");
}
