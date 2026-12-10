namespace RegBuilder.Sample;

/// <summary>
/// Hosts the application commands, tabbed forms, session status and log.
/// </summary>
public partial class MainWindow : Window
{
    // ● private fields
    GridLength fSidebarWidth;
    GridLength fLogHeight;

    // ● overridables
    /// <summary>
    /// Initializes the shared log once the window opens.
    /// </summary>
    protected override void OnOpened(EventArgs Event)
    {
        base.OnOpened(Event);
        LogBox.Initialize(edtLog);
        LogBox.AppendLine("Application started. The system and reservation schemas are ready.");
    }

    // ● constructor
    /// <summary>
    /// Creates the shell and initializes the shared pager handlers.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        fSidebarWidth = pnlBody.ColumnDefinitions[0].Width;
        fLogHeight = pnlRight.RowDefinitions[2].Height;
        ContentHandler = new AppFormPagerHandler(pagerContent);
        SidebarHandler = new AppFormPagerHandler(pagerSideBar);
    }

    // ● public
    /// <summary>
    /// Fills the toolbar and sidebar and displays information about the signed-in session.
    /// </summary>
    internal void ConfigureSession(UserContext Context, IEnumerable<CommandDef> ToolbarCommands,
        IEnumerable<CommandDef> SidebarCommands, Func<string, bool> CanExecute, Func<string, Task> Execute)
    {
        ToolBar Toolbar = new() { Panel = pnlToolBar };
        Toolbar.AddRange(ToolbarCommands, CanExecute, Execute);
        SidebarHandler.ShowAppForm(CommandTreeViewForm.CreateFormContext(SidebarCommands, CanExecute, Execute));
        Ui.InitializeConfiguredThemeSelector(cboTheme, Context);

        AppUser User = Context.CurrentUser;
        lblApplication.Text = $"Resource Reservations v{Sys.GetAssemblyReleaseVersion(typeof(MainWindow).Assembly)}";
        lblConnection.Text = $"{Tripous.Data.DbConfig.DefaultConnectionName} · SQLite";
        lblUser.Text = $"User: {User.UserName}";
        lblUserRole.Text = $"Role: {User.UserLevel}";
        lblLanguage.Text = $"Language: {System.Globalization.CultureInfo.CurrentUICulture.Name}";
    }
    /// <summary>
    /// Updates the theme selector after a change from the settings dialog.
    /// </summary>
    internal void SetThemeSelection(string Theme)
    {
        cboTheme.SelectedItem = Theme;
    }
    /// <summary>
    /// Opens the application folder in the system file manager.
    /// </summary>
    internal async Task ShowAppFolder()
    {
        if (!await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(SysConfig.AppFolderPath)))
        {
            LogBox.AppendLine($"Could not open application folder: {SysConfig.AppFolderPath}");
        }
    }
    /// <summary>
    /// Toggles the sidebar and restores its previous width.
    /// </summary>
    internal void ToggleSidebar()
    {
        bool Show = !pagerSideBar.IsVisible;
        if (!Show)
        {
            fSidebarWidth = pnlBody.ColumnDefinitions[0].Width;
        }

        pnlBody.ColumnDefinitions[0].Width = Show ? fSidebarWidth : new GridLength(0);
        pnlBody.ColumnDefinitions[1].Width = new GridLength(Show ? 4 : 0);
        Splitter.IsVisible = Show;
        pagerSideBar.IsVisible = Show;
    }
    /// <summary>
    /// Toggles the log and restores its previous height.
    /// </summary>
    internal void ToggleLog()
    {
        bool Show = !edtLog.IsVisible;
        if (!Show)
        {
            fLogHeight = pnlRight.RowDefinitions[2].Height;
        }

        pnlRight.RowDefinitions[2].Height = Show ? fLogHeight : new GridLength(0);
        pnlRight.RowDefinitions[1].Height = new GridLength(Show ? 4 : 0);
        Splitter2.IsVisible = Show;
        edtLog.IsVisible = Show;
    }

    // ● properties
    /// <summary>
    /// Gets the pager for application data forms.
    /// </summary>
    internal AppFormPagerHandler ContentHandler { get; }
    /// <summary>
    /// Gets the pager for the sidebar command tree.
    /// </summary>
    AppFormPagerHandler SidebarHandler { get; }
}
