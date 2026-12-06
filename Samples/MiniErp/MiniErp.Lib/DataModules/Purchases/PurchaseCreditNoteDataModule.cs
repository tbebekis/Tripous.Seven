namespace MiniErp.Lib;

/// <summary>
/// Posts supplier credit notes and records credited quantities on the purchase invoice.
/// </summary>
[TypeStore]
public sealed class PurchaseCreditNoteDataModule : PurchaseDataModule
{
    /// <summary>
    /// Updates the source invoice in the transaction that reverses purchase amounts.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        if (!CurrentRow.IsNull("SourceId"))
        {
            UpdateSourceQuantities(Transaction, "PUR-INV", "CreditedQuantity");
        }
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Resolves the installed purchase credit note type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("PUR-CN");
}
