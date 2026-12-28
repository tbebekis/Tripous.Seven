namespace MiniErp.Desktop;

/// <summary>
/// Presents any MiniErp select view in a read-only workspace tab.
/// </summary>
public sealed class SelectViewForm : AppForm
{
    // ● private fields
    readonly GroupGrid gridResults = new() { IsReadOnly = true, IsToolBarVisible = false, IsFilterPanelVisible = false, IsSettingsMenuItemsVisible = false };
    SqlFilterPanelHandler fFilterPanel;
    Button btnRefresh;
    Button btnClearFilters;
    DataTable tblResults;
    bool fClosed;

    // ● private
    /// <summary>
    /// Refreshes the grid using the registered SQL filters.
    /// </summary>
    async Task Refresh()
    {
        if (fClosed || !btnRefresh.IsEnabled)
        {
            return;
        }

        SetRefreshEnabled(false);
        try
        {
            JsonSelectFilters Values = new();
            foreach (SqlFilterDef Filter in fFilterPanel.CollectValues())
            {
                Values.Add(new JsonSelectFilter
                {
                    Name = Filter.Name,
                    BoolOp = Filter.BoolOp.ToString(),
                    ConditionOp = Filter.ConditionOp.ToString(),
                    Value = Filter.Value,
                    Value2 = Filter.Value2,
                });
            }

            var (_, Load) = ((SelectViewDef, Func<JsonSelectFilters, Task<DataTable>>))Context.Tag;
            DataTable tblNew = await Load(Values);
            if (fClosed)
            {
                tblNew.Dispose();
                return;
            }

            GroupGridBinder.UnBindGrid(gridResults);
            tblResults?.Dispose();
            tblResults = tblNew;
            GroupGridBinder.BindGrid(gridResults, tblResults.DefaultView, GoToFirst: true);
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
                SetRefreshEnabled(true);
            }
        }
    }
    /// <summary>
    /// Keeps the two commands that reload the view available together.
    /// </summary>
    void SetRefreshEnabled(bool Enabled)
    {
        btnRefresh.IsEnabled = Enabled;
        if (btnClearFilters != null)
        {
            btnClearFilters.IsEnabled = Enabled;
        }
    }

    // ● protected
    /// <summary>
    /// Builds the filter editors and the results grid.
    /// </summary>
    protected override void FormInitialize()
    {
        base.FormInitialize();
        var (Definition, _) = ((SelectViewDef, Func<JsonSelectFilters, Task<DataTable>>))Context.Tag;
        StackPanel pnlToolBar = new() { MinHeight = 32 };
        pnlToolBar.Classes.Add("ToolBar");
        ToolBar ToolBar = new() { Panel = pnlToolBar };
        btnRefresh = ToolBar.AddButton("table_refresh.png", "Refresh", Refresh);
        btnRefresh.Name = "btnRefresh";

        StackPanel Filters = new() { Margin = new Thickness(8) };
        fFilterPanel = new SqlFilterPanelHandler(Filters);
        DockPanel Panel = new();
        Border ToolBarContainer = new() { Child = pnlToolBar };
        ToolBarContainer.Classes.Add("ToolbarContainer");
        DockPanel.SetDock(ToolBarContainer, Dock.Top);
        Panel.Children.Add(ToolBarContainer);
        Control Results = gridResults;
        if (Definition.Select.UseFilters && Definition.Select.FilterDefs.Count > 0)
        {
            fFilterPanel.CreateFilterControls(Definition.Select.FilterDefs);
            DockPanel Sidebar = new();
            TextBlock Title = new() { Text = "Filters", Margin = new Thickness(8, 4) };
            DockPanel.SetDock(Title, Dock.Top);
            Sidebar.Children.Add(Title);
            Sidebar.Children.Add(new ScrollViewer { Content = Filters });
            Grid Layout = new() { ColumnDefinitions = new ColumnDefinitions("310, Auto, *") };
            ColumnDefinition FilterColumn = Layout.ColumnDefinitions[0];
            FilterColumn.MinWidth = 240;
            FilterColumn.MaxWidth = 640;
            Layout.ColumnDefinitions[2].MinWidth = 180;
            GridSplitter Splitter = new() { Width = 4, ResizeDirection = GridResizeDirection.Columns };
            Grid.SetColumn(Splitter, 1);
            Grid.SetColumn(gridResults, 2);
            Layout.Children.Add(Sidebar);
            Layout.Children.Add(Splitter);
            Layout.Children.Add(gridResults);
            Results = Layout;

            GridLength FilterWidth = FilterColumn.Width;
            ToolBar.AddButton("find.png", "Toggle Filters", () =>
            {
                if (Sidebar.IsVisible)
                {
                    FilterWidth = FilterColumn.Width;
                    FilterColumn.MinWidth = 0;
                    FilterColumn.Width = new GridLength(0);
                }
                else
                {
                    FilterColumn.Width = FilterWidth;
                    FilterColumn.MinWidth = 240;
                }

                Sidebar.IsVisible = !Sidebar.IsVisible;
                Splitter.IsVisible = Sidebar.IsVisible;
            }).Name = "btnToggleFilters";
            btnClearFilters = ToolBar.AddButton("textfield_clear.png", "Clear Filters", async () =>
            {
                if (fClosed || !btnRefresh.IsEnabled)
                {
                    return;
                }
                fFilterPanel.Clear();
                await Refresh();
            });
            btnClearFilters.Name = "btnClearFilters";
        }

        ToolBar.AddSeparator();
        ToolBar.AddButton("door_out.png", "Close", CloseForm).Name = "btnClose";
        Panel.Children.Add(Results);
        Content = Panel;
    }
    /// <summary>
    /// Loads the initial result.
    /// </summary>
    protected override async Task Start()
    {
        await Refresh();
    }
    /// <summary>
    /// Releases the current result table.
    /// </summary>
    protected override void Closed()
    {
        fClosed = true;
        GroupGridBinder.UnBindGrid(gridResults);
        tblResults?.Dispose();
        tblResults = null;
        base.Closed();
    }
}
