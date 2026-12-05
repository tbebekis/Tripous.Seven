namespace MiniErp.App;

/// <summary>
/// Posts the active order line edit before saving the sales order.
/// </summary>
public sealed class SalesOrderForm : DataForm
{
    // ● private fields
    MenuItem mnuPostOrder;

    // ● private
    /// <summary>
    /// Confirms posting and returns to the list of drafts afterwards.
    /// </summary>
    async Task PostOrder()
    {
        if (Module is not SalesOrderDataModule Order || FormState != DataFormState.Edit)
        {
            return;
        }

        if (!await MessageBox.YesNo("Post this sales order and assign its final number?", this))
        {
            return;
        }

        try
        {
            string Code = Order.Post();
            FormState = DataFormState.List;
            await ExecuteRefreshList();
            await MessageBox.Info($"Sales order {Code} was posted.", this);
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }

    // ● protected
    /// <summary>
    /// Adds the draft posting action to the form's Home menu.
    /// </summary>
    protected override ContextMenu CreateHomeMenu()
    {
        ContextMenu Menu = base.CreateHomeMenu() ?? new();
        mnuPostOrder = Menu.Items.AddMenuItem("Post Sales Order", async (_, _) => await PostOrder());
        return Menu;
    }
    /// <summary>
    /// Enables posting only when a saved draft is open.
    /// </summary>
    protected override void UpdateHomeMenuItems()
    {
        base.UpdateHomeMenuItems();
        mnuPostOrder.IsEnabled = IsEditableForm && FormState == DataFormState.Edit &&
            Module is SalesOrderDataModule Order && !Order.HasChanges();
    }
    /// <summary>
    /// Completes any active line cell editor before saving the draft.
    /// </summary>
    protected override async Task ExecuteSave()
    {
        GroupGrid Grid = ItemPage?.GetVisualDescendants().OfType<GroupGrid>().FirstOrDefault(Item => Item.IsEditing);
        if (Grid != null)
        {
            GroupGridInplaceEditorBase Editor = Grid.GetVisualChildren().OfType<GroupGridInplaceEditorBase>().FirstOrDefault();
            if (Editor == null || !Grid.CommitEdit(Editor.Value))
            {
                await MessageBox.Error("Finish editing the current order line before saving.", this);
                return;
            }
        }

        await base.ExecuteSave();
    }
}
