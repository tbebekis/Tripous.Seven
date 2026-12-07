namespace MiniErp.Lib;

/// <summary>
/// Maintains products and validates their commercial units against the edited item tree.
/// </summary>
public sealed class ProductDataModule : DataModule
{
    // ● public
    /// <summary>
    /// Returns the base unit and active alternate units with usable conversions.
    /// </summary>
    public HashSet<string> GetApplicableUnitIds()
    {
        HashSet<string> Result = new(StringComparer.OrdinalIgnoreCase);
        string PrimaryUnit = CurrentRow?.Field<string>("PrimaryUnitOfMeasureId");
        if (!string.IsNullOrWhiteSpace(PrimaryUnit))
        {
            Result.Add(PrimaryUnit);
        }

        foreach (DataRow Row in GetTable("ProductUnitOfMeasure").Rows)
        {
            if (Row.RowState != DataRowState.Deleted
                && !Row.IsNull("IsActive") && Convert.ToBoolean(Row["IsActive"])
                && Row.Field<decimal?>("Ratio") > 0m
                && Row.Field<string>("UnitId") is string UnitId)
            {
                Result.Add(UnitId);
            }
        }

        return Result;
    }
    /// <summary>
    /// Rejects default units that do not belong to the edited product.
    /// </summary>
    public override void CheckCanCommit(bool Reselect)
    {
        base.CheckCanCommit(Reselect);
        HashSet<string> Applicable = GetApplicableUnitIds();
        foreach (string Field in new[] { "SalesUnitOfMeasureId", "PurchaseUnitOfMeasureId" })
        {
            string UnitId = CurrentRow.Field<string>(Field);
            if (!string.IsNullOrWhiteSpace(UnitId) && !Applicable.Contains(UnitId))
            {
                string Title = ModuleDef.Table.Fields.Get(Field).Title;
                throw new InvalidOperationException($"{Title}: Select the base unit or an active alternate unit for this product.");
            }
        }
    }
}
