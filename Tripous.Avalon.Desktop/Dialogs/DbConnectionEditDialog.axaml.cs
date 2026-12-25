/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Dialog used to edit database connection information.
/// </summary>
public partial class DbConnectionEditDialog : Window
{
    // ● private fields
    /// <summary>
    /// True while connection information is being loaded.
    /// </summary>
    private bool fLoading;
    private List<DbConProp> fOriginal = [];
    private List<DbConProp> fInitialControls = [];
    /// <summary>
    /// The dialog result.
    /// </summary>
    bool DialogResult;

    // ● private methods
    /// <summary>
    /// Returns the selected database connection adapter.
    /// </summary>
    /// <returns>The selected database connection adapter.</returns>
    private DbConAdapter GetAdapter()
    {
        return DbConAdapters.Get((DbServerType)cboDbServerType.SelectedItem);
    }
    /// <summary>
    /// Returns a connection property definition.
    /// </summary>
    /// <param name="PropType">The connection property type.</param>
    /// <returns>The connection property definition, if any; otherwise, null.</returns>
    private DbConPropDef GetPropDef(DbConPropType PropType)
    {
        return GetAdapter().PropDefs.FirstOrDefault(item => item.PropType == PropType);
    }
    /// <summary>
    /// Returns true when a connection property type is supported by the selected adapter.
    /// </summary>
    /// <param name="PropType">The connection property type.</param>
    /// <returns>True if the property is supported; otherwise, false.</returns>
    private bool IsValidProp(DbConPropType PropType)
    {
        return GetAdapter().IsValid(PropType);
    }
    /// <summary>
    /// Configures a text box for a connection property.
    /// </summary>
    /// <param name="TextBox">The text box.</param>
    /// <param name="Label">The label.</param>
    /// <param name="PropType">The connection property type.</param>
    private void SetTextBox(TextBox TextBox, TextBlock Label, DbConPropType PropType)
    {
        var def = GetPropDef(PropType);
        var isValid = def != null;
        TextBox.IsEnabled = isValid;
        TextBox.Text = "";
        Label.IsEnabled = isValid;
        if (isValid)
        {
            Label.Text = def.Label;
            if (fOriginal.Count == 0)
            {
                TextBox.Text = def.DefaultValue;
            }
        }
    }
    /// <summary>
    /// Configures a check box for a connection property.
    /// </summary>
    /// <param name="CheckBox">The check box.</param>
    /// <param name="PropType">The connection property type.</param>
    private void SetCheckBox(CheckBox CheckBox, DbConPropType PropType)
    {
        var def = GetPropDef(PropType);
        CheckBox.IsEnabled = def != null;
        CheckBox.IsChecked = false;
    }
    /// <summary>
    /// Configures the SSL mode combo box.
    /// </summary>
    private void SetSslMode()
    {
        var def = GetPropDef(DbConPropType.SslMode);
        var isValid = def != null;
        lblSslMode.IsEnabled = isValid;
        cboSslMode.IsEnabled = isValid;
        cboSslMode.ItemsSource = isValid ? def.ValidValues : Array.Empty<string>();
        cboSslMode.SelectedIndex = -1;
        if (fOriginal.Count == 0 && isValid && def.ValidValues.Length > 0)
            cboSslMode.SelectedIndex = 0;
    }
    /// <summary>
    /// Applies the selected database provider to the UI controls.
    /// </summary>
    private void ApplyProvider()
    {
        if (fLoading)
            return;
        fOriginal = [];
        if (ConnectionInfo != null && ConnectionInfo.DbServerType == GetAdapter().ServerType
            && !string.IsNullOrWhiteSpace(ConnectionInfo.ConnectionString))
        {
            fOriginal = GetAdapter().Parse(ConnectionInfo.ConnectionString);
        }
        SetTextBox(edtServer, lblServer, DbConPropType.Server);
        SetTextBox(edtPort, lblPort, DbConPropType.Port);
        SetTextBox(edtDatabase, lblDatabase, DbConPropType.Database);
        SetTextBox(edtUserId, lblUserId, DbConPropType.UserId);
        SetTextBox(edtPassword, lblPassword, DbConPropType.Password);
        SetCheckBox(chIntegratedSecurity, DbConPropType.IntegratedSecurity);
        SetCheckBox(chTrustServerCertificate, DbConPropType.TrustServerCertificate);
        SetSslMode();
        SetTextBox(edtCharset, lblCharset, DbConPropType.Charset);
        foreach (DbConProp Prop in fOriginal)
        {
            SetPropToControls(Prop);
        }
        fInitialControls = ReadControls();
        edtConnectionString.Text = "";
        txtMessage.Text = "";
    }
    /// <summary>
    /// Returns trimmed text from a text box.
    /// </summary>
    /// <param name="TextBox">The text box.</param>
    /// <returns>The trimmed text.</returns>
    private string GetText(TextBox TextBox)
    {
        return TextBox.Text == null ? "" : TextBox.Text.Trim();
    }
    /// <summary>
    /// Adds a connection property to a list when valid.
    /// </summary>
    /// <param name="Props">The property list.</param>
    /// <param name="PropType">The connection property type.</param>
    /// <param name="Value">The property value.</param>
    private void AddProp(List<DbConProp> Props, DbConPropType PropType, string Value)
    {
        if (IsValidProp(PropType) && !string.IsNullOrEmpty(Value))
            Props.Add(new DbConProp { PropType = PropType, Value = Value });
    }
    /// <summary>
    /// Returns connection properties from the UI controls.
    /// </summary>
    /// <returns>The connection properties.</returns>
    private List<DbConProp> ReadControls()
    {
        var result = new List<DbConProp>();
        AddProp(result, DbConPropType.Server, GetText(edtServer));
        AddProp(result, DbConPropType.Port, GetText(edtPort));
        AddProp(result, DbConPropType.Database, GetText(edtDatabase));
        AddProp(result, DbConPropType.UserId, GetText(edtUserId));
        AddProp(result, DbConPropType.Password, edtPassword.Text);
        if (IsValidProp(DbConPropType.IntegratedSecurity))
            AddProp(result, DbConPropType.IntegratedSecurity, chIntegratedSecurity.IsChecked == true ? "True" : "False");
        if (IsValidProp(DbConPropType.TrustServerCertificate))
            AddProp(result, DbConPropType.TrustServerCertificate, chTrustServerCertificate.IsChecked == true ? "True" : "False");
        if (IsValidProp(DbConPropType.SslMode) && cboSslMode.SelectedItem != null)
            AddProp(result, DbConPropType.SslMode, cboSslMode.SelectedItem.ToString());
        AddProp(result, DbConPropType.Charset, GetText(edtCharset));
        return result;
    }
    /// <summary>
    /// Preserves unedited values, including explicit empty values and driver options
    /// that have no matching control. Missing options remain absent until edited.
    /// </summary>
    private List<DbConProp> GetPropsFromControls()
    {
        List<DbConProp> Current = ReadControls();
        if (fOriginal.Count == 0)
        {
            return Current;
        }
        List<DbConProp> Result = [.. fOriginal];
        foreach (DbConPropDef Def in GetAdapter().PropDefs)
        {
            DbConProp Edited = Current.Find(Def.PropType);
            if (Edited?.Value != fInitialControls.Find(Def.PropType)?.Value)
            {
                Result.RemoveAll(Item => Item.PropType == Def.PropType);
                if (Edited != null)
                {
                    Result.Add(Edited);
                }
            }
        }
        return Result;
    }
    /// <summary>
    /// Applies a connection property to the UI controls.
    /// </summary>
    /// <param name="Prop">The connection property.</param>
    private void SetPropToControls(DbConProp Prop)
    {
        if (Prop.PropType == DbConPropType.Server)
            edtServer.Text = Prop.Value;
        else if (Prop.PropType == DbConPropType.Port)
            edtPort.Text = Prop.Value;
        else if (Prop.PropType == DbConPropType.Database)
            edtDatabase.Text = Prop.Value;
        else if (Prop.PropType == DbConPropType.UserId)
            edtUserId.Text = Prop.Value;
        else if (Prop.PropType == DbConPropType.Password)
            edtPassword.Text = Prop.Value;
        else if (Prop.PropType == DbConPropType.IntegratedSecurity)
            chIntegratedSecurity.IsChecked = string.Equals(Prop.Value, "True", StringComparison.OrdinalIgnoreCase);
        else if (Prop.PropType == DbConPropType.TrustServerCertificate)
            chTrustServerCertificate.IsChecked = string.Equals(Prop.Value, "True", StringComparison.OrdinalIgnoreCase);
        else if (Prop.PropType == DbConPropType.SslMode)
            cboSslMode.SelectedItem = Prop.Value;
        else if (Prop.PropType == DbConPropType.Charset)
            edtCharset.Text = Prop.Value;
    }
    /// <summary>
    /// Loads connection information to the UI controls.
    /// </summary>
    private void LoadConnectionInfo()
    {
        fLoading = true;
        edtName.Text = ConnectionInfo.Name;
        cboDbServerType.ItemsSource = Enum.GetValues(typeof(DbServerType));
        cboDbServerType.SelectedItem = ConnectionInfo.DbServerType;
        edtCommandTimeoutSeconds.Text = ConnectionInfo.CommandTimeoutSeconds.ToString();
        fLoading = false;
        ApplyProvider();
    }
    /// <summary>
    /// Validates the connection information.
    /// </summary>
    /// <returns>True if the connection information is valid; otherwise, false.</returns>
    private bool Validate(out int CommandTimeoutSeconds)
    {
        CommandTimeoutSeconds = 0;
        txtMessage.Text = "";
        if (string.IsNullOrWhiteSpace(GetText(edtName)))
        {
            txtMessage.Text = "Name is required.";
            return false;
        }
        foreach (var def in GetAdapter().PropDefs.Where(item => item.IsRequired))
        {
            var value = GetPropsFromControls().FirstOrDefault(item => item.PropType == def.PropType);
            if (value == null || string.IsNullOrWhiteSpace(value.Value))
            {
                txtMessage.Text = def.Label + " is required.";
                return false;
            }
        }
        if (!int.TryParse(GetText(edtCommandTimeoutSeconds), out CommandTimeoutSeconds) || CommandTimeoutSeconds < 0)
        {
            txtMessage.Text = "Command timeout must be a whole number from 0 to 2147483647 seconds.";
            tabControl.SelectedItem = tabProps;
            edtCommandTimeoutSeconds.Focus();
            return false;
        }
        return true;
    }
    /// <summary>
    /// Constructs the connection string from the UI controls.
    /// </summary>
    /// <returns>The constructed connection string.</returns>
    private string ConstructConnectionString()
    {
        return GetAdapter().Construct(GetPropsFromControls());
    }
    /// <summary>
    /// Updates the connection string preview.
    /// </summary>
    private void UpdateConnectionStringPreview()
    {
        try
        {
            List<DbConProp> Preview = [];
            foreach (DbConProp Item in GetPropsFromControls())
            {
                if (Item.PropType is DbConPropType.Password or DbConPropType.Other)
                {
                    Preview.Add(new DbConProp { PropType = Item.PropType, Keyword = Item.Keyword, Value = "********" });
                }
                else
                {
                    Preview.Add(Item);
                }
            }
            edtConnectionString.Text = GetAdapter().Construct(Preview);
        }
        catch (Exception ex)
        {
            edtConnectionString.Text = ex.Message;
        }
    }
    /// <summary>
    /// Saves the UI values to the connection information.
    /// </summary>
    private void SaveConnectionInfo(int CommandTimeoutSeconds)
    {
        string Native = ConstructConnectionString();
        ConnectionInfo.Name = GetText(edtName);
        ConnectionInfo.DbServerType = (DbServerType)cboDbServerType.SelectedItem;
        ConnectionInfo.CommandTimeoutSeconds = CommandTimeoutSeconds;
        ConnectionInfo.ConnectionString = Native;
    }
    /// <summary>
    /// Prevents closing the dialog while the connection test is pending.
    /// </summary>
    private void PreventClose(object Sender, WindowClosingEventArgs Args)
    {
        Args.Cancel = true;
    }
    /// <summary>
    /// Tests the validated connection information.
    /// </summary>
    private async Task TestConnection()
    {
        string ConnectionString = ConstructConnectionString();
        SqlProvider Provider = SqlProviders.GetSqlProvider(GetAdapter().ServerType);
        if (Provider.ServerType == DbServerType.Sqlite)
        {
            // Test Connection must never create a missing SQLite file.
            Microsoft.Data.Sqlite.SqliteConnectionStringBuilder Settings = new(ConnectionString);
            if (Settings.Mode == Microsoft.Data.Sqlite.SqliteOpenMode.ReadWriteCreate)
                Settings.Mode = Microsoft.Data.Sqlite.SqliteOpenMode.ReadWrite;
            ConnectionString = Settings.ConnectionString;
        }

        using (DbConnection Connection = Provider.CreateConnection(ConnectionString))
        {
            await Connection.OpenAsync();
        }
        txtMessage.Text = "Connection succeeded.";
    }
    
