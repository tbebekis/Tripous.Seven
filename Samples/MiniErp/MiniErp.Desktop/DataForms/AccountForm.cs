namespace MiniErp.Desktop;

/// <summary>
/// Maintains the chart of accounts.
/// </summary>
public sealed class AccountForm : AppDataForm
{
    /// <summary>
    /// Displays account types and normal balances by name.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        GroupGrid Grid = this.FindControl<GroupGrid>("gridList");
        ListGridColumns.ShowEnum<AccountType>(Grid, "AccountType");
        ListGridColumns.ShowEnum<NormalBalance>(Grid, "NormalBalance");
    }
}
