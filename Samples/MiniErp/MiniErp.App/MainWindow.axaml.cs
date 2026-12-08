namespace MiniErp.App;

/// <summary>
/// Represents the main application window.
/// </summary>
public partial class MainWindow : Window
{
    // ● private fields
    private bool fIsWindowInitialized;
    private GridLength fSidebarWidth;
    private GridLength fLogHeight;
    private ToolBar fToolBar;
    Action fInitializeUi;

    // ● public
    /// <summary>
    /// Opens the current application's folder in the system file manager.
    /// </summary>
    public void ShowAppFolder()
    {
        string Folder = SysConfig.AppFolderPath;
        Directory.CreateDirectory(Folder);
        using (Process FileManager = Process.Start(new ProcessStartInfo(Folder) { UseShellExecute = true }))
        {
        }
    }
    /// <summary>
    /// Configures the toolbar and the host's UI initialization.
    /// </summary>
    public void ConfigureUi(IEnumerable<CommandDef> Commands, Func<string, bool> CanExecute,
        Func<string, Task> Execute, Action<ComboBox> InitializeTheme,
        Action<AppFormPagerHandler, AppFormPagerHandler> InitializeNavigation)
    {
        fInitializeUi = () =>
        {
            fToolBar = new ToolBar { Panel = pnlToolBar };
            fToolBar.AddRange(Commands, CanExecute, Execute);
            InitializeTheme(cboTheme);
            AppFormPagerHandler ContentPager = new(pagerContent)
            {
                CanUserReorderTabs = true,
                IsTabHeaderContextMenuVisible = true,
            };
            InitializeNavigation(new AppFormPagerHandler(pagerSideBar), ContentPager);
            lblStatus.Text = "Ready";
        };
    }
    /// <summary>
    /// Updates the toolbar to reflect the effective theme.
    /// </summary>
    public void SetThemeSelection(string Theme)
    {
        cboTheme.SelectedItem = Theme;
        Ui.ApplyTheme(Theme);
    }
    /// <summary>
    /// Displays the signed-in session details supplied by the host.
    /// </summary>
    public void UpdateSessionStatus(string Version, string Connection, string UserName, string Role, string Language)
    {
        lblApplication.Text = $"Mini ERP v{Version}";
        lblConnection.Text = Connection;
        lblUser.Text = $"User: {UserName}";
        lblUserRole.Text = string.IsNullOrWhiteSpace(Role) ? string.Empty : $"User Role: {Role}";
        lblLanguage.Text = $"Language: {Language}";
    }

    // ● protected
    /// <summary>
    /// Handles the window opened event.
    /// </summary>
    /// <param name="e">The event arguments.</param>
    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);

        if (fIsWindowInitialized)
            return;

        LogBox.Initialize(edtLog);
        Ui.Post(() => fInitializeUi?.Invoke());
        fIsWindowInitialized = true;
        LogBox.AppendLine("Application Started.");
    }

    // ● constructor
    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    // ● public
    /// <summary>
    /// Toggles the log area.
    /// </summary>
    public void ToggleLog()
    {
        bool Show = !edtLog.IsVisible;
        if (!Show)
        {
            fLogHeight = pnlRight.RowDefinitions[2].Height;
        }
        pnlRight.RowDefinitions[1].Height = new GridLength(Show ? 4 : 0);
        pnlRight.RowDefinitions[2].Height = Show ? fLogHeight : new GridLength(0);
        edtLog.IsVisible = Show;
        Splitter2.IsVisible = Show;
    }
    /// <summary>
    /// Toggles the left sidebar while preserving its width.
    /// </summary>
    public void ToggleLeftSidebar()
    {
        bool Show = !pagerSideBar.IsVisible;
        if (!Show)
            fSidebarWidth = pnlBody.ColumnDefinitions[0].Width;
        pnlBody.ColumnDefinitions[0].Width = Show ? fSidebarWidth : new GridLength(0);
        pnlBody.ColumnDefinitions[1].Width = new GridLength(Show ? 4 : 0);
        pagerSideBar.IsVisible = Show;
        Splitter.IsVisible = Show;
    }
}
