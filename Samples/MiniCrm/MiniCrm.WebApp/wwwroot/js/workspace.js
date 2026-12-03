"use strict";

/** Initializes navigation and the form tabs for the signed-in workspace. */
async function InitializeWorkspace() {
    const Workspace = document.getElementById("Workspace");
    const Status = InitializeWorkspaceStatusBar();
    const Sidebar = document.getElementById("CommandsSidebar");
    const edtLog = document.getElementById("WorkspaceLog");
    const LogoutForm = document.getElementById("LogoutForm");
    const Token = LogoutForm.querySelector("input[name=__RequestVerificationToken]").value;
    const ToolBar = new tp.ToolBar({ ElementOrSelector: "#ApplicationToolBar" });
    ToolBar.NoText = true;
    const IsAdministrator = Workspace.dataset.canShowDataFactBox === "true";
    const IconsUrl = Workspace.dataset.iconsUrl;
    let LogSql = Workspace.dataset.logSql === "true";
    let btnLogSql;
    const btnApplicationSettings = AddToolBarCommand(ToolBar, IconsUrl, "ApplicationSettings", "Application Settings", "setting_tools.png");
    const btnToggleLog = AddToolBarCommand(ToolBar, IconsUrl, "ToggleLog", "Log", "file_extension_log.png");
    const btnClearLog = AddToolBarCommand(ToolBar, IconsUrl, "ClearLog", "Clear Log", "draw_eraser.png");
    const btnToggleCommands = AddToolBarCommand(ToolBar, IconsUrl, "ToggleCommands", "Commands", "layout_sidebar.png");
    if (IsAdministrator) {
        btnLogSql = AddToolBarCommand(ToolBar, IconsUrl, "LogSql", "Log SQL", "file_extension_log.png");
        btnLogSql.setAttribute("aria-pressed", String(LogSql));
        btnLogSql.addEventListener("click", async function () {
            const Button = tp.GetComponent(btnLogSql);
            Button.Enabled = false;
            try {
                const Packet = await tp.AjaxRequest.Execute("App.ToggleLogSql");
                LogSql = Packet.Enabled;
                btnLogSql.setAttribute("aria-pressed", String(LogSql));
                tp.LogBox.AppendLine("SQL Statements Logging is now: " + (LogSql ? "ON" : "OFF"));
            } catch (Error) {
                Status.Message = "Could not change SQL logging.";
                console.error(Error);
            } finally {
                Button.Enabled = true;
            }
        });
    }
    const btnLogout = AddToolBarCommand(ToolBar, IconsUrl, "Logout", "Logout", "door_out.png");
    btnToggleCommands.setAttribute("aria-controls", Sidebar.id);
    btnToggleCommands.setAttribute("aria-expanded", String(!Sidebar.hidden));
    btnToggleLog.setAttribute("aria-controls", edtLog.id);
    btnToggleLog.setAttribute("aria-expanded", String(!edtLog.hidden));
    btnLogout.addEventListener("click", function () {
        LogoutForm.requestSubmit();
    });

    tp.Urls.AjaxExecute = Workspace.dataset.operationsUrl;
    tp.AjaxOnRequestHeadersDefaultHandler = function (Args) {
        Args.XHR.setRequestHeader("RequestVerificationToken", Token);
        if (LogSql) {
            Args.XHR.setRequestHeader("X-MiniCrm-Log-Sql", "1");
            Args.XHR.addEventListener("load", () => AppendWorkspaceSql(Args.XHR));
        }
    };

    InitializeThemeSelector(ToolBar, Status);
    InitializeApplicationSettings(btnApplicationSettings, Status);

    const CommandsSplitter = new tp.Splitter({ ElementOrSelector: "#CommandsSplitter" });
    const LogSplitter = new tp.Splitter({ ElementOrSelector: "#LogSplitter" });
    LogSplitter.IsHorizontal = true;

    btnToggleCommands.addEventListener("click", function () {
        Sidebar.hidden = !Sidebar.hidden;
        CommandsSplitter.Handle.hidden = Sidebar.hidden;
        btnToggleCommands.setAttribute("aria-expanded", String(!Sidebar.hidden));
    });

    tp.LogBox.Initialize(edtLog, { MaxLines: 1000 });
    tp.LogBox.AppendLine("Application started.");
    btnToggleLog.addEventListener("click", function () {
        edtLog.hidden = !edtLog.hidden;
        LogSplitter.Handle.hidden = edtLog.hidden;
        btnToggleLog.setAttribute("aria-expanded", String(!edtLog.hidden));
    });
    btnClearLog.addEventListener("click", function () {
        tp.LogBox.Clear();
    });

    const Tabs = new tp.TabControl({
        ElementOrSelector: "#WorkspaceTabs",
        CanClosePages: true,
        CanReorderPages: true,
    });
    tp.ReferenceContextMenu.ShowDataFormModalAsync = ShowWorkspaceReferenceForm;
    const PageHandler = new tp.WebFormPageHandler({
        TabControl: Tabs,
        GetWebFormFunc: function (Name) {
            return tp.AjaxRequest.Execute("App.GetWebForm", { WebFormName: Name });
        },
    });
    Tabs.On("PageCloseRequested", function (Args) {
        Args.Handled = true;
        PageHandler.ClosePage(Args.Page);
    });

    try {
        const Packet = await tp.AjaxRequest.Execute("App.GetWebForms");
        const Commands = [];
        Commands.push(
            { Group: "General", Title: "Application Settings", Icon: "setting_tools.png", Execute: () => btnApplicationSettings.click() },
            { Group: "General", Title: "Change Password", Icon: "change_password.png", Execute: () => ShowChangePassword(Status) },
            { Group: "General", Title: "Logout", Icon: "door_out.png", Execute: () => LogoutForm.requestSubmit() },
        );
        if (IsAdministrator) {
            Commands.push(
                { Group: "System", Title: "String Resources", Icon: "language.png", Execute: () => ShowStringResources(Tabs, PageHandler, Status) },
                { Group: "Setup", Title: "Connection Info", Icon: "database_edit.png", Execute: ShowConnectionInfo },
            );
        }
        Commands.push(...Packet.WebForms.map(Form => ({
            Name: Form.Name,
            Group: Form.Group || "General",
            Title: Form.Title,
            Icon: "book_open.png",
            Execute: () => PageHandler.OpenAsync(Form.Name),
        })));
        const GroupOrder = ["General", "System", "Setup", "CRM"];
        Commands.sort((Left, Right) => GroupOrder.indexOf(Left.Group) - GroupOrder.indexOf(Right.Group));
        const ExecuteCommand = BuildWorkspaceCommands(Commands, Status, Workspace.dataset.iconsUrl);
        Status.Message = "Ready.";
        tp.LogBox.AppendLine("Ready.");
        const Customers = Commands.find(Command => Command.Name === "Customers");
        if (Workspace.dataset.autoOpenCustomers === "true" && Customers) {
            await ExecuteCommand(Customers);
        }
    } catch (Error) {
        Status.Message = "Could not load commands.";
        console.error(Error);
    }
}

