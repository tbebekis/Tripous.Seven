"use strict";

/** Initializes navigation and the form tabs for the signed-in workspace. */
app.InitializeWorkspace = async function () {
    const Workspace = document.getElementById("Workspace");
    const Sidebar = document.getElementById("CommandsSidebar");
    const edtLog = document.getElementById("WorkspaceLog");
    const LogoutForm = document.getElementById("LogoutForm");
    const Token = LogoutForm.querySelector("input[name=__RequestVerificationToken]").value;
    const IsAdministrator = Workspace.dataset.canShowDataFactBox === "true";
    tp.CurrentUserIsAdmin = IsAdministrator;
    const IconsUrl = Workspace.dataset.iconsUrl;
    let LogSql = Workspace.dataset.logSql === "true";
    tp.Urls.AjaxExecute = Workspace.dataset.operationsUrl;
    tp.AjaxOnRequestHeadersDefaultHandler = function (Args) {
        Args.XHR.setRequestHeader("RequestVerificationToken", Token);
        if (LogSql) {
            Args.XHR.setRequestHeader("X-MiniErp-Log-Sql", "1");
            Args.XHR.addEventListener("load", () => app.AppendWorkspaceSql(Args.XHR));
        }
    };

    const LegacyTitles = new Map();
    try {
        const Packet = await tp.AjaxRequest.Execute("App.GetStringResources");
        const Culture = Packet.CultureCode || "en-US";
        const Language = new tp.Language(Culture, Culture.split("-")[0], Culture);
        Language.AddStringList(Packet.StringResources);
        // Keep translations entered under older generated form titles in existing databases.
        for (const [Key, Text] of Object.entries(Packet.StringResources || {})) {
            const Title = Key.replace(/ {2,}/g, " ").replace(/^Salespeoples$/i, "Salespeople");
            if (Title !== Key && Text && Text !== Key) {
                LegacyTitles.set(Title.toLowerCase(), Text);
            }
        }
        tp.Languages.Current = Language;
        document.documentElement.lang = Culture;
    } catch (Error) {
        tp.Languages.Current = new tp.Language("English", "en", "en-US");
        document.documentElement.lang = "en-US";
        console.warn("Could not load translations.", Error);
    }

    for (const Element of [Workspace, ...Workspace.querySelectorAll("[aria-label]")]) {
        Element.setAttribute("aria-label", tp._L(Element.getAttribute("aria-label")));
    }
    document.getElementById("CommandsTitle").textContent = tp._L("Commands");
    const Status = app.InitializeWorkspaceStatusBar();
    const ToolBar = new tp.ToolBar({ ElementOrSelector: "#ApplicationToolBar" });
    ToolBar.NoText = true;
    const CommandsSplitter = new tp.Splitter({ ElementOrSelector: "#CommandsSplitter" });
    const LogSplitter = new tp.Splitter({ ElementOrSelector: "#LogSplitter" });
    LogSplitter.IsHorizontal = true;
    tp.LogBox.Initialize(edtLog, { MaxLines: 1000 });
    tp.LogBox.AppendLine(tp._L("ApplicationStarted", "Application started."));

    const Tabs = new tp.TabControl({
        ElementOrSelector: "#WorkspaceTabs",
        CanClosePages: true,
        CanReorderPages: true,
    });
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

    const Buttons = new Map();
    const Handlers = new Map([
        ["Logout", () => LogoutForm.requestSubmit()],
        ["ClearLog", () => tp.LogBox.Clear()],
        ["ToggleLog", () => TogglePanel(edtLog, LogSplitter, "ToggleLog")],
        ["ToggleCommands", () => TogglePanel(Sidebar, CommandsSplitter, "ToggleCommands")],
        ["LogSql", async () => {
            const Packet = await tp.AjaxRequest.Execute("App.ToggleLogSql");
            LogSql = Packet.Enabled;
            Buttons.get("LogSql").setAttribute("aria-pressed", String(LogSql));
            tp.LogBox.AppendLine(tp._L(LogSql ? "SQL Statements Logging is now: ON" : "SQL Statements Logging is now: OFF"));
        }],
    ]);

    try {
        const Packet = await tp.AjaxRequest.Execute("App.GetCommands");
        for (const Command of Packet.Commands) {
            const Key = Command.TitleKey || Command.Title;
            const LegacyTitle = Command.FormName && LegacyTitles.get(Key.toLowerCase());
            if (LegacyTitle && tp._L(Key) === Key) {
                tp.Languages.Current.SetLocalizationEntry(Key, LegacyTitle);
            }
            Command.Title = tp._L(Key, Command.Title);
            if (!(Command.PlaceIn & tp.CommandPlace.ToolBar)) {
                continue;
            }

            const Button = app.AddToolBarCommand(ToolBar, IconsUrl, Command.Name, Command.Title, Command.ImageFileName);
            Buttons.set(Command.Name, Button);
            Button.addEventListener("click", () => ExecuteCommand(Command));
        }
        SetPanelButton(edtLog, "ToggleLog");
        SetPanelButton(Sidebar, "ToggleCommands");
        Buttons.get("LogSql")?.setAttribute("aria-pressed", String(LogSql));
        app.InitializeThemeSelector(ToolBar, Status);

        const TreeCommands = Packet.Commands.filter(Command => Command.PlaceIn & tp.CommandPlace.TreeView);
        app.BuildWorkspaceCommands(TreeCommands, ExecuteCommand, IconsUrl);
        Status.Message = tp._L("Ready", "Ready.");
        tp.LogBox.AppendLine(tp._L("Ready", "Ready."));
        const Dashboard = TreeCommands.find(Command => Command.Name === "Dashboard");
        if (Dashboard && Workspace.dataset.openDashboard === "true") {
            await ExecuteCommand(Dashboard);
        }
    } catch (Error) {
        Status.Message = tp._L("Could not load commands.");
        console.error(Error);
    }

    /** Updates the accessible state of a toolbar panel toggle. */
    function SetPanelButton(Panel, CommandName) {
        const Button = Buttons.get(CommandName);
        Button?.setAttribute("aria-controls", Panel.id);
        Button?.setAttribute("aria-expanded", String(!Panel.hidden));
    }

    /** Toggles a workspace panel and its splitter. */
    function TogglePanel(Panel, Splitter, CommandName) {
        Panel.hidden = !Panel.hidden;
        Splitter.Handle.hidden = Panel.hidden;
        SetPanelButton(Panel, CommandName);
    }

    /** Dispatches a command supplied by the server to its form or application handler. */
    async function ExecuteCommand(Command) {
        const Button = tp.GetComponent(Buttons.get(Command.Name));
        if (Button && !Button.Enabled) {
            return;
        }

        if (Button) {
            Button.Enabled = false;
        }
        try {
            if (Command.FormName) {
                if (Command.DisplayMode === tp.WebFormDisplayMode.Dialog) {
                    const Focused = document.activeElement;
                    try {
                        await tp.ShowWebFormModalAsync(Command.FormName);
                    } finally {
                        Focused?.focus();
                    }
                } else if (Command.DisplayMode === tp.WebFormDisplayMode.TabPage) {
                    await PageHandler.OpenAsync(Command.FormName);
                } else {
                    throw new Error("Unsupported web form display mode.");
                }
            } else {
                const Handler = Handlers.get(Command.Name);
                if (!Handler) {
                    throw new Error("No handler is registered for command " + Command.Name);
                }
                await Handler();
            }
        } catch (Error) {
            Status.Message = tp._L("Could not execute") + " " + Command.Title + ".";
            console.error(Error);
        } finally {
            if (Button) {
                Button.Enabled = true;
            }
        }
    }

};

