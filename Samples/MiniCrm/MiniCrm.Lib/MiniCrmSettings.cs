namespace MiniCrm.Lib;

/// <summary>
/// Loads and saves the settings shared by the MiniCrm desktop clients.
/// </summary>
static public class MiniCrmSettings
{
    // ● constants
    /// <summary>
    /// The name of the desktop theme setting.
    /// </summary>
    public const string Theme = "Ui.Theme";
    /// <summary>
    /// The name of the desktop startup preference.
    /// </summary>
    public const string AutoOpenCustomers = "MiniCrm.AutoOpenCustomerList";
    /// <summary>
    /// The name of the default activity type setting.
    /// </summary>
    public const string DefaultActivityType = "MiniCrm.DefaultActivityTypeId";

    // ● properties
    /// <summary>
    /// Gets the theme choices available to MiniCrm clients.
    /// </summary>
    static public IReadOnlyList<string> Themes { get; } = Array.AsReadOnly(new[] { "Default", "Light", "Dark", "Slate", "Forest", "Coffee" });

    // ● private
    /// <summary>
    /// Determines whether the current account may edit the scope.
    /// </summary>
    static bool CanEdit(ConfigScope Scope, UserContext Context)
    {
        AppUser User = Context?.CurrentUser;
        if (User?.IsActive != true || string.IsNullOrWhiteSpace(User.Id))
        {
            return false;
        }

        return Scope switch
        {
            ConfigScope.User => true,
            ConfigScope.Company => (User.IsAdmin || User.IsGod) && !string.IsNullOrWhiteSpace(Context.CompanyId),
            ConfigScope.System => User.IsAdmin || User.IsGod,
            _ => false,
        };
    }

    // ● static public
    /// <summary>
    /// Registers the desktop preferences in the shared configuration registry.
    /// </summary>
    static public void RegisterDesktopPreferences()
    {
        ConfigPropertyDef Definition = DataRegistry.AddConfigProperty(Theme);
        Definition.TitleKey = "Theme";
        Definition.GroupName = "Appearance";
        Definition.Kind = ConfigValueKind.String;
        Definition.Scopes = ConfigScopeFlags.System | ConfigScopeFlags.User;
        Definition.DefaultValue = "Dark";

        Definition = DataRegistry.AddConfigProperty(AutoOpenCustomers);
        Definition.TitleKey = "Auto Open Customer List";
        Definition.GroupName = "Mini CRM";
        Definition.Kind = ConfigValueKind.Boolean;
        Definition.Scopes = ConfigScopeFlags.System | ConfigScopeFlags.User;
        Definition.DefaultValue = "true";
    }
    /// <summary>
    /// Exports the configuration dialog data for the current user.
    /// </summary>
    static public string LoadJson(UserContext Context, bool IncludeLocalSettings = false)
    {
        ConfigDialogPacket Packet = new();
        foreach (ConfigScope Scope in new[] { ConfigScope.User, ConfigScope.Company, ConfigScope.System })
        {
            if (!CanEdit(Scope, Context))
            {
                continue;
            }

            List<ConfigDialogEntry> Entries = [];
            foreach (ConfigPropertyDef Definition in DataRegistry.ConfigProperties)
            {
                if (!IsAvailable(Definition, Context, Scope, IncludeLocalSettings))
                {
                    continue;
                }

                Dictionary<string, string> Choices = null;
                if (Definition.Kind == ConfigValueKind.Lookup)
                {
                    Choices = DataRegistry.Lookups.Get(Definition.TypeName).Create().GetList()
                        .Where(Item => !Item.IsNullItem)
                        .ToDictionary(Item => Convert.ToString(Item.Value, CultureInfo.InvariantCulture), Item => Item.DisplayText);
                }

                string Value = Config.GetValue(Definition.Name, Scope, Context);
                if (string.IsNullOrEmpty(Value))
                {
                    Value = Scope switch
                    {
                        ConfigScope.User => Config.GetValue(Definition.Name, Context),
                        ConfigScope.Company => Config.GetValue(Definition.Name, ConfigScope.System, Context),
                        _ => null,
                    };
                }
                if (string.IsNullOrEmpty(Value))
                {
                    Value = Definition.DefaultValue;
                }
                Entries.Add(new ConfigDialogEntry(Definition, Value, Choices));
            }
            Packet.Scopes.Add(Scope, Entries.ToArray());
        }
        return Json.Serialize(Packet);
    }
    /// <summary>
    /// Validates and saves the submitted values using the authenticated context.
    /// </summary>
    static public void SaveJson(string Text, UserContext Context, bool IncludeLocalSettings = false)
    {
        ConfigDialogChanges Changes = Json.Deserialize<ConfigDialogChanges>(Text)
            ?? throw new ArgumentException("Settings changes are required.");
        if (!CanEdit(Changes.Scope, Context) || Changes.Values == null)
        {
            throw new UnauthorizedAccessException("Access denied to the selected settings scope.");
        }

        foreach ((string Name, string Value) in Changes.Values)
        {
            ConfigPropertyDef Definition = DataRegistry.ConfigProperties.Find(Name);
            if (!IsAvailable(Definition, Context, Changes.Scope, IncludeLocalSettings))
            {
                throw new UnauthorizedAccessException("Access denied to the requested setting.");
            }
            if (Value?.Length > 512 || (Definition.Kind == ConfigValueKind.Boolean && !bool.TryParse(Value, out _)))
            {
                throw new ArgumentException($"Invalid value for '{Definition.TitleKey}'.");
            }
            if (Definition.Name == Theme && !Themes.Contains(Value))
            {
                throw new ArgumentException("Invalid theme.");
            }
            if (Definition.Kind == ConfigValueKind.Lookup &&
                !DataRegistry.Lookups.Get(Definition.TypeName).Create().GetList().Any(Item =>
                    !Item.IsNullItem && Convert.ToString(Item.Value, CultureInfo.InvariantCulture) == Value))
            {
                throw new ArgumentException($"Invalid choice for '{Definition.TitleKey}'.");
            }
        }

        foreach ((string Name, string Value) in Changes.Values)
        {
            Config.SetValue(Name, Value, Changes.Scope, Context);
        }
    }

    /// <summary>
    /// Determines whether this client can edit the property at the requested scope.
    /// </summary>
    static bool IsAvailable(ConfigPropertyDef Definition, UserContext Context, ConfigScope Scope, bool IncludeLocalSettings)
    {
        if (Definition == null || !Definition.SupportsScope(Scope) || !Definition.CanAccess(Context))
        {
            return false;
        }

        if (Definition.Name == Theme && Scope != ConfigScope.User)
        {
            return false;
        }

        return Definition.Name is Theme or AutoOpenCustomers or DefaultActivityType
            || (IncludeLocalSettings && Definition.Name == "UseUsers");
    }
}
