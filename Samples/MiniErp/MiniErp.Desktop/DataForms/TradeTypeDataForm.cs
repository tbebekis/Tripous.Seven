namespace MiniErp.Desktop;

/// <summary>
/// Displays lists containing a trade type.
/// </summary>
public sealed class TradeTypeDataForm : AppDataForm
{
    /// <summary>
    /// Displays the trade type names in the form list.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        ListGridColumns.ShowEnum<TradeType>(this.FindControl<GroupGrid>("gridList"), "TradeType");
    }
}
