namespace DesktopTemplateApp;

static public partial class AppHost
{
    // ● static public
    /// <summary>
    /// Connects the window controls to the commands registered during startup.
    /// </summary>
    static public void InitializeUi(MainWindow Shell, AppFormPagerHandler SideBarHandler, AppFormPagerHandler ContentHandler,
        ToolBar LeftToolBar, ToolBar RightToolBar)
    {
        // left sidebar
        fContentHandler = ContentHandler;
        IEnumerable<CommandDef> SidebarGroups = fSidebarGroups.Where(Group => Group.Children.Count > 0);
        FormContext SidebarContext = CommandTreeViewForm.CreateFormContext(SidebarGroups, CanExecute, ExecuteAsync);
        SideBarHandler.ShowAppForm(SidebarContext);

        // left toolbar
        AppUser CurrentUser = fUserContext.CurrentUser;
        IEnumerable<CommandDef> ToolbarCommands = fToolbarCommands.Where(Definition => fCommands.CanAccess(Definition.Name, CurrentUser));
        LeftToolBar.AddRange(ToolbarCommands, CanExecute, ExecuteAsync);

        // right toolbar
        Ui.SupportedThemes = [Ui.SDefaultTheme, Ui.SLightTheme, Ui.SDarkTheme];
        cboTheme = RightToolBar.AddComboBox(Ui.SupportedThemes, ItemIndex: Array.IndexOf(Ui.SupportedThemes, Ui.SDarkTheme), Width: 110);
        ToolTip.SetTip(cboTheme, fCommands.Get("Shell.Themes").Definition.Title);
        cboTheme.SelectionChanged += async (_, _) =>
        {
            if (CanExecute("Shell.Themes"))
                await ExecuteAsync("Shell.Themes");
        };

        Shell.UpdateStatus(fUserContext.CurrentUser);
        Sys.UiLog("Desktop is ready.");
    }
}
