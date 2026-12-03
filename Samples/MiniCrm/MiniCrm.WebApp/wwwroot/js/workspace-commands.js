"use strict";

/**
 * Appends SQL statement text scoped by the server to this response.
 * @param {XMLHttpRequest} XHR The completed Ajax request.
 * @returns {void}
 */
function AppendWorkspaceSql(XHR) {
    if (XHR.status !== 200 || !XHR.getResponseHeader("Content-Type")?.includes("application/json")) {
        return;
    }

    const Response = XHR.responseType === "json" ? XHR.response : JSON.parse(XHR.responseText);
    for (const Statement of Response?.SqlStatements || []) {
        tp.LogBox.AppendLine(Statement);
    }
}

/**
 * Opens a workspace command dialog with fresh content.
 * @param {string} Title The caption.
 * @param {HTMLElement} Content The dialog content.
 * @returns {HTMLDialogElement}
 */
function OpenWorkspaceCommandDialog(Title, Content) {
    const Dialog = document.getElementById("WorkspaceCommandDialog");
    if (Dialog.open) {
        throw new Error("A workspace command dialog is already open.");
    }

    document.getElementById("WorkspaceCommandTitle").textContent = Title;
    document.getElementById("WorkspaceCommandContent").replaceChildren(Content);
    document.getElementById("CloseWorkspaceCommand").onclick = () => Dialog.close();
    Dialog.showModal();
    return Dialog;
}

/**
 * Displays the active connection metadata for the administrator.
 * @returns {Promise<void>}
 */
async function ShowConnectionInfo() {
    const Packet = await tp.AjaxRequest.Execute("App.ConnectionInfo");
    ShowWorkspaceDetails("Connection Info", [
        ["Connection", Packet.Name],
        ["Provider", Packet.Provider],
        ["Command timeout", Packet.CommandTimeout],
    ]);
}

/**
 * Displays read-only named values in a workspace dialog.
 * @param {string} Title The window title.
 * @param {Array} Values The label and value pairs.
 * @returns {void}
 */
function ShowWorkspaceDetails(Title, Values) {
    const List = document.createElement("dl");
    for (const [Name, Value] of Values) {
        const Label = document.createElement("dt");
        const Text = document.createElement("dd");
        Label.textContent = Name;
        Text.textContent = Value ?? "";
        List.append(Label, Text);
    }
    OpenWorkspaceCommandDialog(Title, List);
}

/**
 * Opens the signed-in user's password editor.
 * @param {tp.StatusBar} Status The workspace status bar.
 * @returns {void}
 */
function ShowChangePassword(Status) {
    const Form = document.createElement("form");
    Form.className = "crm-password-form";
    Form.method = "post";
    const Heading = document.createElement("h3");
    Heading.textContent = "Change Password";
    const User = document.createElement("p");
    User.className = "crm-password-user";
    User.textContent = "User: " + document.getElementById("WorkspaceStatus").dataset.user;
    Form.append(Heading, User);
    const Fields = document.createElement("fieldset");
    for (const [Name, LabelText, Autocomplete] of [
        ["CurrentPassword", "Current Password", "current-password"],
        ["NewPassword", "New Password", "new-password"],
        ["ConfirmPassword", "Confirm Password", "new-password"],
    ]) {
        const Label = document.createElement("label");
        const Input = document.createElement("input");
        Label.textContent = LabelText;
        Input.name = Name;
        Input.type = "password";
        Input.autocomplete = Autocomplete;
        Input.required = true;
        Label.appendChild(Input);
        Fields.appendChild(Label);
    }
    const Message = document.createElement("p");
    Message.setAttribute("role", "status");
    const btnSave = document.createElement("button");
    btnSave.type = "submit";
    btnSave.textContent = "OK";
    Fields.append(Message);
    Form.appendChild(Fields);

    const Dialog = OpenWorkspaceCommandDialog("Change Password", Form);
    Dialog.classList.add("crm-password-dialog");
    const btnClose = document.getElementById("CloseWorkspaceCommand");
    btnClose.textContent = "Cancel";
    btnSave.setAttribute("form", "ChangePasswordForm");
    Form.id = "ChangePasswordForm";
    btnClose.before(btnSave);
    Form.elements.CurrentPassword.focus();
    const CancelWhileSaving = Event => {
        if (Fields.disabled) {
            Event.preventDefault();
        }
    };
    Dialog.addEventListener("cancel", CancelWhileSaving);
    Dialog.addEventListener("close", function () {
        Form.reset();
        btnSave.remove();
        btnClose.textContent = "Close";
        Dialog.classList.remove("crm-password-dialog");
        Dialog.removeEventListener("cancel", CancelWhileSaving);
    }, { once: true });
    Form.addEventListener("submit", async function (Event) {
        Event.preventDefault();
        const Values = Object.fromEntries(new FormData(Form));
        if (Values.NewPassword !== Values.ConfirmPassword) {
            Message.textContent = "The new passwords must match.";
            return;
        }

        Fields.disabled = true;
        btnSave.disabled = true;
        btnClose.disabled = true;
        Message.textContent = "Changing password…";
        try {
            await tp.AjaxRequest.Execute("AppUser.ChangePassword", Values);
            Status.Message = "Password changed.";
            Dialog.close();
        } catch {
            Message.textContent = "Could not change the password. Check the current password and try again.";
        } finally {
            Form.reset();
            Fields.disabled = false;
            btnSave.disabled = false;
            btnClose.disabled = false;
        }
    });
}

