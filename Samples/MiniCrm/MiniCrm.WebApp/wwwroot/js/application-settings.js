"use strict";

/**
 * Connects the application toolbar to the account settings dialog.
 * @param {HTMLElement} Button The toolbar command that opens the dialog.
 * @param {tp.StatusBar} Status The workspace status bar.
 * @returns {void}
 */
function InitializeApplicationSettings(Button, Status) {
    const Workspace = document.getElementById("Workspace");
    const Form = document.getElementById("ApplicationSettingsForm");
    const cboScope = document.getElementById("ApplicationSettingsScope");
    const Fieldset = Form.querySelector("fieldset");
    const Fields = document.getElementById("ApplicationSettingsFields");
    const Message = document.getElementById("ApplicationSettingsMessage");
    const btnOK = Form.querySelector('button[type="submit"]');
    const btnCancel = Form.querySelector("[data-cancel]");
    const cboTheme = document.getElementById("WorkspaceTheme");
    const Editors = new Map();
    let Scopes;
    let Dialog = null;

    Button.addEventListener("click", async function () {
        if (Dialog) {
            return;
        }

        cboScope.replaceChildren();
        Fields.replaceChildren();
        Fieldset.disabled = true;
        btnOK.disabled = true;
        ShowMessage("Loading settings…");
        btnCancel.disabled = true;
        Dialog = new tp.ContentWindow({
            Id: "ApplicationSettingsDialog",
            Text: "Application Settings",
            CssClasses: "crm-settings-window",
            Width: Math.min(900, document.documentElement.clientWidth - 24),
            Height: Math.min(640, document.documentElement.clientHeight - 24),
            ResizeEdges: tp.Edge.All,
            DefaultDialogResult: tp.DialogResult.None,
            ShowFooter: false,
            Content: Form,
            CloseFunc: function () {
                Dialog = null;
                Workspace.inert = false;
                requestAnimationFrame(() => Button.focus());
            },
        });
        Dialog.Handle.setAttribute("role", "dialog");
        Dialog.Handle.setAttribute("aria-modal", "true");
        Workspace.inert = true;
        Dialog.ShowModal();
        Dialog.Handle.setAttribute("aria-labelledby", Dialog.Header.id);
        try {
            const Packet = await tp.AjaxRequest.Execute("Settings.Load");
            Scopes = Packet.Settings.Scopes;
            for (const Scope of Object.keys(Scopes)) {
                if (Scopes[Scope].length > 0) {
                    cboScope.add(new Option(Scope, Scope));
                }
            }

            if (cboScope.options.length === 0) {
                ShowMessage("No settings are available.");
                return;
            }

            RenderScope();
            Fieldset.disabled = false;
            btnOK.disabled = false;
            cboScope.focus();
        } catch (Error) {
            ShowMessage("Could not load application settings.");
            console.error(Error);
        } finally {
            Dialog.Args.DefaultDialogResult = tp.DialogResult.Cancel;
            btnCancel.disabled = false;
        }
    });
    cboScope.addEventListener("change", RenderScope);
    btnCancel.addEventListener("click", function () {
        Dialog.Close();
    });
    Form.addEventListener("submit", async function (Event) {
        Event.preventDefault();
        if (btnOK.disabled) {
            return;
        }

        const Values = {};
        for (const [Name, Entry] of Editors) {
            const Value = Entry.Editor.type === "checkbox" ? String(Entry.Editor.checked) : Entry.Editor.value;
            if (Value !== Entry.InitialValue) {
                Values[Name] = Value;
            }
        }

        if (Object.keys(Values).length === 0) {
            Dialog.Close();
            return;
        }

        Dialog.Args.DefaultDialogResult = tp.DialogResult.None;
        Fieldset.disabled = true;
        btnOK.disabled = true;
        btnCancel.disabled = true;
        ShowMessage("Saving settings…");
        try {
            await tp.AjaxRequest.Execute("Settings.Save", { Changes: { Scope: cboScope.value, Values: Values } });
            if (Object.hasOwn(Values, "Ui.Theme")) {
                document.body.dataset.theme = Values["Ui.Theme"];
                cboTheme.value = Values["Ui.Theme"];
            }
            Status.Message = "Application settings saved.";
            Dialog.Close();
        } catch (Error) {
            ShowMessage("Could not save application settings.");
            console.error(Error);
        } finally {
            if (Dialog) {
                Dialog.Args.DefaultDialogResult = tp.DialogResult.Cancel;
                Fieldset.disabled = false;
                btnOK.disabled = false;
                btnCancel.disabled = false;
            }
        }
    });

    /** Builds the editors available in the selected scope. */
    function RenderScope() {
        Fields.replaceChildren();
        Editors.clear();
        ShowMessage("");
        for (const Entry of Scopes[cboScope.value]) {
            const Definition = Entry.Definition;
            let Editor;
            if (Definition.Name === "Ui.Theme") {
                Editor = document.createElement("select");
                for (const Theme of cboTheme.options) {
                    Editor.add(new Option(Theme.text, Theme.value));
                }
                Editor.value = Entry.Value;
                if (Editor.selectedIndex < 0) {
                    Editor.value = cboTheme.value;
                }
            } else if (Entry.Choices) {
                Editor = document.createElement("select");
                for (const [Value, Text] of Object.entries(Entry.Choices)) {
                    Editor.add(new Option(Text, Value));
                }
                if (!Object.hasOwn(Entry.Choices, Entry.Value)) {
                    Editor.add(new Option(Entry.Value || "Select a value", Entry.Value ?? ""));
                }
                Editor.value = Entry.Value ?? "";
            } else {
                Editor = document.createElement("input");
                Editor.type = Definition.Kind === "Boolean" ? "checkbox" : "text";
                if (Editor.type === "checkbox") {
                    Editor.checked = Entry.Value?.toLowerCase() === "true";
                } else {
                    Editor.value = Entry.Value ?? "";
                }
            }

            Editor.name = Definition.Name;
            const Label = document.createElement("label");
            Label.textContent = Definition.TitleKey;
            Label.appendChild(Editor);
            Fields.appendChild(Label);
            const InitialValue = Editor.type === "checkbox" ? String(Editor.checked) : Editor.value;
            Editors.set(Definition.Name, { Editor: Editor, InitialValue: InitialValue });
        }
    }
    /**
     * Updates the dialog status without leaving empty space for an empty message.
     * @param {string} Text The status message.
     */
    function ShowMessage(Text) {
        Message.textContent = Text;
        Message.hidden = !Text;
    }
}
