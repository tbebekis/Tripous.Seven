/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Displays and edits registered application configuration properties.
/// </summary>
public partial class ConfigDialog : Window
{
    // ● private fields
    Dictionary<ConfigPropertyDef, Control> fControls = new();
    Dictionary<ConfigPropertyDef, IConfigEditor> fEditors = new();
    readonly UserContext fUserContext;
    readonly bool fApplicationOnly;
    readonly ConfigDialogPacket fPacket;
    readonly Func<string, Task> fSaveJson;
    Dictionary<string, string> fInitialValues = new(StringComparer.OrdinalIgnoreCase);
    bool fLoading;

    // ● private methods
    IEnumerable<ConfigScope> GetEditableScopes()
    {
        if (fPacket != null)
        {
            foreach (ConfigScope Scope in fPacket.Scopes.Keys)
            {
                yield return Scope;
            }
            yield break;
        }

        if (fApplicationOnly)
        {
            yield return ConfigScope.System;
            yield break;
        }

        AppUser User = fUserContext?.CurrentUser;
        if (string.IsNullOrWhiteSpace(User?.Id))
            yield break;

        yield return ConfigScope.User;
        if (User.IsAdmin || User.IsGod)
        {
            if (!string.IsNullOrWhiteSpace(fUserContext.CompanyId))
                yield return ConfigScope.Company;
            yield return ConfigScope.System;
        }
    }
    ConfigScope GetScope()
    {
        if (cboScope.SelectedItem is ConfigScope Scope)
            return Scope;
        return ConfigScope.User;
    }
    string GetOwnerKey(ConfigScope Scope)
    {
        if (Scope == ConfigScope.System)
            return Config.SystemOwnerKey;
        if (Scope == ConfigScope.Company)
            return fUserContext?.CompanyId;
        return fUserContext?.CurrentUser?.Id;
    }
    string GetEffectiveValue(ConfigPropertyDef Def)
    {
        if (fPacket != null)
        {
            return fPacket.Scopes[GetScope()].First(Entry => Entry.Definition == Def).Value;
        }

        string Value = Config.GetValue(Def.Name, GetScope(), fUserContext);
        if (Value == null)
            Value = Config.GetValue(Def.Name, fUserContext);
        return Value;
    }
    /// <summary>
    /// Localizes explicit title keys and keeps the original name when no key was assigned.
    /// </summary>
    string GetTitle(ConfigPropertyDef Def)
    {
        return Def.IsTitleKeyEmpty ? Def.Name : Def.Title;
    }
    TextBlock CreateLabel(ConfigPropertyDef Def)
    {
        TextBlock Result = new();
        Result.Text = GetTitle(Def);
        Result.TextWrapping = Avalonia.Media.TextWrapping.Wrap;
        Result.Margin = new Thickness(0, 0, 8, 0);
        Result.VerticalAlignment = VerticalAlignment.Center;
        ToolTip.SetTip(Result, Def.Name);
        return Result;
    }
    TextBox CreateTextBox(string Text, bool IsReadOnly = false)
    {
        TextBox Result = new();
        Result.Text = Text ?? string.Empty;
        Result.IsReadOnly = IsReadOnly;
        return Result;
    }
    Control CreateScalarControl(ConfigPropertyDef Def)
    {
        string Value = GetEffectiveValue(Def);
        if (Def.Name == Ui.STheme)
        {
            string ThemeName = Ui.NormalizeThemeName(Value);
            int ThemeIndex = Array.IndexOf(Ui.SupportedThemes, ThemeName);
            ComboBox Result = new();
            Result.ItemsSource = Ui.SupportedThemes;
            Result.SelectedIndex = ThemeIndex >= 0 ? ThemeIndex : 0;
            return Result;
        }
        if (Def.Kind == ConfigValueKind.Boolean)
        {
            CheckBox Result = new();
            Result.IsChecked = Value != null && Convert.ToBoolean(Value, CultureInfo.InvariantCulture);
            return Result;
        }
        if (Def.Kind == ConfigValueKind.Lookup)
        {
            List<LookupItem> Items = fPacket != null
                ? fPacket.Scopes[GetScope()].First(Entry => Entry.Definition == Def).Choices
                    .Select(Choice => new LookupItem(Choice.Key, Choice.Value)).ToList()
                : DataRegistry.Lookups.Get(Def.TypeName).Create().GetList();
            ComboBox Result = new() { ItemsSource = Items };
            Result.SelectedItem = Items.FirstOrDefault(Item => string.Equals(
                Convert.ToString(Item.Value, CultureInfo.InvariantCulture), Value, StringComparison.Ordinal));
            return Result;
        }
        if (Def.Kind == ConfigValueKind.Decimal || Def.Kind == ConfigValueKind.Double)
        {
            NumericUpDown Result = new();
            if (decimal.TryParse(Value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal DecimalValue))
                Result.Value = DecimalValue;
            return Result;
        }
        if (Def.Kind == ConfigValueKind.Integer)
        {
            NumericUpDown Result = new();
            Result.Increment = 1;
            if (decimal.TryParse(Value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal DecimalValue))
                Result.Value = DecimalValue;
            return Result;
        }
        if (Def.Kind == ConfigValueKind.Memo)
        {
            TextBox Result = CreateTextBox(Value);
            Result.AcceptsReturn = true;
            Result.MinHeight = 120;
            return Result;
        }
        return CreateTextBox(Value);
    }
    string GetScalarValue(ConfigPropertyDef Def, Control Control)
    {
        if (Control is CheckBox CheckBox)
            return CheckBox.IsChecked == true ? "true" : "false";
        if (Control is NumericUpDown NumericUpDown)
            return NumericUpDown.Value.HasValue ? NumericUpDown.Value.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        if (Control is ComboBox ComboBox)
            return ComboBox.SelectedItem switch
            {
                LookupItem Item => Convert.ToString(Item.Value, CultureInfo.InvariantCulture) ?? string.Empty,
                string Text => Text,
                _ => string.Empty,
            };
        if (Control is TextBox TextBox)
            return TextBox.Text ?? string.Empty;
        return string.Empty;
    }
    /// <summary>
    /// Creates an editable object control or a read-only preview.
    /// </summary>
    Control CreateEditorControl(ConfigPropertyDef Def, Dictionary<ConfigPropertyDef, IConfigEditor> Editors)
    {
        if (string.IsNullOrWhiteSpace(Def.EditorClassName))
        {
            TextBox Result = CreateTextBox(GetEffectiveValue(Def), IsReadOnly: true);
            Result.AcceptsReturn = true;
            return Result;
        }
        IConfigEditor Editor = TypeStore.CreateInstance<IConfigEditor>(Def.EditorClassName);
        if (Editor is not Control Control)
            throw new InvalidOperationException($"Config editor '{Def.EditorClassName}' is not an Avalonia control.");
        Editor.LoadValue(Def, GetEffectiveValue(Def));
        Editors[Def] = Editor;
        return Control;
    }
    IEnumerable<ConfigPropertyDef> GetVisibleDefs()
    {
        ConfigScope Scope = GetScope();
        if (fPacket != null)
        {
            return fPacket.Scopes[Scope].Select(Entry => Entry.Definition)
                .OrderBy(Def => Def.GroupName).ThenBy(GetTitle);
        }

        return DataRegistry.ConfigProperties
            .Where(Def => Def.CanAccess(fUserContext))
            .Where(Def => Def.SupportsScope(Scope))
            .OrderBy(Def => Def.GroupName)
            .ThenBy(GetTitle);
    }
    /// <summary>
    /// Builds a settings group using the controls prepared for the requested scope.
    /// </summary>
    void AddScalarRows(StackPanel Panel, IEnumerable<ConfigPropertyDef> Defs, Dictionary<ConfigPropertyDef, Control> Controls)
    {
        foreach (ConfigPropertyDef Def in Defs)
        {
            Grid Row = new();
            Row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(300)));
            Row.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
            Row.Margin = new Thickness(0, 0, 0, 8);
            Row.Children.Add(CreateLabel(Def));
            Control Control = Controls[Def];
            Grid.SetColumn(Control, 1);
            Row.Children.Add(Control);
            Panel.Children.Add(Row);
        }
    }
    /// <summary>
    /// Displays each settings group in its own collapsible section.
    /// </summary>
    TabItem CreateScalarTab(Dictionary<ConfigPropertyDef, Control> Controls)
    {
        StackPanel Panel = new();
        Panel.Margin = new Thickness(10);
        Panel.Spacing = 8;
        foreach (IGrouping<string, ConfigPropertyDef> Group in Controls.Keys.GroupBy(
            Def => string.IsNullOrWhiteSpace(Def.GroupName) ? string.Empty : Def.GroupName))
        {
            StackPanel Rows = new();
            AddScalarRows(Rows, Group, Controls);
            Expander Section = new()
            {
                Header = Group.Key.Length == 0 ? "General" : Group.Key,
                Content = Rows,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
            };
            Panel.Children.Add(Section);
        }
        ScrollViewer ScrollViewer = new();
        ScrollViewer.Content = Panel;
        return new TabItem() { Header = "Settings", Content = ScrollViewer };
    }
    /// <summary>
    /// Prepares the new scope before replacing the current controls so a failed load keeps the draft.
    /// </summary>
    void LoadSettings()
    {
        List<ConfigPropertyDef> Defs = GetVisibleDefs().ToList();
        var Controls = Defs.Where(Def => Def.Kind != ConfigValueKind.Object)
            .ToDictionary(Def => Def, CreateScalarControl);
        Dictionary<ConfigPropertyDef, IConfigEditor> Editors = new();
        List<TabItem> Tabs = [CreateScalarTab(Controls)];
        foreach (ConfigPropertyDef Def in Defs.Where(Def => Def.Kind == ConfigValueKind.Object))
        {
            Control Control = CreateEditorControl(Def, Editors);
            Tabs.Add(new TabItem() { Header = GetTitle(Def), Content = Control });
        }

        var InitialValues = ReadValues(Controls, Editors).ToDictionary(StringComparer.OrdinalIgnoreCase);
        RefreshOwnerText();
        fControls = Controls;
        fEditors = Editors;
        fInitialValues = InitialValues;
        tabControl.Items.Clear();
        foreach (TabItem Tab in Tabs)
        {
            tabControl.Items.Add(Tab);
        }
        tabControl.SelectedIndex = 0;
    }
    /// <summary>
    /// Reads the displayed values, including the editor's own representation of an object.
    /// Objects without an editor are read-only and have no entry in either collection.
    /// </summary>
    IEnumerable<KeyValuePair<string, string>> ReadValues(Dictionary<ConfigPropertyDef, Control> Controls,
        Dictionary<ConfigPropertyDef, IConfigEditor> Editors)
    {
        foreach (var Pair in Controls)
        {
            yield return new KeyValuePair<string, string>(Pair.Key.Name, GetScalarValue(Pair.Key, Pair.Value));
        }
        foreach (var Pair in Editors)
        {
            yield return new KeyValuePair<string, string>(Pair.Key.Name, Pair.Value.SaveValue());
        }
    }
    /// <summary>
    /// Compares the current controls with the values captured after loading the scope.
    /// </summary>
    IEnumerable<KeyValuePair<string, string>> GetChanges()
    {
        return ReadValues(fControls, fEditors).Where(Pair => Pair.Value != fInitialValues[Pair.Key]);
    }
    void RefreshOwnerText()
    {
        if (fPacket != null)
        {
            txtOwner.Text = string.Empty;
            return;
        }

        string OwnerName = GetScope() switch
        {
            ConfigScope.Company => GetCompanyName(),
            ConfigScope.User => fUserContext?.CurrentUser?.UserName,
            _ => fApplicationOnly ? "Application" : Config.SystemOwnerKey,
        };
        txtOwner.Text = string.IsNullOrWhiteSpace(OwnerName) ? string.Empty : $"Owner: {OwnerName}";
    }
    string GetCompanyName()
    {
        string CompanyId = fUserContext?.CompanyId;
        if (string.IsNullOrWhiteSpace(CompanyId))
            return null;

        string Table = DbConfig.SysCompanyTableName;
        DataTableDef.ValidateIdentifier(Table);
        SqlStore Store = SqlStores.CreateDefaultSqlStore();
        return Store.SelectResult($"SELECT Name FROM {Table} WHERE Id = :Id", null,
            new SqlParams().Add("Id", CompanyId)) as string;
    }
    void SaveSettings()
    {
        ConfigScope Scope = GetScope();
        foreach (var Pair in fControls)
        {
            if (!Pair.Key.SupportsScope(Scope))
                continue;
            SaveValue(Pair.Key, GetScalarValue(Pair.Key, Pair.Value), Scope);
        }
        foreach (var Pair in fEditors)
        {
            if (!Pair.Key.SupportsScope(Scope))
                continue;
            SaveValue(Pair.Key, Pair.Value.SaveValue(), Scope);
        }
    }
    /// <summary>
    /// Saves a setting using the mode explicitly chosen by the application host.
    /// </summary>
    void SaveValue(ConfigPropertyDef Definition, string Value, ConfigScope Scope)
    {
        if (fApplicationOnly)
            Config.SetApplicationValue(Definition.Name, Value);
        else
            Config.SetValue(Definition.Name, Value, Scope, fUserContext);
    }
    /// <summary>
    /// Saves edited JSON settings or uses the original direct settings path.
    /// </summary>
    async Task OkButtonClickAsync()
    {
        try
        {
            if (fSaveJson == null)
            {
                SaveSettings();
            }
            else
            {
                Dictionary<string, string> Values = GetChanges().ToDictionary();
                if (Values.Count > 0)
                {
                    IsEnabled = false;
                    await fSaveJson(Json.Serialize(new ConfigDialogChanges(GetScope(), Values)));
                }
            }

            Close();
        }
        catch (Exception e)
        {
            txtMessage.Text = e.Message;
            IsEnabled = true;
        }
    }
    /// <summary>
    /// Keeps the current controls intact until the user accepts discarding their edits.
    /// </summary>
    async Task ScopeChangedAsync(SelectionChangedEventArgs Args)
    {
        if (fLoading || Args.RemovedItems.Count == 0 || Args.RemovedItems[0] is not ConfigScope Previous)
        {
            return;
        }

        fLoading = true;
        try
        {
            ConfigScope Requested = GetScope();
            if (GetChanges().Any())
            {
                cboScope.SelectedItem = Previous;
                if (!await MessageBox.YesNo("Discard changes and switch settings scope?", this))
                {
                    return;
                }
                cboScope.SelectedItem = Requested;
            }
            txtMessage.Text = string.Empty;
            LoadSettings();
        }
        catch (Exception Error)
        {
            cboScope.SelectedItem = Previous;
            txtMessage.Text = Error.Message;
        }
        finally
        {
            fLoading = false;
        }
    }

    // ● constructors
    /// <summary>
    /// Constructor.
    /// </summary>
    public ConfigDialog() : this(null)
    {
    }
    /// <summary>
    /// Creates the dialog for the user and active company supplied by the host.
    /// </summary>
    public ConfigDialog(UserContext Context) : this(Context, false)
    {
    }
    /// <summary>
    /// Initializes the dialog for user settings or for an application without accounts.
    /// </summary>
    ConfigDialog(UserContext Context, bool ApplicationOnly, ConfigDialogPacket Packet = null, Func<string, Task> SaveJson = null)
    {
        fPacket = Packet;
        fSaveJson = SaveJson;
        fApplicationOnly = ApplicationOnly;
        fUserContext = Context;
        InitializeComponent();
        fLoading = true;
        ConfigScope[] Scopes = GetEditableScopes().ToArray();
        cboScope.ItemsSource = Scopes;
        btnOK.IsEnabled = Scopes.Length > 0;
        if (Scopes.Length > 0)
        {
            cboScope.SelectedItem = Scopes.Contains(ConfigScope.User) ? ConfigScope.User : Scopes[0];
            LoadSettings();
        }
        fLoading = false;
        cboScope.SelectionChanged += async (Sender, Args) => await ScopeChangedAsync(Args);
        btnOK.Click += async (Sender, Args) => await OkButtonClickAsync();
        btnCancel.Click += (Sender, Args) => Close();
        Loaded += (Sender, Args) => btnCancel.Focus(NavigationMethod.Tab, KeyModifiers.None);
    }

    // ● static public methods
    /// <summary>
    /// Shows the dialog modally.
    /// </summary>
    static public async Task ShowModal(UserContext Context, Control Caller = null)
    {
        ConfigDialog Dialog = new(Context);
        await Dialog.ShowDialog((Caller ?? Ui.MainWindow).GetOwnerWindow());
    }
    /// <summary>
    /// Shows the configuration dialog using a JSON packet and a JSON save callback.
    /// </summary>
    static public async Task ShowJsonModal(string Text, Func<string, Task> SaveJson, Control Caller)
    {
        await ShowJsonModal(Text, SaveJson, Caller, null);
    }

    /// <summary>
    /// Shows the settings packet and optionally allows editing the client's local API address.
    /// </summary>
    static public async Task ShowJsonModal(string Text, Func<string, Task> SaveJson, Control Caller,
        Func<Window, Task> EditRemoteConnection)
    {
        ArgumentNullException.ThrowIfNull(SaveJson);
        ConfigDialogPacket Packet = Json.Deserialize<ConfigDialogPacket>(Text)
            ?? throw new InvalidOperationException("The settings packet is empty.");
        ConfigDialog Dialog = new(null, false, Packet, SaveJson);
        if (EditRemoteConnection != null)
        {
            Dialog.btnRemoteConnection.IsVisible = true;
            Dialog.btnRemoteConnection.Click += async (_, _) => await EditRemoteConnection(Dialog);
        }
        await Dialog.ShowDialog((Caller ?? Ui.MainWindow).GetOwnerWindow());
    }
    /// <summary>
    /// Shows system settings for a local application that does not use accounts.
    /// </summary>
    static public async Task ShowApplicationSettings(Control Caller = null)
    {
        ConfigDialog Dialog = new(null, true);
        await Dialog.ShowDialog((Caller ?? Ui.MainWindow).GetOwnerWindow());
    }
}
