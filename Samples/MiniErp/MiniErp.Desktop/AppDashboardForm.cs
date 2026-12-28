namespace MiniErp.Desktop;

/// <summary>
/// Displays the MiniErp dashboard in the desktop workspace.
/// </summary>
public sealed class AppDashboardForm : AppForm
{
    // ● private fields
    readonly TabControl tabDashboard = new();
    readonly Avalonia.Controls.Primitives.UniformGrid pnlMetrics = new() { Columns = 3, Margin = new Thickness(8) };
    Button btnRefresh;
    IReadOnlyList<DataTable> fTables = [];
    bool fClosed;

    // ● private
    /// <summary>
    /// Refreshes the dashboard from the shared data source.
    /// </summary>
    async Task Refresh()
    {
        if (fClosed || !btnRefresh.IsEnabled)
        {
            return;
        }

        btnRefresh.IsEnabled = false;
        try
        {
            var Load = (Func<Task<IReadOnlyList<DataTable>>>)Context.Tag;
            IReadOnlyList<DataTable> Tables = await Load();
            if (fClosed)
            {
                DisposeTables(Tables);
                return;
            }

            ShowDashboard(Tables);
        }
        catch (Exception Error)
        {
            if (!fClosed)
            {
                await MessageBox.Error(Error.Message, TopLevel.GetTopLevel(this) as Window);
            }
        }
        finally
        {
            if (!fClosed)
            {
                btnRefresh.IsEnabled = true;
            }
        }
    }
    /// <summary>
    /// Builds all cards and grids before replacing the current dashboard.
    /// </summary>
    void ShowDashboard(IReadOnlyList<DataTable> Tables)
    {
        ArgumentNullException.ThrowIfNull(Tables);
        List<Border> Metrics = [];
        List<TabItem> Tabs = [];
        try
        {
            DataTable tblMetrics = RequireTable(Tables, "Metrics", "Metric", "Amount", "Currency");
            if (tblMetrics.Rows.Count == 0 || tblMetrics.Rows.Cast<DataRow>().Any(Row => string.IsNullOrWhiteSpace(Row.Field<string>("Metric"))))
            {
                throw new InvalidOperationException("Missing dashboard metrics.");
            }

            foreach (var Metric in tblMetrics.Rows.Cast<DataRow>().GroupBy(Row => Row.Field<string>("Metric")))
            {
                StackPanel Values = new() { Spacing = 4 };
                Values.Children.Add(new TextBlock { Text = Metric.Key, FontWeight = Avalonia.Media.FontWeight.Bold });
                foreach (DataRow Row in Metric)
                {
                    Values.Children.Add(new TextBlock
                    {
                        Text = $"{Row.Field<decimal>("Amount"):N2} {Row.Field<string>("Currency")}".TrimEnd(),
                        FontSize = 20,
                    });
                }

                Metrics.Add(new Border
                {
                    Child = Values,
                    MinWidth = 160,
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 8, 8),
                    BorderThickness = new Thickness(1),
                    BorderBrush = Avalonia.Media.Brushes.Gray,
                });
            }

            AddTab(Tabs, Tables, "TopCustomers", "Top Customers", "PartnerCode", "PartnerName", "CurrencyCode", "DocumentCount", "TotalAmount");
            AddTab(Tabs, Tables, "TopSuppliers", "Top Suppliers", "PartnerCode", "PartnerName", "CurrencyCode", "DocumentCount", "TotalAmount");
            AddTab(Tabs, Tables, "StockSnapshot", "Stock Snapshot", "ProductCode", "ProductName", "WarehouseCode", "PrimaryQuantity", "TotalCostAmount");
            AddTab(Tabs, Tables, "InvoiceTotals", "Posted Invoice Totals by Currency", "DocumentType", "CurrencyCode", "DocumentCount", "TotalAmount");
            AddTab(Tabs, Tables, "StockValue", "Stock Value by Warehouse", "WarehouseCode", "WarehouseName", "StockValue");
            AddTab(Tabs, Tables, "FinanceBalances", "Finance Balances by Currency", "TradeTypeId", "CurrencyCode", "Balance");
        }
        catch
        {
            UnbindTabs(Tabs);
            DisposeTables(Tables);
            throw;
        }

