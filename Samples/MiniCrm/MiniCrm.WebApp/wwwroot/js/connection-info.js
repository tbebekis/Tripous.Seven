"use strict";

/** Displays the active database connection in a read-only WebDesk dialog. */
app.ConnectionInfoDialog = class extends tp.WebForm {
    /** Configures the window and its Close button. */
    FormInitialize() {
        super.FormInitialize();
        app.LocalizeDialog(this.Handle);
        const Dialog = this.ParentControl;
        Dialog.Args.Width = Math.min(500, document.documentElement.clientWidth - 24);
        Dialog.Args.Height = Math.min(260, document.documentElement.clientHeight - 24);
        Dialog.Args.ResizeEdges = tp.Edge.None;
        this.Handle.querySelector("[data-close]").addEventListener("click", () => Dialog.Close());
    }

    /** Loads the connection metadata supplied by the server. */
    async LoadDataAsync() {
        const Dialog = this.ParentControl;
        Dialog.Handle.classList.add("app-connection-info-window");
        Dialog.Handle.setAttribute("role", "dialog");
        Dialog.Handle.setAttribute("aria-modal", "true");
        Dialog.Handle.setAttribute("aria-labelledby", Dialog.Header.id);
        this.Workspace = document.getElementById("Workspace");
        this.WorkspaceWasInert = this.Workspace.inert;
        this.Workspace.inert = true;
        this.Handle.querySelector("[data-close]").focus();
        try {
            const Info = await tp.AjaxRequest.Execute("App.ConnectionInfo");
            if (!this.IsDisposed) {
                this.Handle.querySelector("#ConnectionInfoName").value = Info.Name;
                this.Handle.querySelector("#ConnectionInfoProvider").value = Info.Provider;
                this.Handle.querySelector("#ConnectionInfoTimeout").value = Info.CommandTimeout;
            }
        } catch {
            if (!this.IsDisposed) {
                this.Handle.querySelector('[role="status"]').textContent = tp._L("Could not load connection information.");
            }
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
