namespace MiniErp.Lib;

/// <summary>
/// Groups filtered invoice rows by calendar month and currency.
/// </summary>
public sealed class InvoiceByMonthView : SelectView
{
    // ● protected
    /// <summary>
    /// Calculates monthly totals without database-specific date functions.
    /// </summary>
    protected override DataTable PrepareResult(DataTable tblSource)
    {
        DataTable tblResult = new();
        tblResult.Columns.Add("YearMonth", typeof(string));
        tblResult.Columns.Add("CurrencyCode", typeof(string));
        tblResult.Columns.Add("DocumentCount", typeof(int));
        tblResult.Columns.Add("NetAmount", typeof(decimal));
        tblResult.Columns.Add("TaxAmount", typeof(decimal));
        tblResult.Columns.Add("TotalAmount", typeof(decimal));

        var Groups = tblSource.Rows.Cast<DataRow>()
            .GroupBy(Row => (
                Month: Convert.ToDateTime(Row["InvoiceDate"], CultureInfo.InvariantCulture).ToString("yyyy-MM", CultureInfo.InvariantCulture),
                Currency: (string)Row["CurrencyCode"]))
            .OrderByDescending(Group => Group.Key.Month, StringComparer.Ordinal)
            .ThenBy(Group => Group.Key.Currency, StringComparer.Ordinal);
        foreach (var Group in Groups)
        {
            tblResult.Rows.Add(Group.Key.Month, Group.Key.Currency, Group.Count(),
                Group.Sum(Row => Convert.ToDecimal(Row["NetAmount"], CultureInfo.InvariantCulture)),
                Group.Sum(Row => Convert.ToDecimal(Row["TaxAmount"], CultureInfo.InvariantCulture)),
                Group.Sum(Row => Convert.ToDecimal(Row["TotalAmount"], CultureInfo.InvariantCulture)));
        }

        tblResult.AcceptChanges();
        return tblResult;
    }
}
