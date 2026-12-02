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
    /// Gets the registered form definitions.
    /// </summary>
    static public DefList<WebFormDef> Forms { get; } = new();
}
