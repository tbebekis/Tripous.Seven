"use strict";

/** Changes the signed-in user's password in a server-rendered WebDesk dialog. */
app.ChangePasswordDialog = class extends tp.WebForm {
    /** Configures the window before it opens. */
    FormInitialize() {
        super.FormInitialize();
        app.LocalizeDialog(this.Handle);
        const Dialog = this.ParentControl;
        Dialog.Args.Width = Math.min(420, document.documentElement.clientWidth - 24);
        Dialog.Args.Height = Math.min(340, document.documentElement.clientHeight - 24);
        Dialog.Args.ResizeEdges = tp.Edge.None;
        Dialog.Handle.classList.add("app-password-window");
    }

    /** Binds the password fields and the submit and cancel buttons. */
    async LoadDataAsync() {
        const Dialog = this.ParentControl;
        Dialog.Handle.setAttribute("role", "dialog");
        Dialog.Handle.setAttribute("aria-modal", "true");
        Dialog.Handle.setAttribute("aria-labelledby", Dialog.Header.id);
        this.Workspace = document.getElementById("Workspace");
        this.WorkspaceWasInert = this.Workspace.inert;
        this.Workspace.inert = true;

        const Form = this.Handle;
        const StatusHandle = document.getElementById("WorkspaceStatus");
        const Status = tp.GetComponent(StatusHandle);
        const Fields = Form.querySelector("fieldset");
        const Message = Form.querySelector('[role="status"]');
        const btnSave = Form.querySelector('[type="submit"]');
        const btnCancel = Form.querySelector("[data-cancel]");
        Form.querySelector("[data-user]").textContent = StatusHandle.dataset.user;
        Form.elements.CurrentPassword.focus();

        btnCancel.addEventListener("click", () => Dialog.Close());
        Form.addEventListener("submit", async Event => {
            Event.preventDefault();
            if (Fields.disabled) {
                return;
            }

            const Values = Object.fromEntries(new FormData(Form));
            if (Values.NewPassword !== Values.ConfirmPassword) {
                Message.textContent = tp._L("The new passwords must match.");
                return;
            }

            Dialog.Args.DefaultDialogResult = tp.DialogResult.None;
            Fields.disabled = true;
            btnSave.disabled = true;
            btnCancel.disabled = true;
            Message.textContent = tp._L("Changing password…");
            try {
                await tp.AjaxRequest.Execute("AppUser.ChangePassword", Values);
                Status.Message = tp._L("Password changed.");
                Dialog.Close();
            } catch {
                Message.textContent = tp._L("Could not change the password. Check the current password and try again.");
            } finally {
                if (!this.IsDisposed) {
                    Form.reset();
                    Dialog.Args.DefaultDialogResult = tp.DialogResult.Cancel;
                    Fields.disabled = false;
                    btnSave.disabled = false;
                    btnCancel.disabled = false;
                    Form.elements.CurrentPassword.focus();
                }
            }
        });
    }

    /** Clears password fields and restores the workspace when the modal closes. */
    DoDispose() {
        this.Handle.reset();
        if (this.Workspace) {
            this.Workspace.inert = this.WorkspaceWasInert;
        }
        super.DoDispose();
    }
};
