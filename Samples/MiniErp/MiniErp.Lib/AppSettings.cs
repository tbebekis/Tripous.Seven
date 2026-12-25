namespace MiniErp.Lib;

/// <summary>
/// Loads and saves the settings shared by the desktop and web clients.
/// </summary>
static public partial class AppSettings
{
    // ● constants
    /// <summary>
    /// The name of the desktop theme setting.
    /// </summary>
    public const string Theme = "Ui.Theme";
    /// <summary>
    /// Controls whether the workspace opens the dashboard on startup.
    /// </summary>
    public const string OpenDashboardOnStartup = "Ui.OpenDashboardOnStartup";
    /// <summary>
    /// The system-wide default price list type for new sales documents.
    /// </summary>
    public const string DefaultSalesPriceListType = "Sales.DefaultPriceListType";
    /// <summary>
    /// Controls whether sales document lines can have a zero unit price.
    /// </summary>
    public const string AllowZeroSalesUnitPrice = "Sales.AllowZeroUnitPrice";
    /// <summary>
    /// Controls whether purchase document lines can have a zero unit price.
    /// </summary>
    public const string AllowZeroPurchaseUnitPrice = "Purchases.AllowZeroUnitPrice";
    /// <summary>
    /// The default payment method for new receipts and payments.
    /// </summary>
    public const string DefaultFinancePaymentMethod = "Finance.DefaultPaymentMethod";
    /// <summary>
    /// The preferred company bank account for new receipts and payments.
    /// </summary>
    public const string DefaultFinanceBankAccount = "Finance.DefaultCompanyBankAccount";
#if DEBUG
    /// <summary>
    /// The system setting that controls whether development startup prompts for credentials.
    /// </summary>
    public const string UseUsers = "UseUsers";
#endif

    // ● properties
    /// <summary>
    /// Gets the theme choices available to MiniErp clients.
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
        Definition = DataRegistry.AddConfigProperty(OpenDashboardOnStartup);
        Definition.TitleKey = "Open Dashboard on Startup";
        Definition.GroupName = "Appearance";
        Definition.Kind = ConfigValueKind.Boolean;
        Definition.Scopes = ConfigScopeFlags.User;
        Definition.DefaultValue = "false";
#if DEBUG
        Definition = DataRegistry.AddConfigProperty(UseUsers);
        Definition.TitleKey = "Use Users";
        Definition.GroupName = "Mini ERP";
        Definition.Kind = ConfigValueKind.Boolean;
        Definition.Scopes = ConfigScopeFlags.System;
        Definition.DefaultValue = "false";
#endif
    }
    /// <summary>
    /// Registers the settings used by sales and purchasing.
    /// </summary>
    static public void RegisterCommercialSettings()
    {
        RegisterCommercialDefaults();
        RegisterResolverSettings();

        RegisterZeroPriceSetting(AllowZeroSalesUnitPrice, "Sales");
        RegisterZeroPriceSetting(AllowZeroPurchaseUnitPrice, "Purchases");
    }

    /// <summary>
    /// Registers the zero-price option for one trade family.
    /// </summary>
    static void RegisterZeroPriceSetting(string Name, string Group)
    {
        ConfigPropertyDef Definition = DataRegistry.AddConfigProperty(Name);
        Definition.TitleKey = "Allow Zero Unit Price";
        Definition.GroupName = Group;
        Definition.Kind = ConfigValueKind.Boolean;
        Definition.Scopes = ConfigScopeFlags.System;
        Definition.DefaultValue = "false";
    }

    /// <summary>
    /// Exports the configuration dialog data for the current user.
    /// </summary>
    static public string LoadJson(UserContext Context)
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
                if (!IsAvailable(Definition, Context, Scope))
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
                if (IsOptionalDefaultLookup(Definition))
                {
                    Choices.Add(string.Empty, "Automatic");
                    if (!Choices.ContainsKey(Value ?? string.Empty))
                    {
                        Value = string.Empty;
                    }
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
    static public void SaveJson(string Text, UserContext Context)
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
            if (!IsAvailable(Definition, Context, Changes.Scope))
            {
                throw new UnauthorizedAccessException("Access denied to the requested setting.");
            }
            if (Definition.Kind == ConfigValueKind.Object && string.IsNullOrWhiteSpace(Definition.EditorClassName))
            {
                throw new UnauthorizedAccessException("The requested setting is read-only.");
            }
            if ((Definition.Kind != ConfigValueKind.Object && Value?.Length > 512)
                || (Definition.Kind == ConfigValueKind.Boolean && !bool.TryParse(Value, out _)))
            {
                throw new ArgumentException($"Invalid value for '{Definition.TitleKey}'.");
            }
            if (IsCommercialQuantity(Definition) &&
                (!decimal.TryParse(Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal Quantity) || Quantity <= 0m))
            {
                throw new ArgumentException($"Invalid value for '{Definition.TitleKey}'.");
            }
            if (GetResolverContract(Name) is Type ResolverContract)
            {
                string ClassName = string.IsNullOrWhiteSpace(Value) ? Definition.DefaultValue : Value;
                GetResolverConstructor(ClassName, ResolverContract, Name);
            }
            if (Definition.Name == Theme && !Themes.Contains(Value))
            {
                throw new ArgumentException("Invalid theme.");
            }
            if (Definition.Kind == ConfigValueKind.Lookup &&
                !(IsOptionalDefaultLookup(Definition) && string.IsNullOrEmpty(Value)) &&
                !DataRegistry.Lookups.Get(Definition.TypeName).Create().GetList().Any(Item =>
                    !Item.IsNullItem && Convert.ToString(Item.Value, CultureInfo.InvariantCulture) == Value))
            {
                throw new ArgumentException($"Invalid choice for '{Definition.TitleKey}'.");
            }
        }

        foreach ((string Name, string Value) in Changes.Values)
        {
            Config.SetValue(Name, GetResolverContract(Name) == null ? Value : Value?.Trim(), Changes.Scope, Context);
        }
    }

    /// <summary>
    /// Determines whether this client can edit the property at the requested scope.
    /// </summary>
    static bool IsAvailable(ConfigPropertyDef Definition, UserContext Context, ConfigScope Scope)
    {
        if (Definition == null || !Definition.SupportsScope(Scope) || !Definition.CanAccess(Context))
        {
            return false;
        }

        if (Definition.Name == Theme && Scope != ConfigScope.User)
        {
            return false;
        }

#if DEBUG
        if (Definition.Name == UseUsers)
        {
            return Scope == ConfigScope.System;
        }
#endif
        return Definition.Name is Theme or OpenDashboardOnStartup or AllowZeroSalesUnitPrice or AllowZeroPurchaseUnitPrice
            || IsOptionalDefaultLookup(Definition) || IsCommercialQuantity(Definition) || GetResolverContract(Definition.Name) != null;
    }
}