/**
 * Builds the workspace status bar with the current session details.
 * @returns {tp.StatusBar}
 */
app.InitializeWorkspaceStatusBar = function () {
    const Element = document.getElementById("WorkspaceStatus");
    const Details = Element.dataset;
    const Items = [
        { Name: "Application", Text: Details.application, Width: "minmax(0, .8fr)" },
        { Name: "Connection", Text: Details.connection, Width: "minmax(0, .65fr)", TextAlign: "center", Visible: Boolean(Details.connection) },
        { Name: "User", Text: tp._L("User") + ": " + Details.user, Width: "minmax(0, 1fr)", TextAlign: "center" },
        { Name: "Role", Text: tp._L("User Role") + ": " + Details.roleName, Width: "minmax(0, 1fr)", TextAlign: "center" },
        { Name: "Language", Text: tp._L("Language") + ": " + Details.language, Width: "minmax(0, .85fr)", TextAlign: "center", Visible: Boolean(Details.language) },
        { Name: "Message", Text: tp._L("Loading commands..."), Width: "minmax(0, 2fr)" },
    ];
    return new tp.StatusBar({ ElementOrSelector: Element, Items: Items });
};

/**
 * Applies theme changes immediately and persists them for the current account.
 * @param {tp.ToolBar} ToolBar The application toolbar.
 * @param {tp.StatusBar} Status The workspace status bar.
 * @returns {void}
 */
