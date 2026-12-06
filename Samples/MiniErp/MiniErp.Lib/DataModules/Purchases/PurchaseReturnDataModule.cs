namespace MiniErp.Lib;

/// <summary>
/// Returns purchased goods and records returned quantities against their original delivery notes.
/// </summary>
[TypeStore]
public sealed class PurchaseReturnDataModule : PurchaseStockDataModule
{
    /// <summary>
    /// Updates returned quantities in the same transaction as the outgoing stock movements.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        if (!CurrentRow.IsNull("SourceId"))
        {
            UpdateSourceQuantities(Transaction, "PUR-DN", "ReturnedQuantity");
        }
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Resolves the installed purchase return type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("PUR-RET");
}
