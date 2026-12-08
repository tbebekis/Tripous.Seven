using System.Data;

namespace MiniErp.Common;

/// <summary>
/// Selects the units available for a product's commercial defaults.
/// </summary>
public static class ProductUnits
{
    /// <summary>
    /// Returns the base unit and active alternate units with usable conversions.
    /// </summary>
    public static HashSet<string> GetApplicableIds(DataRow Product, IEnumerable<DataRow> AlternateUnits)
    {
        HashSet<string> Result = new(StringComparer.OrdinalIgnoreCase);
        string PrimaryUnit = Product?.Field<string>("PrimaryUnitOfMeasureId");
        if (!string.IsNullOrWhiteSpace(PrimaryUnit))
        {
            Result.Add(PrimaryUnit);
        }

        foreach (DataRow Row in AlternateUnits)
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
}