/**
 * Opens the administrator's String Resources workspace form.
 * @param {tp.TabControl} Tabs The workspace tab control.
 * @param {tp.WebFormPageHandler} PageHandler The workspace page handler.
 * @param {tp.StatusBar} Status The workspace status bar.
 * @returns {Promise<void>}
 */
async function ShowStringResources(Tabs, PageHandler, Status) {
    const Existing = PageHandler.FindPage("StringResources");
    if (Existing) {
        Tabs.SelectedPage = Existing;
        return;
    }

    const Packet = await tp.AjaxRequest.Execute("Translations.Load");
    const Page = Tabs.AddPage("String Resources");
    Page.AppPageName = "StringResources";
    Page.Handle.classList.add("crm-string-resources");
    const ToolbarElement = document.createElement("div");
    ToolbarElement.className = "crm-command-tree-toolbar";
    ToolbarElement.setAttribute("role", "toolbar");
    ToolbarElement.setAttribute("aria-label", "String resources");
    const GridHost = document.createElement("div");
    Page.Handle.append(ToolbarElement, GridHost);

    const ToolBar = new tp.ToolBar(ToolbarElement);
    ToolBar.NoText = true;
    const IconsUrl = document.getElementById("Workspace").dataset.iconsUrl;
    const btnReload = AddToolBarCommand(ToolBar, IconsUrl, "ReloadResources", "Refresh", "table_refresh.png");
    const btnDelete = AddToolBarCommand(ToolBar, IconsUrl, "DeleteResource", "Delete Resource", "table_delete.png");
    const Grid = new tp.Grid({
        ElementOrSelector: GridHost,
        AutoGenerateColumns: true,
        ToolBarVisible: false,
        GroupsVisible: false,
        FilterVisible: true,
        FooterVisible: false,
        ReadOnly: false,
        AllowUserToAddRows: false,
        AllowUserToDeleteRows: false,
    });
    Page.AppComponent = Grid;
    let Source;
    let Busy = false;
    let Restoring = false;
    BindTranslations(Packet);

    btnReload.addEventListener("click", async function () {
        await ChangeResources(async () => BindTranslations(await tp.AjaxRequest.Execute("Translations.Load")));
    });
    btnDelete.addEventListener("click", async function () {
        const Row = Source.Current;
        if (Row && window.confirm("Delete this resource key and its translations?")) {
            await ChangeResources(async function () {
                await tp.AjaxRequest.Execute("Translations.Delete", { Key: Row.Get("ResKey") });
                Row.Remove();
            });
        }
    });

    /**
     * Binds the resource table with one column per language.
     * @param {object} Data The table and language metadata.
     */
    function BindTranslations(Data) {
        if (Grid.IsDisposed) {
            return;
        }

        const Table = new tp.DataTable(Data.Table);
        const Columns = new Map(Data.Columns.map(Column => [Column.Name, Column]));
        Source = new tp.DataSource(Table);
        Grid.DataSource = Source;
        for (const Column of Grid.Columns) {
            const Definition = Columns.get(Column.DataColumn?.Name);
            if (Definition) {
                Column.Text = Definition.Caption;
                Column.ReadOnly = Definition.ReadOnly;
            }
        }
        Table.On("RowModified", async function (Args) {
            const Language = Columns.get(Args.Column?.Name);
            if (Restoring || !Language?.Id || Language.ReadOnly) {
                return;
            }

            const Saved = await ChangeResources(async function () {
                await tp.AjaxRequest.Execute("Translations.Save", {
                    Key: Args.Row.Get("ResKey"),
                    LanguageId: Language.Id,
                    Value: Args.NewValue,
                });
                Args.Row.AcceptChanges();
            });
            if (!Saved) {
                Restoring = true;
                try {
                    Args.Row.Set(Args.Column.Name, Args.OldValue);
                } finally {
                    Restoring = false;
                }
            }
        });
        requestAnimationFrame(() => {
            if (!Grid.IsDisposed) {
                Grid.RefreshLayout();
                Grid.BestFitColumns();
            }
        });
    }

    /**
     * Executes a resource operation and updates the form's status.
     * @param {function(): Promise<void>} Execute The operation.
     * @returns {Promise<boolean>}
     */
    async function ChangeResources(Execute) {
        if (Busy) {
            return false;
        }

        Busy = true;
        Grid.ReadOnly = true;
        try {
            await Execute();
            Status.Message = "String resources updated.";
            return true;
        } catch (Error) {
            Status.Message = "Could not update string resources.";
            console.error(Error);
            return false;
        } finally {
            Busy = false;
            if (!Grid.IsDisposed) {
                Grid.ReadOnly = false;
            }
        }
    }
}
