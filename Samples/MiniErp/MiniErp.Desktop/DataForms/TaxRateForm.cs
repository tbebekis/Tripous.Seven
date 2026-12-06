namespace MiniErp.Desktop;

/// <summary>
/// Maintains rates and displays the tax type by name.
/// </summary>
public sealed class TaxRateForm : AppDataForm
{
    /// <summary>
    /// Shows the tax type by name in the list.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        ListGridColumns.ShowEnum<TaxType>(this.FindControl<GroupGrid>("gridList"), "TaxType");
    }
}