/**
 * Builds the workspace status bar with the current session details.
 * @returns {tp.StatusBar}
 */
function InitializeWorkspaceStatusBar() {
    const Element = document.getElementById("WorkspaceStatus");
    const Details = Element.dataset;
    const Items = [
        { Name: "Application", Text: Details.application, Width: "minmax(0, .8fr)" },
        { Name: "Connection", Text: Details.connection, Width: "minmax(0, .65fr)", TextAlign: "center", Visible: Boolean(Details.connection) },
        { Name: "User", Text: "User: " + Details.user, Width: "minmax(0, 1fr)", TextAlign: "center" },
        { Name: "Role", Text: "User Role: " + Details.roleName, Width: "minmax(0, 1fr)", TextAlign: "center" },
        { Name: "Language", Text: "Language: " + Details.language, Width: "minmax(0, .85fr)", TextAlign: "center", Visible: Boolean(Details.language) },
        { Name: "Message", Text: "Loading commands...", Width: "minmax(0, 2fr)" },
    ];
    return new tp.StatusBar({ ElementOrSelector: Element, Items: Items });
}

/**
 * Applies theme changes immediately and persists them for the current account.
 * @param {tp.ToolBar} ToolBar The application toolbar.
 * @param {tp.StatusBar} Status The workspace status bar.
 * @returns {void}
 */
function InitializeThemeSelector(ToolBar, Status) {
    const Template = document.getElementById("ThemeSelector");
    const cboTheme = Template.content.firstElementChild.cloneNode(true);
    ToolBar.Handle.appendChild(cboTheme);
    cboTheme.addEventListener("change", async function () {
        const PreviousTheme = document.body.dataset.theme;
        const Theme = cboTheme.value;
        document.body.dataset.theme = Theme;
        cboTheme.disabled = true;
        try {
            await tp.AjaxRequest.Execute("App.SaveTheme", { Theme: Theme });
        } catch (Error) {
            document.body.dataset.theme = PreviousTheme;
            cboTheme.value = PreviousTheme;
            Status.Message = "Could not save the theme.";
            console.error(Error);
        } finally {
            cboTheme.disabled = false;
            cboTheme.focus();
        }
    });
}

