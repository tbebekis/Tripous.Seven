namespace MiniErp.Lib;

/// <summary>
/// Defines the explicit commands shared by the MiniErp desktop and web hosts.
/// </summary>
static public class MiniErpCommands
{
    /// <summary>
    /// Creates a fresh catalog in toolbar order for the caller to bind to its own handlers.
    /// </summary>
    /// <param name="Desktop">True to include desktop shell commands and captions.</param>
    static public DefList<CommandDef> Create(bool Desktop = false)
    {
        const CommandPlace Both = CommandPlace.TreeView | CommandPlace.ToolBar;
        DefList<CommandDef> Result = new();
        if (Desktop)
        {
            Result.Add(CreateCommand("ShowAppFolder", "Show App Folder", "folder.png", Both));
        }
        Result.Add(CreateCommand("ApplicationSettings", "Application Settings", "setting_tools.png", Both,
            IsAsync: true, Group: "System", Form: "ApplicationSettingsDialog", DisplayMode: CommandDisplayMode.Dialog));
        Result.Add(CreateCommand("ChangePassword", "Change Password", "change_password.png", CommandPlace.TreeView,
            IsAsync: true, Form: "ChangePasswordDialog", DisplayMode: CommandDisplayMode.Dialog));
        Result.Add(CreateCommand("ToggleLog", "Log", "file_extension_log.png", CommandPlace.ToolBar));
        Result.Add(CreateCommand("ClearLog", "Clear Log", "draw_eraser.png", CommandPlace.ToolBar));
        Result.Add(CreateCommand("ToggleCommands", "Commands", "layout_sidebar.png", CommandPlace.ToolBar));
        Result.Add(CreateCommand("LogSql", "Log SQL", "file_extension_log.png", CommandPlace.ToolBar, IsAsync: true,
            SecurityLevel: UserLevel.Admin, IsToggle: true));
        Result.Add(CreateCommand("Logout", Desktop ? "Exit" : "Logout", "door_out.png", Both));
        Result.Add(CreateCommand("StringResources", "String Resources", "language.png", CommandPlace.TreeView,
            Group: "System", SecurityLevel: UserLevel.Admin, Form: "StringResources"));
        Result.Add(CreateCommand("ConnectionInfo", "Connection Info", "database_edit.png", CommandPlace.TreeView,
            IsAsync: true, Group: "System", SecurityLevel: UserLevel.Admin,
            Form: "ConnectionInfoDialog", DisplayMode: CommandDisplayMode.Dialog));
        return Result;
    }
    /// <summary>
    /// Creates a command definition without binding a host-specific handler.
    /// </summary>
    static CommandDef CreateCommand(string Name, string Title, string Icon, CommandPlace Place,
        bool IsAsync = false, string Group = "General", UserLevel SecurityLevel = UserLevel.None,
        string Form = null, CommandDisplayMode DisplayMode = CommandDisplayMode.TabPage, bool IsToggle = false)
    {
        return new CommandDef
        {
            Name = Name,
            TitleKey = Title,
            ImageFileName = Icon,
            Group = Group,
            PlaceIn = Place,
            SecurityLevel = SecurityLevel,
            IsSync = !IsAsync,
            IsAsync = IsAsync,
            IsToggle = IsToggle,
            Form = Form,
            DisplayMode = DisplayMode,
        };
    }
}