    /// <summary>
    /// Handles the Test Connection button click.
    /// </summary>
    /// <param name="Sender">The event sender.</param>
    /// <param name="Args">The routed event arguments.</param>
    private async void btnTestConnection_Click(object Sender, RoutedEventArgs Args)
    {
        if (!IsEnabled)
        {
            return;
        }
        try
        {
            if (!Validate(out _))
            {
                return;
            }
            Closing += PreventClose;
            IsEnabled = false;
            txtMessage.Text = "Testing connection...";
            await TestConnection();
        }
        catch (Exception ex)
        {
            txtMessage.Text = ex.Message;
        }
        finally
        {
            Closing -= PreventClose;
            IsEnabled = true;
        }
    }
    /// <summary>
    /// Handles the OK button click.
    /// </summary>
    /// <param name="Sender">The event sender.</param>
    /// <param name="Args">The routed event arguments.</param>
    private void btnOK_Click(object Sender, RoutedEventArgs Args)
    {
        try
        {
            if (!IsEnabled || !Validate(out int CommandTimeoutSeconds))
            {
                return;
            }
            SaveConnectionInfo(CommandTimeoutSeconds);
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            txtMessage.Text = ex.Message;
        }
    }
    /// <summary>
    /// Handles the Cancel button click.
    /// </summary>
    /// <param name="Sender">The event sender.</param>
    /// <param name="Args">The routed event arguments.</param>
    private void btnCancel_Click(object Sender, RoutedEventArgs Args)
    {
        if (!IsEnabled)
        {
            return;
        }
        DialogResult = false;
        Close();
    }
    /// <summary>
    /// Handles database server type selection changes.
    /// </summary>
    /// <param name="Sender">The event sender.</param>
    /// <param name="Args">The selection changed event arguments.</param>
    private void cboDbServerType_SelectionChanged(object Sender, SelectionChangedEventArgs Args)
    {
        ApplyProvider();
    }
    /// <summary>
    /// Handles tab selection changes.
    /// </summary>
    /// <param name="Sender">The event sender.</param>
    /// <param name="Args">The selection changed event arguments.</param>
    private void tabControl_SelectionChanged(object Sender, SelectionChangedEventArgs Args)
    {
        if (tabControl.SelectedItem == tabConnectionString)
            UpdateConnectionStringPreview();
    }

