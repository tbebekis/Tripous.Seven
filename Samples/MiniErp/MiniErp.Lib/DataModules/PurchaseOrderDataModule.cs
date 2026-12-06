namespace MiniErp.Lib;

/// <summary>
/// Creates delivery notes from the unreceived quantities of a posted purchase order.
/// </summary>
[TypeStore]
public sealed class PurchaseOrderDataModule : PurchaseDataModule
{
    /// <summary>
    /// Creates a purchase delivery draft from this order.
    /// </summary>
    public PurchaseDeliveryNoteDataModule CreateDeliveryNote()
    {
        return (PurchaseDeliveryNoteDataModule)CreateTransformedDocument("PurchaseDeliveryNote");
    }

    /// <summary>
    /// Indicates whether the posted order still has quantities to receive.
    /// </summary>
    public bool CanCreateDeliveryNote => CanTransformQuantity("ExecutedQuantity");

    /// <summary>
    /// Resolves the installed purchase order type.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId("PUR-ORD");
}
