/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Displays database connections and their schema metadata in a tree view.
/// </summary>
public partial class DbConnectionExplorerControl : UserControl
{
    // ● private fields
    /// <summary>
    /// The connection list displayed by the control.
    /// </summary>
    ObservableCollection<DbConnectionInfo> fConnections = new();
    /// <summary>
    /// The explorer options.
    /// </summary>
    DbConnectionExplorerOptions fOptions = new();

    // ● private
    async void AnyClick(object Sender, RoutedEventArgs Args)
    {
        if (Sender == btnSqlEditor)
            await ShowSqlEditor();
        else if (Sender == btnInsert)
            await Insert();
        else if (Sender == btnEdit)
            await Edit();
        else if (Sender == btnDelete)
            await Delete();
        else if (Sender == btnToggleConnect)
            await ToggleConnect();
        else if (Sender == btnRefreshSchema)
            await RefreshSchema();
        else if (Sender == btnExpandAll)
            ExpandAllConnected();
        else if (Sender == btnCollapseAll)
            CollapseAllConnected();
        else if (Sender == btnShowSourceCode)
            ShowCode(ShowCodeMode.SourceCode);
        else if (Sender == btnShowFieldList)
            ShowCode(ShowCodeMode.FieldList);
        else if (Sender == btnSelectTableOrView)
            ShowCode(ShowCodeMode.Select);
        else if (Sender == mnuExpand)
            Expand();
        else if (Sender == mnuCollapse)
            Collapse();
        else if (Sender == mnuShowSourceCode)
            ShowCode(ShowCodeMode.SourceCode);
        else if (Sender == mnuShowFieldList)
            ShowCode(ShowCodeMode.FieldList);
        else if (Sender == mnuSelectTableOrView)
            ShowCode(ShowCodeMode.Select);
    }
    void Tv_SelectionChanged(object Sender, SelectionChangedEventArgs Args)
    {
        SelectedNodeChanged();
    }
    async void Tv_DoubleTapped(object Sender, RoutedEventArgs Args)
    {
        await ConnectSchema();
    }
    void Tv_OnKeyDown(object Sender, KeyEventArgs Args)
    {
        if (Args.KeyModifiers == KeyModifiers.Control)
        {
            if (Args.Key == Key.OemPlus || Args.Key == Key.Add)
            {
                Expand();
                Args.Handled = true;
            }
            else if (Args.Key == Key.OemMinus || Args.Key == Key.Subtract)
            {
                Collapse();
                Args.Handled = true;
            }
        }
    }
    void TvMenu_OnOpening(object Sender, CancelEventArgs Args)
    {
        if (tv.SelectedItem == null)
        {
            Args.Cancel = true;
            return;
        }
        TreeViewItem Node = tv.SelectedItem as TreeViewItem;
        bool Flag = Node != null && (Node.Tag is DbMetaTable || Node.Tag is DbMetaView);
        mnuShowSourceCode.IsEnabled = Flag;
        mnuShowFieldList.IsEnabled = Flag;
        mnuSelectTableOrView.IsEnabled = Flag;
    }
    void ApplyOptions()
    {
        ToolBarContainer.IsVisible = Options.ShowToolBar;
        btnInsert.IsVisible = Options.AllowAddConnections;
        btnEdit.IsVisible = Options.AllowEditConnections;
        btnDelete.IsVisible = Options.AllowDeleteConnections;
    }
    void Log(string Text)
    {
        if (!string.IsNullOrWhiteSpace(Text))
            LogMessage?.Invoke(this, Text);
    }
    StackPanel CreateHeader(string Text, string ImageFileName, bool Bold = false)
    {
        StackPanel Result = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        Image Image = AvaloniaAssets.FindImage16(ImageFileName);
        if (Image != null)
            Result.Children.Add(Image);
        Result.Children.Add(new TextBlock { Text = Text, FontWeight = Bold ? FontWeight.SemiBold : FontWeight.Normal });
        return Result;
    }
    TreeViewItem CreateNode(string Text, string ImageFileName, object Tag = null, bool Bold = false)
    {
        return new TreeViewItem { Header = CreateHeader(Text, ImageFileName, Bold), Tag = Tag };
    }
    TreeViewItem FindSchemaNode()
    {
        TreeViewItem Current = tv.SelectedItem as TreeViewItem;
        while (Current != null)
        {
            if (Current.Tag is DbSchema)
                return Current;
            Current = Current.Parent as TreeViewItem;
        }
        return null;
    }
    DbSchema FindSchema()
    {
        TreeViewItem Node = FindSchemaNode();
        return Node?.Tag as DbSchema;
    }
    void SelectedNodeChanged()
    {
        TreeViewItem SchemaNode = FindSchemaNode();
        if (SchemaNode == null)
        {
            SelectedConnection = null;
            ConnectionSelected?.Invoke(this, new DbConnectionExplorerEventArgs(null));
            return;
        }
        DbSchema Schema = SchemaNode.Tag as DbSchema;
        SelectedConnection = Schema.ConnectionInfo;
        ToolTip.SetTip(btnToggleConnect, Schema.IsLoaded ? "Disconnect" : "Connect");
        AvaloniaAssets.SetImage(imgToggleConnect, Schema.IsLoaded ? "database.png" : "database_green.png");
        ConnectionSelected?.Invoke(this, new DbConnectionExplorerEventArgs(SelectedConnection));
    }
    /// <summary>
    /// Validates the complete list before registering schemas or replacing the current selection.
    /// </summary>
    void DisplayConnections(ObservableCollection<DbConnectionInfo> Items)
    {
        HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase);
        foreach (DbConnectionInfo Item in Items)
        {
            if (string.IsNullOrWhiteSpace(Item?.Name) || !Names.Add(Item.Name))
            {
                throw new ArgumentException("Connection names must be nonblank and unique.", nameof(Items));
            }
            if (HasForeignSchema(Item.Name, Item))
            {
                throw new ArgumentException($"The schema belongs to another connection: {Item.Name}", nameof(Items));
            }
        }

