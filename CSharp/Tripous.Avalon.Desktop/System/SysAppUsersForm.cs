namespace Tripous.Avalon.Desktop;

/// <summary>
/// Edits the profile fields of existing application users.
/// </summary>
public class SysAppUsersForm : DataForm
{
    // ● private fields
    MenuItem mnuChangePassword;

    // ● private
    /// <summary>
    /// Returns the open profile from the item part when the signed-in user can reset its password.
    /// </summary>
    DataRow GetPasswordTarget()
    {
        AppUser Actor = Module?.UserContext?.CurrentUser;
        if (FormState != DataFormState.Edit || Actor == null || !(Actor.IsAdmin || Actor.IsGod))
            return null;

        return CurrentRow;
    }
    /// <summary>
    /// Prompts for a new password for the selected profile and saves it through the account service.
    /// </summary>
    async Task ChangePassword()
    {
        DataRow Row = GetPasswordTarget();
        if (Row == null)
            return;

        string Id = Row.Field<string>("Id");
        string UserName = Row.Field<string>("UserName");
        UserContext Context = Module.UserContext;
        ChangePasswordDialog Dialog = await ChangePasswordDialog.ShowModal(UserName, this, RequireCurrentPassword: false);
        if (!Dialog.Result)
            return;

        string Password = Dialog.NewPassword;
        await Task.Run(() =>
        {
            ResetAccountPassword(Context, Id, Password);
        });
        await MessageBox.Info("Password changed.", this);
    }

    // ● protected
    /// <summary>
    /// Resets the selected account password using the form module connection.
    /// </summary>
    protected virtual void ResetAccountPassword(UserContext Context, string UserId, string Password)
    {
        AppUserAccounts Accounts = new(Db.GetConnectionInfo(ModuleDef.ConnectionName));
        Accounts.ResetPassword(Context, UserId, Password);
    }
    /// <summary>
    /// Displays the user level in the list using the same lookup as the item editor.
    /// </summary>
    protected override void BindListGrid(SelectDef SelectDef)
    {
        base.BindListGrid(SelectDef);

        GroupGridColumn Column = gridList.Columns.FirstOrDefault(Column => Column.Name.IsSameText("UserLevel"));
        if (Column == null)
            return;

        FieldDef Field = ModuleDef.Table.Fields.Get("UserLevelId");
        GroupGridColumn LookupColumn = GroupGridBinder.CreateLookupColumn(Field);
        LookupColumn.Name = Column.Name;
        LookupColumn.IsReadOnly = true;
        int Index = gridList.Columns.IndexOf(Column);
        gridList.Columns.RemoveAt(Index);
        gridList.Columns.Insert(Index, LookupColumn);
        gridList.BestFitColumns();
    }
    /// <summary>
    /// Adds the password action to the standard Home menu for account administrators.
    /// </summary>
    protected override ContextMenu CreateHomeMenu()
    {
        ContextMenu Menu = base.CreateHomeMenu();
        AppUser Actor = Module?.UserContext?.CurrentUser;
        if (Actor == null || !(Actor.IsAdmin || Actor.IsGod))
            return Menu;

        Menu ??= new();
        mnuChangePassword = Menu.Items.AddMenuItem("Change Password", async (_, _) => await ChangePassword());
        return Menu;
    }
    /// <summary>
    /// Enables password changes when a profile is open in the item part.
    /// </summary>
    protected override void UpdateHomeMenuItems()
    {
        base.UpdateHomeMenuItems();
        if (mnuChangePassword != null)
            mnuChangePassword.IsEnabled = GetPasswordTarget() != null;
    }
    /// <summary>
    /// Keeps profile updates available and hides commands for creating or deleting accounts.
    /// </summary>
    protected override void EnableCommands()
    {
        base.EnableCommands();
        btnInsert.IsVisible = false;
        btnInsert.IsEnabled = false;
        btnDelete.IsVisible = false;
        btnDelete.IsEnabled = false;
    }
    /// <summary>
    /// Skips actions that would create or delete an account.
    /// </summary>
    protected override bool Executing(DataFormAction Value)
        => Value is DataFormAction.Insert or DataFormAction.Delete || base.Executing(Value);
}
