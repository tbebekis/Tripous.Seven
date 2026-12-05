"use strict";

/** Manages the Application users profile list and account creation. */
app.AppUsersForm = class extends tp.WebDataForm {
    // ● protected
    /**
     * Displays user levels with the same lookup as the profile editor.
     * @returns {Promise<void>}
     */
    async SelectListAsync() {
        await super.SelectListAsync();
        const Column = this.ListGrid?.ColumnByName("UserLevel");
        if (!Column) {
            return;
        }

        await this.ItemPageBuilder.EnsureLookupSourceAsync("UserLevel");
        const Lookup = this.Module.DataSet.FindTable("UserLevel");
        if (!Lookup || Column !== this.ListGrid?.ColumnByName("UserLevel")) {
            return;
        }

        Column.ListValueField = "Id";
        Column.ListDisplayField = "Name";
        Column.ListSource = Lookup;
        this.ListGrid.Render();
        this.RefreshListGridLayout(true);
    }
    /**
     * Updates the toolbar commands available for MiniCrm user profiles.
     * @returns {void}
     */
    EnableCommands() {
        super.EnableCommands();
        this.SetButtonVisible("Insert", false);
        this.SetButtonVisible("Delete", false);
        this.SetButtonEnabled("Insert", false);
        this.SetButtonEnabled("Delete", false);
        if (this.HomeMenu && !this.mnuCreateUser) {
            const Item = this.CreateElement("button", "", "Create User");
            Item.type = "button";
            Item.setAttribute("role", "menuitem");
            Item.addEventListener("click", () => this.CreateUserAsync());
            this.HomeMenu.appendChild(Item);
            this.mnuCreateUser = Item;
        }
        if (this.mnuCreateUser) {
            this.mnuCreateUser.disabled = this.IsReadOnly || !this.Module || this.FormState !== tp.WebDataFormState.List;
            if (!this.mnuCreateUser.disabled) {
                this.SetButtonEnabled("Home", true);
            }
        }
    }
    /**
     * Creates a standard account and refreshes the Application users list.
     * @returns {Promise<void>}
     */
    async CreateUserAsync() {
        this.HomeMenu.hidePopover();
        this.Buttons.Home.Handle.focus();
        try {
            if (!await this.ShowCreateUserDialog()) {
                return;
            }
        } catch (Error) {
            this.ReportError(tp.ExceptionText(Error));
            return;
        }

        this.ReportSuccess("User created.");
        try {
            await this.RefreshListAsync();
        } catch (Error) {
            this.ReportError("User created, but the list could not be refreshed: " + tp.ExceptionText(Error));
        }
    }
    /**
     * Opens the account creation dialog from the Application users Home menu.
     * @returns {Promise<boolean>} True when a new account was created.
     */
    async ShowCreateUserDialog() {
        const Template = document.getElementById("CreateUserFormTemplate");
        const Form = Template.content.firstElementChild.cloneNode(true);
        const Fields = Form.querySelector("fieldset");
        const Message = Form.querySelector("[role=status]");
        const btnClose = Form.querySelector("[data-cancel]");
        const btnCreate = Form.querySelector('button[type="submit"]');
        const Workspace = document.getElementById("Workspace");
        const WasInert = Workspace.inert;
        let Dialog;
        let Created = false;
        const Closed = new Promise(Resolve => {
            Dialog = new app.CreateUserDialog({
                Id: "CreateUserDialog",
                Text: "Create User",
                CssClasses: "app-create-user-dialog",
                Width: Math.min(420, document.documentElement.clientWidth - 24),
                Height: Math.min(430, document.documentElement.clientHeight - 24),
                Movable: true,
                ResizeEdges: tp.Edge.None,
                ShowFooter: false,
                Content: Form,
                CloseFunc: () => {
                    Form.reset();
                    Workspace.inert = WasInert;
                    this.Buttons.Home.Handle.focus();
                    Resolve(Created);
                },
            });
        });
        Dialog.Handle.setAttribute("role", "dialog");
        Dialog.Handle.setAttribute("aria-modal", "true");
        Workspace.inert = true;
        Dialog.ShowModal();
        Dialog.Handle.setAttribute("aria-labelledby", Dialog.Header.id);
        Form.elements.FullName.focus();
        btnClose.addEventListener("click", () => Dialog.Close());
        Form.addEventListener("submit", async Event => {
            Event.preventDefault();
            if (Fields.disabled) {
                return;
            }

            const Values = Object.fromEntries(new FormData(Form));
            Message.hidden = false;
            if (!Values.UserName.trim() || !Values.FullName.trim() || !Values.Password.trim()) {
                Message.textContent = "Enter a user name, full name and password.";
                return;
            }
            if (Values.Password !== Values.ConfirmPassword) {
                Message.textContent = "The passwords must match.";
                return;
            }

            Fields.disabled = true;
            btnCreate.disabled = true;
            btnClose.disabled = true;
            Dialog.Args.DefaultDialogResult = tp.DialogResult.None;
            Message.textContent = "Creating user…";
            try {
                await tp.AjaxRequest.Execute("AppUser.Create", Values);
                Created = true;
                Dialog.Close();
            } catch {
                Form.elements.Password.value = "";
                Form.elements.ConfirmPassword.value = "";
                Message.textContent = "Could not create the user. Check the user name and try again.";
                Dialog.Args.DefaultDialogResult = tp.DialogResult.Cancel;
                Fields.disabled = false;
                btnCreate.disabled = false;
                btnClose.disabled = false;
                Form.elements.Password.focus();
            }
        });
        return Closed;
    }
};


/** A movable Create User window with a fixed size. */
app.CreateUserDialog = class extends tp.ContentWindow {
    /** Keeps the window size fixed when the title bar is double-clicked. */
    Maximize() {}
};
