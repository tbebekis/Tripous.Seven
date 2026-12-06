namespace MiniErp.Desktop;

/// <summary>
/// Maintains assets and displays their lifecycle status.
/// </summary>
public sealed class AssetForm : AppDataForm
{
    /// <summary>
    /// Shows asset status by name in the list.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);
        ListGridColumns.ShowEnum<AssetStatus>(this.FindControl<GroupGrid>("gridList"), "AssetStatus");
    }
}
