namespace Tripous.Data;

/// <summary>
/// Supplies the named data tables displayed by an application's dashboard.
/// </summary>
public abstract class DashboardBase
{
    // ● public
    /// <summary>
    /// Loads the dashboard tables. The caller owns the returned tables.
    /// </summary>
    public abstract IReadOnlyList<DataTable> Load();
}
