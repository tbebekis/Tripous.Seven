namespace Tripous.Avalon.Desktop;

/// <summary>
/// Collects a new password for a personal password change or an administrator reset.
/// </summary>
public partial class ChangePasswordDialog : Window
{
    // ● private fields
    bool fResult;

    // ● private
    /// <summary>
    /// Validates dialog input.
    /// </summary>
    /// <returns>True when input is valid.</returns>
    bool Validate()
    {
        lblMessage.Text = string.Empty;
        if ((edtCurrentPassword.IsVisible && string.IsNullOrWhiteSpace(CurrentPassword)) || string.IsNullOrWhiteSpace(NewPassword) || string.IsNullOrWhiteSpace(ConfirmPassword))
        {
            lblMessage.Text = "All password fields are required.";
            return false;
        }
        if (NewPassword != ConfirmPassword)
        {
            lblMessage.Text = "Passwords differ.";
            return false;
        }
        return true;
    }
    /// <summary>
    /// Accepts the dialog.
    /// </summary>
    void OkClick()
    {
        if (!Validate())
            return;
        fResult = true;
        Close();
    }

    // ● constructors
    /// <summary>
    /// Initializes a new instance of the <see cref="ChangePasswordDialog"/> class.
    /// </summary>
    public ChangePasswordDialog()
    {
        InitializeComponent();
        Loaded += (Sender, Args) =>
        {
            if (edtCurrentPassword.IsVisible)
                edtCurrentPassword.Focus();
            else
                edtNewPassword.Focus();
        };
        btnOK.Click += (Sender, Args) => OkClick();
        btnCancel.Click += (Sender, Args) => Close();
    }

    // ● static public
    /// <summary>
    /// Shows the dialog modally.
    /// </summary>
    /// <param name="UserName">The user name.</param>
    /// <param name="Caller">The caller control.</param>
    /// <param name="RequireCurrentPassword">Whether the user must enter the current password.</param>
    /// <returns>The dialog.</returns>
    static public async Task<ChangePasswordDialog> ShowModal(string UserName, Control Caller = null, bool RequireCurrentPassword = true)
    {
        if (Caller == null)
            Caller = Ui.MainWindow;
        ChangePasswordDialog Dialog = new();
        Dialog.lblCurrentPassword.IsVisible = RequireCurrentPassword;
        Dialog.edtCurrentPassword.IsVisible = RequireCurrentPassword;
        Dialog.lblUser.Text = $"User: {UserName}";
        await Dialog.ShowDialog(Caller.GetOwnerWindow());
        return Dialog;
    }

    // ● properties
    /// <summary>
    /// Gets the current password entered by the user.
    /// </summary>
    public string CurrentPassword
    {
        get
        {
            return edtCurrentPassword.Text ?? string.Empty;
        }
    }
    /// <summary>
    /// Gets the new password entered by the user.
    /// </summary>
    public string NewPassword
    {
        get
        {
            return edtNewPassword.Text ?? string.Empty;
        }
    }
    /// <summary>
    /// Gets the confirmation password entered by the user.
    /// </summary>
    public string ConfirmPassword
    {
        get
        {
            return edtConfirmPassword.Text ?? string.Empty;
        }
    }
    /// <summary>
    /// Gets a value indicating whether the user accepted the dialog.
    /// </summary>
    public bool Result => fResult;
}