/** Adds an icon command with a tooltip and an accessible name. */
function AddToolBarCommand(ToolBar, IconsUrl, Name, Title, FileName) {
    const Button = ToolBar.AddButton(Name, Title, Title);
    Button.ImageUrl = IconsUrl + FileName;
    Button.Handle.id = Name;
    Button.Handle.setAttribute("aria-label", Title);
    return Button.Handle;
}

/**
 * Builds the grouped workspace command tree and its toolbar.
 * @param {object[]} Commands The commands available to the signed-in user.
 * @param {tp.StatusBar} Status The workspace status bar.
 * @param {string} IconsUrl The toolbar image base URL.
 * @returns {function(object): Promise<void>} Executes a command in the tree.
 */
function BuildWorkspaceCommands(Commands, Status, IconsUrl) {
    const tvCommands = new tp.TreeView("#WorkspaceCommands");
    const ToolBar = new tp.ToolBar("#CommandTreeToolBar");
    ToolBar.NoText = true;
    const btnExpand = AddToolBarCommand(ToolBar, IconsUrl, "ExpandCommands", "Expand", "arrow_out.png");
    const btnCollapse = AddToolBarCommand(ToolBar, IconsUrl, "CollapseCommands", "Collapse", "arrow_in.png");
    const btnExecute = AddToolBarCommand(ToolBar, IconsUrl, "ExecuteCommand", "Execute", "lightning.png");
    const ExecuteButton = tp.GetComponent(btnExecute);
    const Groups = new Map();
    const Pending = new Set();
    let SelectedNode = null;

    for (const Command of Commands) {
        let Group = Groups.get(Command.Group);
        if (!Group) {
            Group = AddCommandNode(tvCommands, Command.Group, IconsUrl + "folder.png");
            Groups.set(Command.Group, Group);
        }

        const Node = AddCommandNode(Group, Command.Title, IconsUrl + Command.Icon);
        Node.Tag = Command;
        Node.TextElement.addEventListener("keydown", function (Event) {
            if (Event.key === "Enter" || Event.key === " ") {
                Event.preventDefault();
                SelectNode(Node);
                ExecuteSelected();
            }
        });
    }

    tvCommands.CollapseAll();
    SelectNode(null);
    tvCommands.On("NodeClick", Args => SelectNode(Args.Node));
    tvCommands.On("NodeDoubleClick", function (Args) {
        SelectNode(Args.Node);
        ExecuteSelected();
    });
    btnExpand.addEventListener("click", () => tvCommands.ExpandAll());
    btnCollapse.addEventListener("click", function () {
        tvCommands.CollapseAll();
        SelectNode(null);
    });
    btnExecute.addEventListener("click", ExecuteSelected);
    return ExecuteCommand;

    /**
     * Records the focused command and keeps the Execute action in sync.
     * @param {tp.TreeNode|null} Node The selected node.
     * @returns {void}
     */
    function SelectNode(Node) {
        SelectedNode = Node;
        tvCommands.SetFocusedNode(Node);
        const Enabled = Boolean(Node?.Tag) && !Pending.has(Node.Tag);
        ExecuteButton.Enabled = Enabled;
        btnExecute.setAttribute("aria-disabled", String(!Enabled));
    }
    /** Executes the current leaf. */
    function ExecuteSelected() {
        return ExecuteCommand(SelectedNode?.Tag);
    }
    /**
     * Executes a command once, even when activation is repeated.
     * @param {object|null|undefined} Command The command to execute.
     * @returns {Promise<void>}
     */
    async function ExecuteCommand(Command) {
        if (!Command || Pending.has(Command)) {
            return;
        }

        Pending.add(Command);
        SelectNode(SelectedNode);
        try {
            await Command.Execute();
            Status.Message = "Ready.";
        } catch (Error) {
            Status.Message = "Could not execute " + Command.Title + ".";
            console.error(Error);
        } finally {
            Pending.delete(Command);
            SelectNode(SelectedNode);
        }
    }
}

/**
 * Adds a tree node with a plain-text caption and an icon.
 * @param {tp.TreeView|tp.TreeNode} Parent The parent tree element.
 * @param {string} Title The caption.
 * @param {string} ImageUrl The icon URL.
 * @returns {tp.TreeNode}
 */
function AddCommandNode(Parent, Title, ImageUrl) {
    const Node = Parent.AddNode("");
    Node.TextElement.textContent = Title;
    Node.ToolTip = Title;
    Node.ImageUrl = ImageUrl;
    return Node;
}

InitializeWorkspace();
