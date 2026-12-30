using Avalonia.Controls;
using System;
using System.Threading.Tasks;
using Tripous.Avalon.Desktop;

namespace HelloTripous;

/// <summary>
/// Represents the main application window.
/// </summary>
public partial class MainWindow : Window
{
    // ● private fields
    private bool fIsWindowInitialized;
    private ToolBar fToolBar;

    // ● private
    /// <summary>
    /// Initializes the window after it is opened.
    /// </summary>
    private void WindowInitialize()
    {
        // ● Connect the Tripous log helper to this window text box.
        LogBox.Initialize(edtLog);
        // ● Create toolbar buttons by using the Tripous.Avalon.Desktop toolbar helper.
        InitializeMenu();
        CreateToolBar();
        // ● Initialize the visible status line.
        UpdateStatusBar("Ready");
    }
    /// <summary>
    /// Connects the menu items to the same actions as the toolbar buttons.
    /// </summary>
    private void InitializeMenu()
    {
        mnuSayHello.Click += async (_, _) => await SayHello();
        mnuOpenDialog.Click += async (_, _) => await OpenAboutDialog();
        mnuClearLog.Click += (_, _) => ClearLog();
        mnuAbout.Click += async (_, _) => await OpenAboutDialog();
        mnuExit.Click += (_, _) => Exit();
    }
    /// <summary>
    /// Creates the toolbar buttons.
    /// </summary>
    private void CreateToolBar()
    {
        fToolBar = new();
        fToolBar.Panel = pnlToolBar;
        InitializeThemeSelector();
        fToolBar.AddButton("information.png", "Say Hello", SayHello);
        fToolBar.AddButton("application_go.png", "Open Dialog", OpenAboutDialog);
        fToolBar.AddButton("draw_eraser.png", "Clear Log", ClearLog);
        fToolBar.AddSeparator();
        fToolBar.AddButton("emotion_question.png", "About", OpenAboutDialog);
        fToolBar.AddButton("door_out.png", "Exit", Exit);
    }
    /// <summary>
    /// Restores the local JSON theme preference and saves later selections.
    /// </summary>
    private void InitializeThemeSelector()
    {
        AppSettings Settings = new();
        try
        {
            Settings.Load();
        }
        catch (Exception Error) when (Error is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Log($"Could not load AppSettings.json. {Error.Message}");
        }

        Ui.SupportedThemes = Ui.StandardThemes;
        cboTheme.ItemsSource = Ui.SupportedThemes;
        string Theme = Array.Find(Ui.SupportedThemes, Item => string.Equals(Item, Settings.Theme, StringComparison.OrdinalIgnoreCase))
            ?? Ui.SDarkTheme;
        cboTheme.SelectedItem = Theme;
        Ui.ApplyTheme(Theme);

        cboTheme.SelectionChanged += (_, _) =>
        {
            if (cboTheme.SelectedItem is not string SelectedTheme)
                return;

            Ui.ApplyTheme(SelectedTheme);
            Settings.Theme = SelectedTheme;
            Settings.Save();
        };
    }
    /// <summary>
    /// Updates the status bar.
    /// </summary>
    /// <param name="Message">The status message.</param>
    private void UpdateStatusBar(string Message)
    {
        lblStatus.Text = Message;
        lblDetails.Text = $"Hello Tripous v{Tripous.Sys.GetAssemblyReleaseVersion(typeof(MainWindow).Assembly)}";
    }
    /// <summary>
    /// Shows a hello message.
    /// </summary>
    private async Task SayHello()
    {
        // ● Write to the Tripous log box first so the user sees immediate feedback.
        Log("Hello from Tripous.Avalon.Desktop.");
        // ● Show a Tripous.Avalon.Desktop modal message box owned by this window.
        await MessageBox.Info("Hello from Tripous.Avalon.Desktop.", this);
        UpdateStatusBar("Hello command executed.");
    }
    /// <summary>
    /// Opens the About dialog.
    /// </summary>
    private async Task OpenAboutDialog()
    {
        // ● Use the Tripous.Avalon.Desktop dialog infrastructure.
        await DialogWindow.ShowModal<AboutDialog>(this);
        Log("The About dialog was closed.");
        UpdateStatusBar("About dialog closed.");
    }
    /// <summary>
    /// Clears the log.
    /// </summary>
    private void ClearLog()
    {
        // ● Clear the Tripous log box.
        LogBox.Clear();
        UpdateStatusBar("Log cleared.");
    }
    /// <summary>
    /// Closes the application.
    /// </summary>
    private void Exit()
    {
        // ● Close the main window and let the desktop lifetime end.
        Close();
    }
    /// <summary>
    /// Adds a line to the log box.
    /// </summary>
    /// <param name="Text">The log text.</param>
    private void Log(string Text)
    {
        if (string.IsNullOrWhiteSpace(Text))
            return;

        LogBox.AppendLine(Text);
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

    // ● constructor
    /// <summary>
    /// Initializes a new instance of the <see cref="MainWindow"/> class.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }
}