        int SelectedIndex = tabDashboard.SelectedIndex;
        ClearTables();
        fTables = Tables;
        pnlMetrics.Children.AddRange(Metrics);
        foreach (TabItem Tab in Tabs)
        {
            tabDashboard.Items.Add(Tab);
        }
        tabDashboard.SelectedIndex = Math.Max(0, SelectedIndex);
    }
    /// <summary>
    /// Tracks the grid before binding so even a failed binding can be released.
    /// </summary>
    static void AddTab(List<TabItem> Tabs, IReadOnlyList<DataTable> Tables, string Name, string Title, params string[] Columns)
    {
        DataTable tbl = RequireTable(Tables, Name, Columns);
        GroupGrid Grid = new() { IsReadOnly = true, IsToolBarVisible = false, IsFilterPanelVisible = false };
        Tabs.Add(new TabItem { Header = Title, Content = Grid });
        GroupGridBinder.BindGrid(Grid, tbl.DefaultView, GoToFirst: true);
    }
    /// <summary>
    /// Requires a unique table with the expected columns even when it contains no rows.
    /// </summary>
    static DataTable RequireTable(IReadOnlyList<DataTable> Tables, string Name, params string[] Columns)
    {
        DataTable tbl = Tables.SingleOrDefault(Table => Table?.TableName == Name);
        if (tbl == null || Columns.Any(Column => !tbl.Columns.Contains(Column)))
        {
            throw new InvalidOperationException($"Missing or incomplete dashboard table: {Name}.");
        }
        return tbl;
    }
    /// <summary>
    /// Disconnects the grids from their data views.
    /// </summary>
    static void UnbindTabs(IEnumerable<TabItem> Tabs)
    {
        foreach (TabItem Tab in Tabs)
        {
            GroupGridBinder.UnBindGrid((GroupGrid)Tab.Content);
        }
    }
    /// <summary>
    /// Releases the tables supplied by a dashboard load.
    /// </summary>
    static void DisposeTables(IReadOnlyList<DataTable> Tables)
    {
        foreach (DataTable tbl in Tables)
        {
            tbl?.Dispose();
        }
    }
    /// <summary>
    /// Releases the grids and their data.
    /// </summary>
    void ClearTables()
    {
        UnbindTabs(tabDashboard.Items.Cast<TabItem>());
        tabDashboard.Items.Clear();
        pnlMetrics.Children.Clear();
        DisposeTables(fTables);
        fTables = [];
    }

    // ● protected
    /// <summary>
    /// Builds the dashboard tab.
    /// </summary>
    protected override void FormInitialize()
    {
        base.FormInitialize();
        StackPanel pnlToolBar = new() { MinHeight = 32 };
        pnlToolBar.Classes.Add("ToolBar");
        ToolBar ToolBar = new() { Panel = pnlToolBar };
        btnRefresh = ToolBar.AddButton("table_refresh.png", "Refresh", Refresh);
        btnRefresh.Name = "btnRefresh";
        ToolBar.AddSeparator();
        ToolBar.AddButton("door_out.png", "Close", CloseForm).Name = "btnClose";

        DockPanel Panel = new();
        Border ToolBarContainer = new() { Child = pnlToolBar };
        ToolBarContainer.Classes.Add("ToolbarContainer");
        DockPanel.SetDock(ToolBarContainer, Dock.Top);
        Panel.Children.Add(ToolBarContainer);
        DockPanel.SetDock(pnlMetrics, Dock.Top);
        Panel.Children.Add(pnlMetrics);
        Panel.Children.Add(tabDashboard);
        Content = Panel;
    }
    /// <summary>
    /// Loads the dashboard on first opening.
    /// </summary>
    protected override async Task Start()
    {
        await Refresh();
    }
    /// <summary>
    /// Releases the rendered tables.
    /// </summary>
    protected override void Closed()
    {
        fClosed = true;
        ClearTables();
        base.Closed();
    }
}
