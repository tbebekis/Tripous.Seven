namespace MiniCrm.App;

/// <summary>
/// Represents the main application window.
/// </summary>
public partial class MainWindow : Window
{
    // ● private fields
    private bool fIsWindowInitialized;
    private GridLength fSidebarWidth;
    private ToolBar fToolBar;
    private AppFormPagerHandler fSideBarHandler;
    private AppFormPagerHandler fContentHandler;

    // ● private
    /// <summary>
    /// Initializes the window after it is opened.
    /// </summary>
    private void WindowInitialize()
    {
        LogBox.Initialize(edtLog);
        fSideBarHandler = new AppFormPagerHandler(pagerSideBar);
        fContentHandler = new AppFormPagerHandler(pagerContent);

        Ui.Post(() =>
        {
            CreateToolBar();
            AppHost.InitializeUi(fSideBarHandler, fContentHandler);
            UpdateStatusBar("Ready");
        });
    }
    /// <summary>
    /// Creates the toolbar from registered commands.
    /// </summary>
    private void CreateToolBar()
    {
        fToolBar = new();
        fToolBar.Panel = pnlToolBar;
        fToolBar.AddRange(AppHost.ToolBarCommands, AppHost.CanExecute, AppHost.ExecuteAsync);
        AppHost.InitializeThemeSelector(cboTheme);
    }
    /// <summary>
    /// Updates the status bar.
    /// </summary>
    /// <param name="Message">The status message.</param>
    private void UpdateStatusBar(string Message)
    {
        lblStatus.Text = Message;
    }
    /// <summary>
    /// Displays the application version, database connection and signed-in user.
    /// </summary>
    internal void UpdateSessionStatus(AppUser User)
    {
        string Version = typeof(MainWindow).Assembly.GetName().Version.ToString(2);
        lblApplication.Text = $"Mini CRM v{Version}";
        DbConnectionInfo Connection = Db.GetDefaultConnectionInfo();
        lblConnection.Text = $"{Connection.Name} · {Connection.DbServerType}";
        lblUser.Text = $"User: {User.UserName}";
        lblUserRole.Text = $"User Role: {User.UserLevel}";
        lblLanguage.Text = $"Language: {User.CultureCode}";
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

        WindowInitialize();
        fIsWindowInitialized = true;
        LogBox.AppendLine("Application Started.");
    }
    /// <summary>
    /// Handles the window closed event.
    /// </summary>
    /// <param name="e">The event arguments.</param>
    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        Dispatcher.UIThread.Post(() => AppHost.StartupMainWindow.Close(), DispatcherPriority.Background);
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
        if (edtLog.IsVisible)
        {
            edtLog.IsVisible = false;
            Splitter2.IsVisible = false;
        }
        else
        {
            Splitter2.IsVisible = true;
            edtLog.IsVisible = true;
        }
    }
    /// <summary>
    /// Toggles the left sidebar while preserving its width.
    /// </summary>
    internal void ToggleLeftSidebar()
    {
        bool Show = !pagerSideBar.IsVisible;
        if (!Show)
            fSidebarWidth = pnlBody.ColumnDefinitions[0].Width;
        pnlBody.ColumnDefinitions[0].Width = Show ? fSidebarWidth : new GridLength(0);
        pnlBody.ColumnDefinitions[1].Width = new GridLength(Show ? 4 : 0);
        pagerSideBar.IsVisible = Show;
        Splitter.IsVisible = Show;
    }
    /// <summary>
    /// Toggles SQL statement logging.
    /// </summary>
    public void ToggleLogSqlStatements()
    {
        bool Flag = !Db.Settings.LogSqlStatements;
        string Text = Flag ? "ON" : "OFF";
        string Message = $"SQL Statements Logging is now: {Text}.";
        LogBox.AppendLine(Message);
        Db.Settings.LogSqlStatements = Flag;
    }
}
