namespace Tripous.Avalon.Desktop;

/// <summary>
/// Edits the profile fields of existing application users.
/// </summary>
public class SysAppUsersForm : DataForm
{
    // ● private fields
    MenuItem mnuChangePassword;
    MenuItem mnuCreateUser;

    // ● private
    /// <summary>
    /// Checks that the account form is still displayed after a dialog or service call.
    /// </summary>
    bool IsAccountFormActive()
    {
        return !IsClosing && this.IsAttachedToVisualTree() && IsEffectivelyVisible;
    }
    /// <summary>
    /// Returns the open profile from the item part when the signed-in user can reset its password.
    /// </summary>
    DataRow GetPasswordTarget()
    {
        if (FormState != DataFormState.Edit || !CanManageAccounts())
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
        UserContext Context = Module?.UserContext;
        ChangePasswordDialog Dialog = await ChangePasswordDialog.ShowModal(UserName, this, RequireCurrentPassword: false);
        if (!Dialog.Result || !IsAccountFormActive() || GetPasswordTarget() != Row || Row.Field<string>("Id") != Id)
        {
            return;
        }

        string Password = Dialog.NewPassword;
        await ResetAccountPasswordAsync(Context, Id, Password);
        if (IsAccountFormActive() && GetPasswordTarget() == Row)
        {
            await MessageBox.Info("Password changed.", this);
        }
    }

    /// <summary>
    /// Creates a standard account and refreshes the profile list.
    /// </summary>
    async Task CreateAccount()
    {
        if (FormState != DataFormState.List || !CanManageAccounts())
        {
            return;
        }

        FirstRunBoxData Login = await FirstRunDialog.ShowModal(this, IsStandardAccount: true);
        if (!Login.Result)
        {
            return;
        }

        try
        {
            if (!IsAccountFormActive() || FormState != DataFormState.List || !CanManageAccounts())
            {
                return;
            }
            await CreateAccountAsync(Login.UserName, Login.FullName, Login.Password);
            if (IsAccountFormActive() && FormState == DataFormState.List)
            {
                await ExecuteRefreshList();
            }
            else
            {
                ListIsDirty = true;
            }
        }
        finally
        {
            Login.Password = null;
        }
    }

    /// <summary>
    /// Reports errors from account administration without leaving the form.
    /// </summary>
    async Task ExecuteAccountActionAsync(Func<Task> Action)
    {
        if (!IsAccountFormActive())
        {
            return;
        }

        await ExecuteGuardedAsync(async () =>
        {
            try
            {
                await Action();
            }
            catch (Exception Error)
            {
                if (IsAccountFormActive())
                {
                    await MessageBox.Error(Error.Message, this);
                }
            }
        });
    }

    // ● protected
    /// <summary>
    /// Checks whether this form may show account administration actions.
    /// </summary>
    protected virtual bool CanManageAccounts()
    {
        AppUser Actor = Module?.UserContext?.CurrentUser;
        return Actor?.IsActive == true && (Actor.IsAdmin || Actor.IsGod);
    }
    /// <summary>
    /// Creates a new standard account using the form's connection.
    /// </summary>
    protected virtual Task CreateAccountAsync(string UserName, string FullName, string Password)
    {
        AppUserAccounts Accounts = new(Db.GetConnectionInfo(ModuleDef.ConnectionName));
        return Task.Run(() => Accounts.CreateUser(Module.UserContext, UserName, FullName, Password));
    }
    /// <summary>
    /// Resets the password without blocking the desktop.
    /// </summary>
    protected virtual Task ResetAccountPasswordAsync(UserContext Context, string UserId, string Password)
    {
        return Task.Run(() => ResetAccountPassword(Context, UserId, Password));
    }
    /// <summary>
    /// Resets the selected account password using the form module connection.
    /// </summary>
    protected virtual void ResetAccountPassword(UserContext Context, string UserId, string Password)
    {
        AppUserAccounts Accounts = new(Db.GetConnectionInfo(ModuleDef.ConnectionName));
        Accounts.ResetPassword(Context, UserId, Password);
    }
    /// <summary>
    /// Adds the password action to the standard Home menu for account administrators.
    /// </summary>
    protected override ContextMenu CreateHomeMenu()
    {
        ContextMenu Menu = base.CreateHomeMenu();
        if (!CanManageAccounts())
            return Menu;

        Menu ??= new();
        mnuChangePassword = Menu.Items.AddMenuItem("Change Password", async (_, _) => await ExecuteAccountActionAsync(ChangePassword));
        mnuCreateUser = Menu.Items.AddMenuItem("Create User", async (_, _) => await ExecuteAccountActionAsync(CreateAccount));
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
        if (mnuCreateUser != null)
            mnuCreateUser.IsEnabled = FormState == DataFormState.List && CanManageAccounts();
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
