namespace MiniErp.Lib;

/// <summary>
/// Identifies the sales order document and creates delivery notes from posted orders.
/// </summary>
[TypeStore]
public sealed class SalesOrderDataModule : SalesDataModule
{
    internal const string DocumentTypeId = "44dc0c77-aea4-4559-b1c2-315399dcb4ca";
    internal const string DraftSeriesId = "b47ee15c-c4bf-4c62-9db0-00e7474c5f6c";
    internal const string DraftSeriesCode = "DRAFT-SalesOrder";
    internal const string FinalSeriesId = "8eec502d-4c8f-463c-b1eb-1b9cbb02edc5";

    /// <summary>
    /// Creates an unsaved delivery note for the quantities still to be delivered.
    /// </summary>
    public SalesDeliveryNoteDataModule CreateDeliveryNote()
    {
        return (SalesDeliveryNoteDataModule)CreateTransformedDocument("SalesDeliveryNote");
    }

    /// <summary>
    /// Indicates whether the loaded order has quantities available for delivery.
    /// </summary>
    public bool CanCreateDeliveryNote => CanTransformQuantity("ExecutedQuantity");

    /// <summary>
    /// Gets the document type for sales orders.
    /// </summary>
    protected override string DraftDocumentTypeId => DocumentTypeId;
}
