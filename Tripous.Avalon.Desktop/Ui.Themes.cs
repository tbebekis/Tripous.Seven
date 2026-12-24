namespace Tripous.Avalon.Desktop;

static public partial class Ui
{
    // ● private fields
    static ResourceDictionary fThemePalette;
    /// <summary>
    /// Stores the current session on each theme selector. A null session selects application settings.
    /// </summary>
    static readonly AttachedProperty<UserContext> ThemeContextProperty =
        AvaloniaProperty.RegisterAttached<ComboBox, UserContext>("ThemeContext", typeof(Ui));

    // ● private
    /// <summary>
    /// Saves a user selection and restores the previous choice if saving fails.
    /// </summary>
    static void ThemeSelector_SelectionChanged(object Sender, SelectionChangedEventArgs Args)
    {
        if (Sender is not ComboBox Selector || Selector.SelectedItem is not string SelectedTheme)
        {
            return;
        }

        UserContext Context = Selector.GetValue(ThemeContextProperty);
        try
        {
            if (SelectedTheme != GetConfiguredTheme(Context))
            {
                SaveConfiguredTheme(SelectedTheme, Context);
            }
        }
        catch
        {
            Selector.SelectionChanged -= ThemeSelector_SelectionChanged;
            try
            {
                Selector.SelectedItem = Args.RemovedItems.Count > 0 ? Args.RemovedItems[0] : null;
            }
            finally
            {
                Selector.SelectionChanged += ThemeSelector_SelectionChanged;
            }
            throw;
        }
    }

    /// <summary>
    /// Creates the resource overrides for a colored dark palette.
    /// </summary>
    static ResourceDictionary CreateThemePalette(string ThemeName)
    {
        (string Window, string Surface, string Form, string Hover, string Accent, string AccentHover, string LogText, string Selection, string GridLine) Colors = ThemeName switch
        {
            SSlateTheme => ("#1C2530", "#283747", "#222F3D", "#394E63", "#9AC4F0", "#B8D6F5", "#B8C7D6", "#365575", "#526981"),
            SForestTheme => ("#182620", "#24392E", "#20332A", "#365743", "#91D3A5", "#B4E4C4", "#B9CDC0", "#326149", "#526C5D"),
            SCoffeeTheme => ("#29211C", "#3B2A21", "#322720", "#65402D", "#FFB477", "#FFCCA2", "#D3C2B6", "#8A502F", "#805F4D"),
            _ => (null, null, null, null, null, null, null, null, null),
        };

        if (Colors.Window == null)
            return null;

        SolidColorBrush Window = new(Color.Parse(Colors.Window));
        SolidColorBrush Surface = new(Color.Parse(Colors.Surface));
        SolidColorBrush Form = new(Color.Parse(Colors.Form));
        SolidColorBrush Hover = new(Color.Parse(Colors.Hover));
        Color AccentColor = Color.Parse(Colors.Accent);
        SolidColorBrush Accent = new(AccentColor);
        SolidColorBrush Selection = new(Color.Parse(Colors.Selection));

        return new ResourceDictionary
        {
            ["ThemeBackgroundBrush"] = Window,
            ["SystemRegionBrush"] = Window,
            ["SystemControlBackgroundChromeMediumLowBrush"] = Surface,
            ["SystemControlBackgroundChromeMediumBrush"] = Surface,
            ["SystemControlBackgroundListLowBrush"] = Hover,
            ["ButtonBackgroundPointerOver"] = Hover,
            ["ToggleButtonBackgroundPointerOver"] = Hover,
            ["AccentButtonBackground"] = Accent,
            ["AccentButtonBackgroundPointerOver"] = new SolidColorBrush(Color.Parse(Colors.AccentHover)),
            ["SystemAccentColor"] = AccentColor,
            ["SystemAccentBrush"] = Accent,
            ["SystemControlHighlightAccentBrush"] = Accent,
            ["TripousTextEditorBackgroundBrush"] = Window,
            ["ExpanderHeaderBackground"] = Surface,
            ["ExpanderHeaderBackgroundPointerOver"] = Hover,
            ["ExpanderHeaderBackgroundPressed"] = Hover,
            ["ExpanderContentBackground"] = Form,
            ["TextControlSelectionHighlightColor"] = Selection,
            ["GroupGridGridBackgroundBrush"] = Window,
            ["GroupGridToolBarBrush"] = Form,
            ["GroupGridToolButtonBrush"] = Surface,
            ["GroupGridToolButtonHoverBrush"] = Hover,
            ["GroupGridGroupPanelBrush"] = Form,
            ["GroupGridHeaderBrush"] = Surface,
            ["GroupGridFilterBrush"] = Form,
            ["GroupGridFilteredCellBrush"] = Form,
            ["GroupGridActiveFilterBrush"] = Hover,
            ["GroupGridGroupRowBrush"] = Surface,
            ["GroupGridGroupSummaryBrush"] = Form,
            ["GroupGridFooterBrush"] = Surface,
            ["GroupGridSelectedBrush"] = Selection,
            ["GroupGridCurrentBrush"] = Hover,
            ["GroupGridEditingBrush"] = Surface,
            ["GroupGridEditorSelectionBrush"] = Selection,
            ["GroupGridGridLineBrush"] = new SolidColorBrush(Color.Parse(Colors.GridLine)),
            ["GroupGridCurrentBorderBrush"] = Accent,
            ["GroupGridEditingBorderBrush"] = Accent,
            ["GroupGridResizeGuideBrush"] = Accent,
            ["GroupGridScrollBarTrackBrush"] = Form,
            ["GroupGridScrollBarThumbBrush"] = Hover,
            ["GroupGridDropDownBackgroundBrush"] = Form,
            ["GroupGridDropDownBorderBrush"] = Hover,
            ["ShellLogTextBrush"] = new SolidColorBrush(Color.Parse(Colors.LogText)),
        };
    }

