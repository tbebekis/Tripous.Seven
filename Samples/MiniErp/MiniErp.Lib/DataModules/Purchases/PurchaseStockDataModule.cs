namespace MiniErp.Lib;

/// <summary>
/// Maintains stock quantities and inventory cost for purchasing documents.
/// </summary>
public abstract class PurchaseStockDataModule : PurchaseDataModule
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