app.InitializeThemeSelector = function (ToolBar, Status) {
    const Template = document.getElementById("ThemeSelector");
    const cboTheme = Template.content.firstElementChild.cloneNode(true);
    cboTheme.title = tp._L("Theme");
    cboTheme.setAttribute("aria-label", cboTheme.title);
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
            Status.Message = tp._L("Could not save the theme.");
            console.error(Error);
        } finally {
            cboTheme.disabled = false;
            cboTheme.focus();
        }
    });
};

/** Adds an icon command with a tooltip and an accessible name. */
app.AddToolBarCommand = function (ToolBar, IconsUrl, Name, Title, FileName) {
    const Button = ToolBar.AddButton(Name, Title, Title);
    Button.ImageUrl = IconsUrl + FileName;
    Button.Handle.id = Name;
    Button.Handle.setAttribute("aria-label", Title);
    return Button.Handle;
};

/**
 * Builds the grouped workspace command tree and its toolbar.
 * @param {object[]} Commands The commands available to the signed-in user.
 * @param {function(object): Promise<void>} RunCommand Executes a server command.
 * @param {string} IconsUrl The toolbar image base URL.
 * @returns {function(object): Promise<void>} Executes a command in the tree.
 */
app.BuildWorkspaceCommands = function (Commands, RunCommand, IconsUrl) {
    const tvCommands = new tp.TreeView("#WorkspaceCommands");
    const ToolBar = new tp.ToolBar("#CommandTreeToolBar");
    ToolBar.NoText = true;
    const btnExpand = app.AddToolBarCommand(ToolBar, IconsUrl, "ExpandCommands", tp._L("Expand"), "arrow_out.png");
    const btnCollapse = app.AddToolBarCommand(ToolBar, IconsUrl, "CollapseCommands", tp._L("Collapse"), "arrow_in.png");
    const btnExecute = app.AddToolBarCommand(ToolBar, IconsUrl, "ExecuteCommand", tp._L("Execute"), "lightning.png");
    const ExecuteButton = tp.GetComponent(btnExecute);
    const Groups = new Map();
    const Pending = new Set();
    let SelectedNode = null;

    const LeadingGroups = new Map([["General", 0], ["System", 1], ["Setup", 2]]);
    const SortedCommands = Commands.slice().sort((A, B) => {
        const GroupRank = (LeadingGroups.get(A.Group) ?? 3) - (LeadingGroups.get(B.Group) ?? 3);
        return GroupRank || A.Group.localeCompare(B.Group)
            || Number(B.Name === "Logout") - Number(A.Name === "Logout")
            || (LeadingGroups.has(A.Group) ? 0 : A.Title.localeCompare(B.Title));
    });

    for (const Command of SortedCommands) {
        let Group = Groups.get(Command.Group);
        if (!Group) {
            Group = app.AddCommandNode(tvCommands, tp._L(Command.Group), IconsUrl + "folder.png");
            Groups.set(Command.Group, Group);
        }

        const Node = app.AddCommandNode(Group, Command.Title, IconsUrl + "item16.png");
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
            await RunCommand(Command);
        } finally {
            Pending.delete(Command);
            SelectNode(SelectedNode);
        }
    }
};

/**
 * Adds a tree node with a plain-text caption and an icon.
 * @param {tp.TreeView|tp.TreeNode} Parent The parent tree element.
 * @param {string} Title The caption.
 * @param {string} ImageUrl The icon URL.
 * @returns {tp.TreeNode}
 */
app.AddCommandNode = function (Parent, Title, ImageUrl) {
    const Node = Parent.AddNode("");
    Node.TextElement.textContent = Title;
    Node.ToolTip = Title;
    Node.ImageUrl = ImageUrl;
    return Node;
};

app.InitializeWorkspace();

/**
 * Translates static dialog labels before the form receives any user data.
 * @param {HTMLElement} Form The dialog form.
 * @returns {void}
 */
app.LocalizeDialog = function (Form) {
    for (const Element of Form.querySelectorAll("label, legend, button, p")) {
        const Label = Element.firstChild;
        if (Label?.nodeType === Node.TEXT_NODE && Label.textContent.trim()) {
            const Key = Label.textContent.trim();
            Label.textContent = Label.textContent.replace(Key, () => tp._L(Key));
        }
    }
};
