namespace DesktopShellDemo;

static public partial class AppHost
{
#if DEBUG
    const string fUseUsers = "UseUsers";
#endif
    static UserContext fUserContext;

    // ● private
    /// <summary>
    /// Registers setup options that can be edited through the standard configuration dialog.
    /// </summary>
    static void RegisterSettings()
    {
        ConfigPropertyDef FactBoxes = DataRegistry.AddConfigProperty(Config.SShowDataFormFactBoxPane);
        FactBoxes.TitleKey = "Show FactBox pane";
        FactBoxes.GroupName = "Desktop";
        FactBoxes.Kind = ConfigValueKind.Boolean;
        FactBoxes.DefaultValue = "true";
#if DEBUG
        ConfigPropertyDef UseUsers = DataRegistry.AddConfigProperty(fUseUsers);
        UseUsers.TitleKey = "Require login in Debug";
        UseUsers.GroupName = "Development";
        UseUsers.Kind = ConfigValueKind.Boolean;
        UseUsers.Scopes = ConfigScopeFlags.System;
        UseUsers.DefaultValue = "false";
#endif
    }
    /// <summary>
    /// Establishes the session from first-run setup, development sign-in, or the login dialog.
    /// </summary>
    static async Task<bool> SignIn(Window Owner)
    {
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        AppUserAccounts Accounts = new(Connection);
        AppUser User = null;
#if DEBUG
        string DebugUser = Environment.GetEnvironmentVariable("TRIPOUS_DESKTOP_DEMO_DEBUG_USER");
#endif

        if (!await Task.Run(Accounts.HasUsers))
        {
            FirstRunBoxData FirstRun = await FirstRunDialog.ShowModal(Owner);
            if (!FirstRun.Result)
                return false;
            try
            {
                User = await Task.Run(() => Accounts.CreateFirstAdministrator(FirstRun.UserName, FirstRun.FullName, FirstRun.Password));
            }
            finally
            {
                FirstRun.Password = null;
            }
        }
#if DEBUG
        else if (string.Equals(Config.GetValue(fUseUsers), "false", StringComparison.OrdinalIgnoreCase))
        {
            // The same development sign-in rule applies to every configured database provider.
            User = await Task.Run(() => Accounts.SignInForDevelopment(DebugUser));
        }
#endif

        LoginBoxData Login = new();
        for (int Attempt = 0; User == null && Attempt < 3; Attempt++)
        {
            Login = await LoginDialog.ShowModal(Login, Owner);
            if (!Login.Result)
                return false;
            try
            {
                User = await Task.Run(() => Accounts.Authenticate(Login.UserName, Login.Password, Login.CultureCode));
            }
            finally
            {
                Login.Password = string.Empty;
            }
            Login.Message = "Invalid user name or password.";
        }

        if (User == null)
        {
            await MessageBox.Error("Sign-in failed after three attempts.", Owner);
            return false;
        }

        fUserContext = new(User) { CompanyId = SystemSchema.DefaultCompanyId };
        ApplyUserSettings();
        return true;
    }
    /// <summary>
    /// Applies the current user's effective desktop configuration.
    /// </summary>
    static void ApplyUserSettings()
    {
        string Value = Config.GetValue(Config.SShowDataFormFactBoxPane, fUserContext);
        Ui.Settings.ShowDataFormFactBoxPane = !bool.TryParse(Value, out bool Enabled) || Enabled;
    }
}
