"use strict";

/** Initializes navigation and the form tabs for the signed-in workspace. */
async function InitializeWorkspace() {
    const Workspace = document.getElementById("Workspace");
    const Status = document.getElementById("WorkspaceStatus");
    const Sidebar = document.getElementById("CommandsSidebar");
    const edtLog = document.getElementById("WorkspaceLog");
    const LogoutForm = document.getElementById("LogoutForm");
    const Token = LogoutForm.querySelector("input[name=__RequestVerificationToken]").value;
    const ToolBar = new tp.ToolBar({ ElementOrSelector: "#ApplicationToolBar" });
    ToolBar.NoText = true;
    const btnToggleCommands = AddToolBarCommand(ToolBar, Workspace.dataset.iconsUrl, "ToggleCommands", "Commands", "layout_sidebar.png");
    const btnToggleLog = AddToolBarCommand(ToolBar, Workspace.dataset.iconsUrl, "ToggleLog", "Log", "file_extension_log.png");
    const btnClearLog = AddToolBarCommand(ToolBar, Workspace.dataset.iconsUrl, "ClearLog", "Clear Log", "draw_eraser.png");
    const btnLogout = AddToolBarCommand(ToolBar, Workspace.dataset.iconsUrl, "Logout", "Logout", "door_out.png");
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
    };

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
        BuildWorkspaceCommands(Packet.WebForms, PageHandler, Status, Workspace.dataset.iconsUrl);
        Status.textContent = "Ready.";
        tp.LogBox.AppendLine("Ready.");
    } catch (Error) {
        Status.textContent = "Could not load commands.";
        console.error(Error);
    }
}

/** Adds an icon command with a tooltip and an accessible name. */
function AddToolBarCommand(ToolBar, IconsUrl, Name, Title, FileName) {
    const Button = ToolBar.AddButton(Name, Title, Title);
    Button.ImageUrl = IconsUrl + FileName;
    Button.Handle.id = Name;
    Button.Handle.setAttribute("aria-label", Title);
    return Button.Handle;
}

/** Creates one command per accessible form, grouped by the form's registry group. */
function BuildWorkspaceCommands(Forms, PageHandler, Status, IconsUrl) {
    const Commands = document.getElementById("WorkspaceCommands");
    const Groups = new Map();
    for (const Form of Forms) {
        let Group = Groups.get(Form.Group);
        if (!Group) {
            Group = document.createElement("details");
            Group.open = true;
            const Summary = document.createElement("summary");
            Summary.append(CreateCommandIcon(IconsUrl, "folder.png"), Form.Group);
            Group.appendChild(Summary);
            Groups.set(Form.Group, Group);
            Commands.appendChild(Group);
        }

        const Button = document.createElement("button");
        Button.type = "button";
        Button.className = "crm-form-command";
        Button.append(CreateCommandIcon(IconsUrl, "book_open.png"), Form.Title);
        Button.addEventListener("click", async function () {
            Button.disabled = true;
            try {
                await PageHandler.OpenAsync(Form.Name);
                Status.textContent = Form.Title;
            } catch (Error) {
                Status.textContent = "Could not open " + Form.Title + ".";
                console.error(Error);
            } finally {
                Button.disabled = false;
            }
        });
        Group.appendChild(Button);
    }
}

/** Creates a decorative icon for a labeled command. */
function CreateCommandIcon(IconsUrl, FileName) {
    const Icon = document.createElement("img");
    Icon.className = "crm-command-icon";
    Icon.src = IconsUrl + FileName;
    Icon.alt = "";
    return Icon;
}

InitializeWorkspace();
