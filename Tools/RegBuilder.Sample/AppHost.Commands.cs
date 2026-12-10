namespace RegBuilder.Sample;

static internal partial class AppHost
{
    // ● private
    /// <summary>
    /// Registers desktop commands and exposes authorized entries in the toolbar and sidebar.
    /// </summary>
    static void RegisterCommands()
    {
        const CommandPlace Tree = CommandPlace.TreeView;
        const CommandPlace Toolbar = CommandPlace.ToolBar;
        const CommandPlace Both = Tree | Toolbar;

        List<CommandDef> Definitions =
        [
            fCommands.Register("About", "About", "emotion_question.png", Toolbar,
                _ => TripousAboutDialog.ShowAsync(fShell, "Resource Reservations", "Book rooms, laptops and projectors.")),
            fCommands.Register("Exit", "Exit", "door_out.png", Both, fShell.Close),
            fCommands.Register("ShowAppFolder", "Show App Folder", "folder.png", Both, _ => fShell.ShowAppFolder()),
            fCommands.Register("ToggleCommands", "Commands", "layout_sidebar.png", Toolbar, fShell.ToggleSidebar),
            fCommands.Register("ToggleLog", "Log", "file_extension_log.png", Toolbar, fShell.ToggleLog),
            fCommands.Register("ClearLog", "Clear Log", "draw_eraser.png", Toolbar, LogBox.Clear),
            fCommands.Register("ApplicationSettings", "Application Settings", "setting_tools.png", Both, ShowApplicationSettings),
            fCommands.Register("ChangePassword", "Change Password", "change_password.png", Tree, ChangePassword),
            fCommands.Register("ConnectionInfo", "Connection Info", "database_edit.png", Tree, ShowConnectionInfo, UserLevel.Admin),
            fCommands.Register("StringResources", "String Resources", "language.png", Tree, ShowResources, UserLevel.Admin)
        ];
        foreach (CommandDef Definition in Definitions.Where(Item => Item.PlaceIn.HasFlag(Tree)))
        {
            Definition.Group = Definition.Name is "ApplicationSettings" or "ConnectionInfo" or "StringResources" ? "System" : "General";
        }

        RegisterApplicationCommands(Definitions);

        CommandDef[] Available = Definitions.Where(Item => fCommands.CanAccess(Item.Name, fSession.CurrentUser)).ToArray();
        fSidebarGroups = Available.Where(Item => Item.PlaceIn.HasFlag(Tree))
            .GroupBy(Item => Item.Group, StringComparer.OrdinalIgnoreCase)
            .OrderBy(Group => Group.Key switch { "General" => 0, "Setup" => 1, "System" => 2, _ => 3 })
            .ThenBy(Group => Group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(Group => fCommands.CreateGroup(Group.Key, Group.Key, Tree, fSession, Group.ToArray()))
            .ToArray();

        fToolbarCommands = Available.Where(Item => Item.PlaceIn.HasFlag(Toolbar)).ToArray();
    }
    /// <summary>
    /// Registers commands for the application and system forms.
    /// </summary>
    static void RegisterApplicationCommands(List<CommandDef> Definitions)
    {
        foreach (FormDef Form in fRegistry.Forms)
        {
            CommandDef Definition = fCommands.RegisterDataFormCommand(Form, Form.TitleKey, "book_open.png", CommandPlace.TreeView, ShowDataFormFunc);
            Definition.Group = Form.Group;
            Definitions.Add(Definition);
        }
    }
    /// <summary>
    /// Shows the current user’s appearance settings in the standard settings dialog.
    /// </summary>
    static Task ShowApplicationSettings(UserContext Context)
    {
        const string ThemeSetting = Ui.STheme;
        ConfigDialogPacket Packet = new();
        ConfigPropertyDef Theme = DataRegistry.ConfigProperties.Get(ThemeSetting);
        Packet.Scopes.Add(ConfigScope.User, [new ConfigDialogEntry(Theme, Ui.GetConfiguredTheme(Context), null)]);
        return ConfigDialog.ShowJsonModal(Json.Serialize(Packet), Changes =>
        {
            ConfigDialogChanges Update = Json.Deserialize<ConfigDialogChanges>(Changes);
            if (Update?.Scope != ConfigScope.User || Update.Values?.Count != 1
                || !Update.Values.TryGetValue(ThemeSetting, out string SelectedTheme) || !Ui.StandardThemes.Contains(SelectedTheme))
            {
                throw new ArgumentException("Select a valid user theme.");
            }

            Ui.SaveConfiguredTheme(SelectedTheme, Context);
            fShell.SetThemeSelection(SelectedTheme);
            return Task.CompletedTask;
        }, fShell);
    }
    /// <summary>
    /// Changes the signed-in user’s password after validating the existing password.
    /// </summary>
    static async Task ChangePassword(UserContext Context)
    {
        ChangePasswordDialog Dialog = await ChangePasswordDialog.ShowModal(Context.CurrentUser.UserName, fShell);
        if (!Dialog.Result)
        {
            return;
        }

        AppUserAccounts Accounts = new(Db.GetDefaultConnectionInfo());
        string CurrentPassword = Dialog.CurrentPassword;
        string NewPassword = Dialog.NewPassword;
        await Task.Run(() => Accounts.ChangePassword(Context, CurrentPassword, NewPassword));
        await MessageBox.Info("Password changed.", fShell);
    }
    /// <summary>
    /// Shows the default connection details in the read-only connection dialog.
    /// </summary>
    static Task ShowConnectionInfo(UserContext Context)
    {
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        return DbConnectionEditDialog.ShowInfo(Connection.Name, Connection.DbServerType, Connection.CommandTimeoutSeconds, fShell);
    }
    /// <summary>
    /// Opens the shared string resources editor in a workspace tab.
    /// </summary>
    static Task ShowResources(UserContext Context)
    {
        FormContext Form = FormContext.Create(typeof(ResourceTranslationsForm), FormDisplayMode.TabItem,
            Caller: fShell, Tag: DbConfig.DefaultConnectionName);
        Form.Title = "String Resources";
        Form.UserContext = Context;
        fShell.ContentHandler.ShowAppForm(Form);
        return Task.CompletedTask;
    }
    /// <summary>
    /// Checks whether the signed-in user can run the named command.
    /// </summary>
    static bool CanExecute(string Name)
    {
        return fCommands.CanExecute(Name, fSession);
    }
    /// <summary>
    /// Runs the named command in the signed-in user’s context.
    /// </summary>
    static Task ExecuteAsync(string Name)
    {
        return fCommands.ExecuteAsync(Name, fSession);
    }
}
