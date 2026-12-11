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
        btnRefresh.IsEnabled = false;
        try
        {
            var Load = (Func<Task<IReadOnlyList<DataTable>>>)Context.Tag;
            IReadOnlyList<DataTable> Tables = await Load();
            if (fClosed)
            {
                foreach (DataTable tbl in Tables)
                {
                    tbl.Dispose();
                }

                return;
            }

            int SelectedIndex = tabDashboard.SelectedIndex;
            ClearTables();
            fTables = Tables;

            DataTable tblMetrics = Tables.Single(Table => Table.TableName == "Metrics");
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

                pnlMetrics.Children.Add(new Border
                {
                    Child = Values,
                    MinWidth = 160,
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 8, 8),
                    BorderThickness = new Thickness(1),
                    BorderBrush = Avalonia.Media.Brushes.Gray,
                });
            }

            AddTab("TopCustomers", "Top Customers");
            AddTab("TopSuppliers", "Top Suppliers");
            AddTab("StockSnapshot", "Stock Snapshot");
            AddTab("InvoiceTotals", "Posted Invoice Totals by Currency");
            AddTab("StockValue", "Stock Value by Warehouse");
            AddTab("FinanceBalances", "Finance Balances by Currency");
            tabDashboard.SelectedIndex = Math.Max(0, SelectedIndex);

            void AddTab(string Name, string Title)
            {
                DataTable tbl = Tables.Single(Table => Table.TableName == Name);
                GroupGrid Grid = new() { IsReadOnly = true, IsToolBarVisible = false, IsFilterPanelVisible = false };
                GroupGridBinder.BindGrid(Grid, tbl.DefaultView, GoToFirst: true);
                tabDashboard.Items.Add(new TabItem { Header = Title, Content = Grid });
            }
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
            btnRefresh.IsEnabled = true;
        }
    }
    /// <summary>
    /// Releases the grids and their data.
    /// </summary>
    void ClearTables()
    {
        foreach (TabItem Tab in tabDashboard.Items)
        {
            GroupGridBinder.UnBindGrid((GroupGrid)Tab.Content);
        }

        tabDashboard.Items.Clear();
        pnlMetrics.Children.Clear();
        foreach (DataTable tbl in fTables)
        {
            tbl.Dispose();
        }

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