    // ● constructor
    /// <summary>
    /// Initializes a new instance of the <see cref="DbConnectionEditDialog"/> class.
    /// </summary>
    public DbConnectionEditDialog()
    {
        InitializeComponent();
        cboDbServerType.SelectionChanged += cboDbServerType_SelectionChanged;
        tabControl.SelectionChanged += tabControl_SelectionChanged;
        btnTestConnection.Click += btnTestConnection_Click;
        btnOK.IsDefault = true;
        btnCancel.IsCancel = true;
        btnOK.Click += btnOK_Click;
        btnCancel.Click += btnCancel_Click;
        
        this.Loaded += async (s, e) =>
        {
            btnCancel.Focus();
        };
    }

    // ● static public methods
    /// <summary>
    /// Shows the dialog modally.
    /// </summary>
    /// <param name="ConnectionInfo">The connection information to edit.</param>
    /// <param name="Caller">The caller control.</param>
    /// <param name="AllowConnectionTest">Whether to offer a connection test on this machine.</param>
    /// <returns>True if the dialog was accepted; otherwise, false.</returns>
    static public async Task<bool> ShowModal(DbConnectionInfo ConnectionInfo, Control Caller = null,
        bool AllowConnectionTest = true)
    {
        if (Caller == null)
            Caller = Ui.MainWindow;
        Window parent = Caller.GetOwnerWindow();
        var dialog = new DbConnectionEditDialog();
        dialog.ConnectionInfo = ConnectionInfo;
        dialog.btnTestConnection.IsVisible = AllowConnectionTest;
        dialog.LoadConnectionInfo();
        await dialog.ShowDialog(parent);
        return dialog.DialogResult;
    }