    // ● static public
    /// <summary>
    /// Registers the theme as an application or per-account configuration property.
    /// </summary>
    static public void RegisterThemeSetting(ConfigScopeFlags Scopes)
    {
        ConfigPropertyDef Definition = DataRegistry.AddConfigProperty(STheme);
        Definition.TitleKey = "Theme";
        Definition.GroupName = "Appearance";
        Definition.Kind = ConfigValueKind.String;
        Definition.Scopes = Scopes;
        Definition.DefaultValue = SDarkTheme;
    }
    /// <summary>
    /// Gets the effective configured theme for the supplied session.
    /// </summary>
    static public string GetConfiguredTheme(UserContext Context)
    {
        string Value = Config.GetValue(STheme, Context);
        return StandardThemes.FirstOrDefault(Item => string.Equals(Item, Value, StringComparison.OrdinalIgnoreCase)) ?? SDarkTheme;
    }
    /// <summary>
    /// Saves a theme for the application or for the signed-in user.
    /// </summary>
    static public void SaveConfiguredTheme(string Theme, UserContext Context)
    {
        if (Context == null)
            Config.SetApplicationValue(STheme, Theme);
        else
            Config.SetValue(STheme, Theme, ConfigScope.User, Context);
        ApplyTheme(Theme);
    }
    /// <summary>
    /// Connects a theme selector to the preferences for the supplied session.
    /// </summary>
    static public void InitializeConfiguredThemeSelector(ComboBox Selector, UserContext Context = null)
    {
        Selector.SelectionChanged -= ThemeSelector_SelectionChanged;
        Selector.SetValue(ThemeContextProperty, Context);
        SupportedThemes = StandardThemes;
        Selector.ItemsSource = SupportedThemes;
        string Theme = GetConfiguredTheme(Context);
        Selector.SelectedItem = Theme;
        ApplyTheme(Theme);

        Selector.SelectionChanged += ThemeSelector_SelectionChanged;
    }

    // ● properties
    /// <summary>
    /// Gets the theme choices used by the standard desktop applications.
    /// </summary>
    static public string[] StandardThemes => [SDefaultTheme, SLightTheme, SDarkTheme, SSlateTheme, SForestTheme, SCoffeeTheme];
}
