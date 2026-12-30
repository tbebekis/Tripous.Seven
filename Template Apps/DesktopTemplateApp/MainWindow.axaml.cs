namespace DesktopTemplateApp;

/// <summary>
/// Hosts the toolbar, sidebar, tabbed content, status, and application log.
/// </summary>
public partial class MainWindow : Window
{
    // ● private fields
    GridLength fSidebarWidth;
    GridLength fLogHeight;

    // ● constructor
    /// <summary>
    /// Creates the shell and connects its controls to the application host.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        LogBox.Initialize(edtLog);

        Opened += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            AppFormPagerHandler SideBarHandler = new(pagerSideBar);
            AppFormPagerHandler ContentHandler = new(pagerContent);
            ToolBar Bar = new() { Panel = pnlToolBar };
            ToolBar Themes = new() { Panel = pnlThemes };
            AppHost.InitializeUi(this, SideBarHandler, ContentHandler, Bar, Themes);
        }, DispatcherPriority.Background);
    }

    // ● internal
    /// <summary>
    /// Shows or hides the sidebar and preserves its splitter width.
    /// </summary>
    internal void ToggleSidebar()
    {
        bool Show = !pagerSideBar.IsVisible;
        if (!Show)
            fSidebarWidth = gridBody.ColumnDefinitions[0].Width;
        gridBody.ColumnDefinitions[0].Width = Show ? fSidebarWidth : new GridLength(0);
        gridBody.ColumnDefinitions[1].Width = new GridLength(Show ? 4 : 0);
        pagerSideBar.IsVisible = Show;
        splitSidebar.IsVisible = Show;
    }
    /// <summary>
    /// Shows or hides the log and preserves its splitter height.
    /// </summary>
    internal void ToggleLog()
    {
        bool Show = !edtLog.IsVisible;
        if (!Show)
            fLogHeight = gridContent.RowDefinitions[2].Height;
        gridContent.RowDefinitions[2].Height = Show ? fLogHeight : new GridLength(0);
        gridContent.RowDefinitions[1].Height = new GridLength(Show ? 4 : 0);
        edtLog.IsVisible = Show;
        splitLog.IsVisible = Show;
    }
    /// <summary>
    /// Displays the configured connection and active user session in the status bar.
    /// </summary>
    internal void UpdateStatus(AppUser User)
    {
        string Version = Tripous.Sys.GetAssemblyReleaseVersion(typeof(MainWindow).Assembly);
        lblApplication.Text = $"Desktop Template App v{Version}";
        lblUser.Text = $"User: {User.UserName}";
        lblUserRole.Text = $"User Role: {User.UserLevel}";
        lblLanguage.Text = $"Language: {User.CultureCode}";

        DbConnectionInfo Connection = Db.Connections.Find(DbConfig.DefaultConnectionName);
        lblStatus.Text = Connection == null
            ? "No database connection configured"
            : $"{Connection.Name} · {Connection.DbServerType}";
    }
}