    /// <summary>
    /// Shows the active connection metadata in the connection dialog without editing.
    /// </summary>
    static public async Task ShowInfo(string Name, DbServerType Provider, int CommandTimeout, Control Caller)
    {
        DbConnectionEditDialog Dialog = new()
        {
            Title = "Connection Info",
            Height = double.NaN,
            SizeToContent = SizeToContent.Height,
        };
        Dialog.edtName.Text = Name;
        Dialog.cboDbServerType.ItemsSource = new[] { Provider };
        Dialog.cboDbServerType.SelectedItem = Provider;
        Dialog.edtCommandTimeoutSeconds.Text = CommandTimeout.ToString();
        Dialog.edtName.IsReadOnly = true;
        Dialog.cboDbServerType.IsEnabled = false;
        Dialog.edtCommandTimeoutSeconds.IsReadOnly = true;
        foreach (Control Child in Dialog.gridProperties.Children)
        {
            Child.IsVisible = Grid.GetRow(Child) < 2;
        }
        Dialog.gridProperties.RowDefinitions = new RowDefinitions("Auto,Auto,Auto");
        Grid.SetRow(Dialog.lblCommandTimeoutSeconds, 2);
        Grid.SetRow(Dialog.edtCommandTimeoutSeconds, 2);
        Dialog.lblCommandTimeoutSeconds.IsVisible = true;
        Dialog.edtCommandTimeoutSeconds.IsVisible = true;
        Dialog.tabConnectionString.IsVisible = false;
        Dialog.btnTestConnection.IsVisible = false;
        Dialog.btnOK.IsEnabled = false;
        Dialog.btnCancel.Content = "Close";
        await Dialog.ShowDialog(Caller.GetOwnerWindow());
    }

    // ● properties
    /// <summary>
    /// Gets or sets the connection information being edited.
    /// </summary>
    public DbConnectionInfo ConnectionInfo { get; set; }
}
