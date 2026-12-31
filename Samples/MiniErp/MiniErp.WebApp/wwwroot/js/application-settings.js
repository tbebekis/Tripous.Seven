"use strict";

/** Edits application settings in a server-rendered WebDesk dialog. */
app.AppSettingsDialog = class extends tp.WebForm {
    /** Configures the window before the WebDesk launcher shows it. */
    FormInitialize() {
        super.FormInitialize();
        app.LocalizeDialog(this.Handle);
        const Dialog = this.ParentControl;
        Dialog.Args.Id = "ApplicationSettingsDialog";
        Dialog.Handle.id = Dialog.Args.Id;
        Dialog.Args.Width = Math.min(900, document.documentElement.clientWidth - 24);
        Dialog.Args.Height = Math.min(640, document.documentElement.clientHeight - 24);
        Dialog.Args.ResizeEdges = tp.Edge.All;
        Dialog.Args.DefaultDialogResult = tp.DialogResult.None;
        tp.AddClass(Dialog.Handle, "app-settings-window");
    }
    /**
     * Binds the rendered controls and loads settings for the available scopes.
     * @returns {Promise<void>}
     */
    async LoadDataAsync() {
        const Dialog = this.ParentControl;
        Dialog.Handle.setAttribute("role", "dialog");
        Dialog.Handle.setAttribute("aria-modal", "true");
        Dialog.Handle.setAttribute("aria-labelledby", Dialog.Header.id);
        this.Workspace = document.getElementById("Workspace");
        this.WorkspaceWasInert = this.Workspace.inert;
        this.Workspace.inert = true;
        const Status = tp.GetComponent(document.getElementById("WorkspaceStatus"));
        const Form = this.Handle;
        const cboScope = Form.querySelector("#ApplicationSettingsScope");
        const Fieldset = Form.querySelector("fieldset");
        const Fields = Form.querySelector("#ApplicationSettingsFields");
        const Message = Form.querySelector("#ApplicationSettingsMessage");
        const btnOK = Form.querySelector('button[type="submit"]');
        const btnCancel = Form.querySelector("[data-cancel]");
        const cboTheme = document.getElementById("WorkspaceTheme");
        const Editors = new Map();
        let Scopes;
        Fieldset.disabled = true;
        btnOK.disabled = true;
        btnCancel.disabled = true;
        ShowMessage("Loading settings…");

        cboScope.addEventListener("change", RenderScope);
        btnCancel.addEventListener("click", function () {
            Dialog.Close();
        });
        Form.addEventListener("submit", async Event => {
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
                if (Status) {
                    Status.Message = tp._L("Application settings saved.");
                }
                Dialog.Close();
            } catch (Error) {
                ShowMessage("Could not save application settings.");
                console.error(Error);
            } finally {
                if (!this.IsDisposed) {
                    Dialog.Args.DefaultDialogResult = tp.DialogResult.Cancel;
                    Fieldset.disabled = false;
                    btnOK.disabled = false;
                    btnCancel.disabled = false;
                }
            }
        });

        try {
            const Packet = await tp.AjaxRequest.Execute("Settings.Load");
            if (this.IsDisposed) {
                return;
            }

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
            if (!this.IsDisposed) {
                Dialog.Args.DefaultDialogResult = tp.DialogResult.Cancel;
                btnCancel.disabled = false;
            }
        }

        /** Builds the editors available in the selected scope. */
        function RenderScope() {
            Fields.replaceChildren();
            Editors.clear();
            ShowMessage("");
            const Groups = new Map();
            for (const Entry of Scopes[cboScope.value]) {
                const Group = Entry.Definition.GroupName?.trim() || "General";
                if (!Groups.has(Group)) {
                    Groups.set(Group, []);
                }
                Groups.get(Group).push(Entry);
            }

            for (const [Group, Entries] of Array.from(Groups).sort(([A], [B]) => A.localeCompare(B))) {
                const Section = document.createElement("details");
                const Heading = document.createElement("summary");
                Heading.textContent = tp._L(Group);
                const GroupFields = document.createElement("div");
                GroupFields.className = "app-settings-group-fields";
                for (const Entry of Entries.sort((A, B) => GetSettingTitle(A.Definition).localeCompare(GetSettingTitle(B.Definition)))) {
                    AppendEditor(GroupFields, Entry);
                }
                Section.append(Heading, GroupFields);
                Fields.appendChild(Section);
            }
        }

        /** Gets the display title for a setting. */
        function GetSettingTitle(Definition) {
            return tp._L(Definition.TitleKey?.trim() || Definition.Name);
        }

        /** Adds an editor and records its starting value for the save operation. */
        function AppendEditor(GroupFields, Entry) {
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
            Label.textContent = GetSettingTitle(Definition);
            Label.appendChild(Editor);
            GroupFields.appendChild(Label);
            const InitialValue = Editor.type === "checkbox" ? String(Editor.checked) : Editor.value;
            Editors.set(Definition.Name, { Editor: Editor, InitialValue: InitialValue });
        }
        /**
         * Updates the dialog status without leaving empty space for an empty message.
         * @param {string} Text The status message.
         */
        function ShowMessage(Text) {
            Message.textContent = tp._L(Text);
            Message.hidden = !Text;
        }
    }
    /** Restores the workspace when the modal closes. */
    DoDispose() {
        if (this.Workspace) {
            this.Workspace.inert = this.WorkspaceWasInert;
        }
        super.DoDispose();
    }
};
