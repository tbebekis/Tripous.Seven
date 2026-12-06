namespace MiniErp.Lib;

/// <summary>
/// Posts a sales credit note and updates the credited quantities of the source invoice.
/// </summary>
[TypeStore]
public sealed class SalesCreditNoteDataModule : SalesDataModule
{
    /// <summary>
    /// Updates the source invoice in the transaction that reverses sales amounts.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        if (!CurrentRow.IsNull("SourceId"))
        {
            UpdateSourceQuantities(Transaction, "SAL-INV", "CreditedQuantity");
        }
        base.OnDocumentPosted(Transaction, Code, DocumentType);
    }

    /// <summary>
    /// Resolves the installed sales credit note type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("SAL-CN");
}