        tv.SelectionChanged -= Tv_SelectionChanged;
        try
        {
            fConnections = Items;
            tv.SelectedItem = null;
            tv.Items.Clear();
            foreach (DbConnectionInfo ConnectionInfo in Connections)
            {
                AddSchemaNode(ConnectionInfo.Schema);
            }
            if (tv.Items.Count > 0)
            {
                tv.SelectedItem = tv.Items[0];
            }
        }
        finally
        {
            tv.SelectionChanged += Tv_SelectionChanged;
        }
        SelectedNodeChanged();
    }
    /// <summary>
    /// Restores the existing metadata when rebuilding a loaded connection's tree.
    /// </summary>
    TreeViewItem AddSchemaNode(DbSchema Schema)
    {
        TreeViewItem Result = CreateNode(Schema.Name, "database.png", Schema);
        tv.Items.Add(Result);
        if (Schema.IsLoaded)
        {
            UpdateSchemaNodeAfterLoad(Result, Schema);
        }
        return Result;
    }
    void UpdateSchemaNodeAfterLoad(TreeViewItem RootNode, DbSchema Schema)
    {
        if (RootNode.Header is StackPanel Stack && Stack.Children.OfType<Image>().FirstOrDefault() is Image Image)
            AvaloniaAssets.SetImage(Image, "database_green.png");
        RootNode.Items.Clear();
        if (Schema.Tables.Any())
        {
            TreeViewItem TablesFolder = CreateNode("Tables", "folder.png", Bold: true);
            foreach (DbMetaTable Table in Schema.Tables)
            {
                TreeViewItem TableNode = CreateNode(Table.Name, "table.png", Table);
                TreeViewItem ColumnsFolder = CreateNode("Columns", "folder.png", Bold: true);
                foreach (DbMetaColumn Column in Table.Columns)
                {
                    ColumnsFolder.Items.Add(CreateNode(Column.DisplayText, "item16.png", Column));
                }
                TableNode.Items.Add(ColumnsFolder);
                TreeViewItem IndexesFolder = CreateNode("Indexes", "folder.png", Bold: true);
                foreach (DbMetaIndex Index in Table.Indexes)
                {
                    IndexesFolder.Items.Add(CreateNode(Index.DisplayText, "item16.png", Index));
                }
                TableNode.Items.Add(IndexesFolder);
                TreeViewItem ConstraintsFolder = CreateNode("Constraints", "folder.png", Bold: true);
                foreach (DbMetaConstraint Constraint in Table.Constraints)
                {
                    ConstraintsFolder.Items.Add(CreateNode(Constraint.DisplayText, "item16.png", Constraint));
                }
                TableNode.Items.Add(ConstraintsFolder);
                TreeViewItem TriggersFolder = CreateNode("Triggers", "folder.png", Bold: true);
                foreach (DbMetaTrigger Trigger in Table.Triggers)
                {
                    TriggersFolder.Items.Add(CreateNode(Trigger.DisplayText, "item16.png", Trigger));
                }
                TableNode.Items.Add(TriggersFolder);
                TablesFolder.Items.Add(TableNode);
            }
            RootNode.Items.Add(TablesFolder);
        }
        if (Schema.Views.Any())
        {
            TreeViewItem ViewsFolder = CreateNode("Views", "folder.png", Bold: true);
            foreach (DbMetaView View in Schema.Views)
            {
                TreeViewItem ViewNode = CreateNode(View.Name, "table.png", View);
                TreeViewItem ColumnsFolder = CreateNode("Columns", "folder.png", Bold: true);
                foreach (DbMetaColumn Column in View.Columns)
                {
                    ColumnsFolder.Items.Add(CreateNode(Column.DisplayText, "item16.png", Column));
                }
                ViewNode.Items.Add(ColumnsFolder);
                ViewsFolder.Items.Add(ViewNode);
            }
            RootNode.Items.Add(ViewsFolder);
        }
        RootNode.IsExpanded = true;
    }
    async Task ShowSqlEditor()
    {
        TreeViewItem Node = FindSchemaNode();
        if (Node == null)
            return;
        DbSchema Schema = Node.Tag as DbSchema;
        if (!Schema.IsLoaded)
            return;
        OpenSqlRequested?.Invoke(this, new DbConnectionExplorerEventArgs(Schema.ConnectionInfo));
    }
    /// <summary>
    /// Detects a shared schema registered by a different connection instance.
    /// </summary>
    static bool HasForeignSchema(string Name, DbConnectionInfo Connection)
    {
        DbSchema Registered = DbSchemas.Find(Name);
        return Registered != null && !ReferenceEquals(Registered.ConnectionInfo, Connection);
    }
    /// <summary>
    /// Checks the proposed name against both the explorer and the shared registry.
    /// </summary>
    bool HasNameConflict(string Name, DbConnectionInfo Current)
    {
        return HasForeignSchema(Name, Current) || Connections.Any(Item =>
            Item != Current && string.Equals(Item.Name, Name, StringComparison.OrdinalIgnoreCase));
    }
    /// <summary>
    /// Adds a new connection after checking ownership of its name.
    /// </summary>
    async Task Insert()
    {
        if (!Options.AllowAddConnections)
        {
            return;
        }
        DbConnectionInfo ConnectionInfo = new DbConnectionInfo();
        bool Flag = await DbConnectionEditDialog.ShowModal(ConnectionInfo, this);
        if (!Flag)
        {
            return;
        }
        if (HasNameConflict(ConnectionInfo.Name, null))
        {
            await MessageBox.Error($"Connection '{ConnectionInfo.Name}' already exists.", this);
            return;
        }
        Connections.Add(ConnectionInfo);
        if (Options.PersistConnectionChanges)
        {
            Db.Connections.Save();
        }
        TreeViewItem Node = AddSchemaNode(ConnectionInfo.Schema);
        tv.SelectedItem = Node;
        await CreateDatabaseIfNeeded(ConnectionInfo);
        SelectedNodeChanged();
    }
    /// <summary>
    /// Confirms that the displayed instance still belongs to the assigned list.
    /// </summary>
    DbConnectionInfo FindDisplayedConnection(DbSchema Schema)
    {
        return Connections.Contains(Schema.ConnectionInfo) ? Schema.ConnectionInfo : null;
    }
    /// <summary>
    /// Unloads only the edited connection's metadata and preserves any replacement registration.
    /// </summary>
    void ReleaseSchema(TreeViewItem Node, DbConnectionInfo Connection, bool RemoveRegistration)
    {
        DbSchema Schema = (DbSchema)Node.Tag;
        if (Schema.ConnectionInfo == Connection)
        {
            DisconnectSchema(Schema, Node);
            if (RemoveRegistration && DbSchemas.Find(Connection.Name) == Schema)
            {
                DbSchemas.Remove(Connection.Name);
            }
        }
    }
    /// <summary>
    /// Edits a draft so cancellation and name conflicts leave the connection and tree intact.
    /// </summary>
    async Task Edit()
    {
        if (!Options.AllowEditConnections)
        {
            return;
        }
        TreeViewItem SchemaNode = FindSchemaNode();
        if (SchemaNode == null)
        {
            return;
        }
        DbConnectionInfo Connection = FindDisplayedConnection((DbSchema)SchemaNode.Tag);
        if (Connection == null)
        {
            return;
        }
        DbConnectionInfo Draft = new()
        {
            Name = Connection.Name,
            DbServerType = Connection.DbServerType,
            ConnectionString = Connection.ConnectionString,
            CommandTimeoutSeconds = Connection.CommandTimeoutSeconds,
            TransactionIsolationLevel = Connection.TransactionIsolationLevel
        };
        if (!await DbConnectionEditDialog.ShowModal(Draft, this))
        {
            return;
        }
        if (HasNameConflict(Draft.Name, Connection))
        {
            await MessageBox.Error($"Connection '{Draft.Name}' already exists.", this);
            return;
        }

        bool Renamed = !string.Equals(Connection.Name, Draft.Name, StringComparison.OrdinalIgnoreCase);
        ReleaseSchema(SchemaNode, Connection, Renamed);
        Connection.Name = Draft.Name;
        Connection.DbServerType = Draft.DbServerType;
        Connection.ConnectionString = Draft.ConnectionString;
        Connection.CommandTimeoutSeconds = Draft.CommandTimeoutSeconds;
        SchemaNode.Items.Clear();
        SchemaNode.Tag = Connection.Schema;
        SchemaNode.Header = CreateHeader(Connection.Name, "database.png");
        if (Options.PersistConnectionChanges)
        {
            Db.Connections.Save();
        }
        tv.SelectedItem = SchemaNode;
        SelectedNodeChanged();
    }
    /// <summary>
    /// Removes the selected connection and its own schema only after confirmation.
    /// </summary>
    async Task Delete()
    {
        if (!Options.AllowDeleteConnections)
        {
            return;
        }
        TreeViewItem SchemaNode = FindSchemaNode();
        if (SchemaNode == null)
        {
            return;
        }
        DbConnectionInfo Connection = FindDisplayedConnection((DbSchema)SchemaNode.Tag);
        if (Connection == null || !await MessageBox.YesNo($"Delete connection '{Connection.Name}'?", this))
        {
            return;
        }
        tv.SelectedItem = null;
        ReleaseSchema(SchemaNode, Connection, true);
        Connections.Remove(Connection);
        tv.Items.Remove(SchemaNode);
        if (Options.PersistConnectionChanges)
        {
            Db.Connections.Save();
        }
        SelectedNodeChanged();
    }
    async Task CreateDatabaseIfNeeded(DbConnectionInfo ConnectionInfo)
    {
        if (!Options.AllowCreateDatabases)
            return;
        SqlProvider Provider = ConnectionInfo.GetSqlProvider();
        if (!Provider.CanCreateDatabases || Provider.DatabaseExists(ConnectionInfo))
            return;
        bool Flag = await MessageBox.YesNo($"Create database for connection '{ConnectionInfo.Name}'?", this);
        if (Flag)
            Provider.CreateDatabase(ConnectionInfo);
    }
    /// <summary>
    /// Refreshes the selected branch without discarding the last successful load.
    /// </summary>
    async Task RefreshSchema()
    {
        TreeViewItem SchemaNode = FindSchemaNode();
        if (SchemaNode != null)
        {
            await ConnectSchema((DbSchema)SchemaNode.Tag, SchemaNode, Refresh: true);
        }
    }
    async Task ToggleConnect()
    {
        TreeViewItem SchemaNode = FindSchemaNode();
        if (SchemaNode == null)
            return;
        DbSchema Schema = SchemaNode.Tag as DbSchema;
        if (Schema.IsLoaded)
            DisconnectSchema(Schema, SchemaNode);
        else
            await ConnectSchema(Schema, SchemaNode);
        SelectedNodeChanged();
    }
    async Task ConnectSchema()
    {
        TreeViewItem SchemaNode = FindSchemaNode();
        if (SchemaNode == null)
            return;
        await ConnectSchema(SchemaNode.Tag as DbSchema, SchemaNode);
    }
    /// <summary>
    /// Rebuilds the tree only after metadata was read successfully.
    /// </summary>
    async Task ConnectSchema(DbSchema Schema, TreeViewItem SchemaNode, bool Refresh = false)
    {
        if (Schema == null || (Schema.IsLoaded && !Refresh))
        {
            return;
        }
        try
        {
            Log($"Loading schema: {Schema.Name}...");
            PleaseWaitDialog WaitDialog = Ui.PleaseWait($"Loading schema: {Schema.Name}...", this.GetOwnerWindow());
            try
            {
                await Task.Run(Refresh ? Schema.ReLoad : Schema.Load);
            }
            finally
            {
                WaitDialog.CloseDialog();
            }
            if (Refresh && FindSchemaNode() == SchemaNode)
            {
                tv.SelectedItem = SchemaNode;
            }
            UpdateSchemaNodeAfterLoad(SchemaNode, Schema);
            if (Refresh)
            {
                SelectedNodeChanged();
            }
            Log($"Schema {Schema.Name} loaded.");
        }
        catch (Exception ex)
        {
            Log(ex.Message);
            await MessageBox.Error(ex.Message, this);
        }
    }
    void DisconnectSchema(DbSchema Schema, TreeViewItem SchemaNode)
    {
        if (Schema == null || !Schema.IsLoaded)
            return;
        Schema.UnLoad();
        SchemaNode.Items.Clear();
        if (SchemaNode.Header is StackPanel Stack && Stack.Children.OfType<Image>().FirstOrDefault() is Image Image)
            AvaloniaAssets.SetImage(Image, "database.png");
        Log($"Connection {Schema.Name} unloaded.");
    }
    void Expand()
    {
        if (tv.SelectedItem is TreeViewItem Node)
            SetExpansionRecursive(Node, true);
    }
    void Collapse()
    {
        if (tv.SelectedItem is TreeViewItem Node)
            SetExpansionRecursive(Node, false);
    }
    void ExpandAllConnected()
    {
        SetAllConnectedExpansion(true);
    }
    void CollapseAllConnected()
    {
        SetAllConnectedExpansion(false);
    }
    void SetAllConnectedExpansion(bool IsExpanded)
    {
        foreach (object Item in tv.Items)
        {
            if (Item is TreeViewItem Node && Node.Tag is DbSchema Schema && Schema.IsLoaded)
                SetExpansionRecursive(Node, IsExpanded);
        }
    }
    void SetExpansionRecursive(TreeViewItem Node, bool IsExpanded)
    {
        Node.IsExpanded = IsExpanded;
        foreach (object Item in Node.Items)
            if (Item is TreeViewItem ChildNode)
                SetExpansionRecursive(ChildNode, IsExpanded);
    }
    void ShowCode(ShowCodeMode Mode)
    {
        TreeViewItem Node = tv.SelectedItem as TreeViewItem;
        if (Node == null || !(Node.Tag is DbMetaTable || Node.Tag is DbMetaView))
            return;
        string SqlText = string.Empty;
        if (Node.Tag is DbMetaTable Table)
        {
            if (Mode == ShowCodeMode.SourceCode)
                SqlText = Table.GetCreateTable();
            else if (Mode == ShowCodeMode.FieldList)
                SqlText = Table.GetFieldNameList();
            else if (Mode == ShowCodeMode.Select)
                SqlText = $"select * from {Table.Name}";
        }
        else if (Node.Tag is DbMetaView View)
        {
            if (Mode == ShowCodeMode.SourceCode)
                SqlText = View.SourceCode;
            else if (Mode == ShowCodeMode.FieldList)
                SqlText = View.GetFieldNameList();
            else if (Mode == ShowCodeMode.Select)
                SqlText = $"select * from {View.Name}";
        }
        if (!string.IsNullOrWhiteSpace(SqlText))
            SqlTextRequested?.Invoke(this, new DbConnectionExplorerSqlTextEventArgs(FindSchema()?.ConnectionInfo, SqlText));
    }

    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    public DbConnectionExplorerControl()
    {
        InitializeComponent();
        ApplyOptions();
    }

    // ● public
    /// <summary>
    /// Assigns the connections displayed by the explorer.
    /// </summary>
    /// <param name="Connections">The connection list.</param>
    /// <exception cref="ArgumentException">A name is blank, duplicated or registered to another connection.</exception>
    public void SetConnections(IEnumerable<DbConnectionInfo> Connections)
    {
        DisplayConnections(Connections as ObservableCollection<DbConnectionInfo>
            ?? new ObservableCollection<DbConnectionInfo>(Connections ?? []));
    }
    /// <summary>
    /// Reloads the tree from the assigned connection list.
    /// </summary>
    /// <exception cref="ArgumentException">A name is blank, duplicated or registered to another connection.</exception>
    public void Reload()
    {
        DisplayConnections(Connections);
    }

    // ● properties
    /// <summary>
    /// Gets the displayed connections.
    /// </summary>
    public ObservableCollection<DbConnectionInfo> Connections => fConnections;
    /// <summary>
    /// Gets or sets explorer options.
    /// </summary>
    public DbConnectionExplorerOptions Options
    {
        get => fOptions;
        set
        {
            fOptions = value ?? new DbConnectionExplorerOptions();
            ApplyOptions();
        }
    }
    /// <summary>
    /// Gets the selected connection.
    /// </summary>
    public DbConnectionInfo SelectedConnection { get; private set; }

    // ● events
    /// <summary>
    /// Occurs when the selected connection changes.
    /// </summary>
    public event EventHandler<DbConnectionExplorerEventArgs> ConnectionSelected;
    /// <summary>
    /// Occurs when the user requests opening an SQL editor.
    /// </summary>
    public event EventHandler<DbConnectionExplorerEventArgs> OpenSqlRequested;
    /// <summary>
    /// Occurs when SQL text is requested from a table or view node.
    /// </summary>
    public event EventHandler<DbConnectionExplorerSqlTextEventArgs> SqlTextRequested;
    /// <summary>
    /// Occurs when the control writes a log message.
    /// </summary>
    public event EventHandler<string> LogMessage;

    // ● private types
    /// <summary>
    /// The SQL text generation mode.
    /// </summary>
    enum ShowCodeMode
    {
        /// <summary>
        /// Show source code.
        /// </summary>
        SourceCode,
        /// <summary>
        /// Show a field list.
        /// </summary>
        FieldList,
        /// <summary>
        /// Show a SELECT statement.
        /// </summary>
        Select
    }
}
