namespace Tripous.WebDesk;

/// <summary>
/// Holds the WebDesk forms registered by the application host.
/// </summary>
static public class WebDeskRegistry
{
    /// <summary>
    /// Registers a named form definition. The name must be unique.
    /// </summary>
    static public WebFormDef AddForm(string Name, string TitleKey = null, string Module = null, string ViewName = null,
        string ItemViewName = null, string Group = null, bool IsReadOnly = false, UserLevel SecurityLevel = UserLevel.None)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Name);
        if (Forms.Contains(Name))
        {
            throw new InvalidOperationException($"Web form '{Name}' is already registered.");
        }

        WebFormDef Form = new()
        {
            Name = Name,
            TitleKey = TitleKey,
            Module = Module,
            ViewName = ViewName,
            ItemViewName = ItemViewName,
            Group = Group,
            IsReadOnly = IsReadOnly,
            SecurityLevel = SecurityLevel,
        };
        Forms.Add(Form);
        return Form;
    }

    /// <summary>
    /// Finds a registered form by name, if present.
    /// </summary>
    static public WebFormDef FindForm(string Name)
    {
        return Forms.Find(Name);
    }

    /// <summary>
    /// Gets a registered form by name and throws if missing.
    /// </summary>
    static public WebFormDef GetForm(string Name)
    {
        return Forms.Get(Name);
    }

    /// <summary>
    /// Registers tree commands for forms that have no explicitly declared command.
    /// </summary>
    static public void AddFormCommands()
    {
        foreach (WebFormDef Form in Forms)
        {
            if (Commands.Any(Command => Command.Form.IsSameText(Form.Name)))
            {
                continue;
            }

            Commands.Add(new CommandDef
            {
                Name = Form.Name,
                TitleKey = Form.TitleKey,
                Form = Form.Name,
                Group = Form.Group,
                PlaceIn = CommandPlace.TreeView,
                SecurityLevel = Form.SecurityLevel,
                IsAsync = true,
                DisplayMode = Form.DefaultDisplayMode,
            });
        }
    }
    /// <summary>
    /// Validates commands and their WebDesk form targets after registration.
    /// </summary>
    static public void CheckCommands()
    {
        Commands.CheckDescriptors();
        foreach (CommandDef Command in Commands)
        {
            if (!string.IsNullOrWhiteSpace(Command.Form) && FindForm(Command.Form) == null)
            {
                throw new InvalidOperationException($"Web command '{Command.Name}' refers to an unregistered web form '{Command.Form}'.");
            }
        }
    }

    /// <summary>
    /// Gets the registered form definitions.
    /// </summary>
    static public DefList<WebFormDef> Forms { get; } = new();
    /// <summary>
    /// Gets the registered WebDesk commands.
    /// </summary>
    static public DefList<CommandDef> Commands { get; } = new();
}
