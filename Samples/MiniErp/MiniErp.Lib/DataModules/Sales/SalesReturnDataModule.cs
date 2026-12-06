namespace MiniErp.Lib;

/// <summary>
/// Posts returned goods to stock and records returned quantities on their source delivery notes.
/// </summary>
[TypeStore]
public sealed class SalesReturnDataModule : SalesStockDataModule
{
    /// <summary>
    /// Records returned quantities in the same transaction as the stock movements.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        if (!CurrentRow.IsNull("SourceId"))
        {
            UpdateSourceQuantities(Transaction, "SAL-DN", "ReturnedQuantity");
        }
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Resolves the installed sales return type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("SAL-RET");
}
