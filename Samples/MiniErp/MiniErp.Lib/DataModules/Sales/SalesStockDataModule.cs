namespace MiniErp.Lib;

/// <summary>
/// Maintains stock quantities for posted sales documents with stock effects.
/// </summary>
public abstract class SalesStockDataModule : SalesDataModule
{
    /// <summary>
    /// Writes stock effects in the transaction that posts the document.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        base.OnDocumentPosted(Transaction, Code, DocumentType);
        PostStockMovements(Transaction, Code, DocumentType);
    }
}
