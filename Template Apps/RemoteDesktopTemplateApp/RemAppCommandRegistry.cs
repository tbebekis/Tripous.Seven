namespace RemoteDesktopTemplateApp;

/// <summary>
/// Registers desktop commands for the remote client's shell.
/// </summary>
internal sealed class RemAppCommandRegistry
{
    // ● private fields
    readonly CommandRegistry fCommands = new();
    readonly UserContext fContext;

    // ● constructor
    /// <summary>
    /// Uses the signed-in session's role to bind available desktop commands.
    /// </summary>
    public RemAppCommandRegistry(UserLevel Level)
    {
        fContext = new(new AppUser { UserLevel = Level, IsActive = true });
    }

    // ● public
    /// <summary>
    /// Registers an action that runs in the desktop window.
    /// </summary>
    public CommandDef RegisterLocal(CommandDef Definition, Action Execute)
    {
        return fCommands.Register(Definition, Execute);
    }
    /// <summary>
    /// Registers an asynchronous action that opens a desktop dialog.
    /// </summary>
    public CommandDef RegisterLocal(CommandDef Definition, Func<UserContext, Task> Execute)
    {
        return fCommands.Register(Definition, Execute);
    }
    /// <summary>
    /// Creates a local navigation command from a form definition.
    /// </summary>
    public CommandDef RegisterForm(FormDef Form, string Icon, Func<UserContext, Task> Open)
    {
        CommandDef Definition = Form.CreateShowCommand(Icon);
        Definition.PlaceIn = CommandPlace.TreeView;
        Definition.IsSync = false;
        Definition.IsAsync = true;
        fCommands.Register(new Command(Definition)
        {
            ExecuteAsyncFunc = async (_, Context) =>
            {
                await Open(Context);
                return null;
            },
        });
        return Definition;
    }
    /// <summary>
    /// Groups commands in the sidebar.
    /// </summary>
    public CommandDef CreateGroup(string Name, params CommandDef[] Commands)
    {
        return fCommands.CreateGroup(Name, Name, CommandPlace.TreeView, fContext, Commands);
    }
    /// <summary>
    /// Checks whether a command is available.
    /// </summary>
    public bool CanExecute(string Name)
    {
        return fCommands.CanExecute(Name, fContext);
    }
    /// <summary>
    /// Runs a command by name.
    /// </summary>
    public Task ExecuteAsync(string Name)
    {
        return fCommands.ExecuteAsync(Name, fContext);
    }
}
