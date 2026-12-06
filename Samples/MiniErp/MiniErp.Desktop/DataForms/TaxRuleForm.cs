namespace MiniErp.Desktop;

/// <summary>
/// Maintains tax rules and displays their enum values by name.
/// </summary>
public sealed class TaxRuleForm : AppDataForm
{
    /// <summary>
    /// Shows trade and calculation types by name in the list.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        GroupGrid Grid = this.FindControl<GroupGrid>("gridList");
        ListGridColumns.ShowEnum<TradeType>(Grid, "TradeType");
        ListGridColumns.ShowEnum<TaxCalculationType>(Grid, "TaxCalculationType");
    }
}
