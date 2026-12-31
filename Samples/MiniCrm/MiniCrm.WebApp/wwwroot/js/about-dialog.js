"use strict";

/** Displays information about the application in a WebDesk dialog. */
app.AboutDialog = class extends tp.WebForm {
    /** Sizes the dialog and wires the Close button. */
    FormInitialize() {
        super.FormInitialize();
        const Dialog = this.ParentControl;
        Dialog.Args.Width = Math.min(440, document.documentElement.clientWidth - 24);
        Dialog.Args.Height = Math.min(280, document.documentElement.clientHeight - 24);
        Dialog.Args.ResizeEdges = tp.Edge.None;
        Dialog.Args.ShowFooter = true;
    }

    /** Labels the modal and focuses its Close button. */
    async LoadDataAsync() {
        const Dialog = this.ParentControl;
        Dialog.Handle.classList.add("app-about-window");
        Dialog.Handle.setAttribute("role", "dialog");
        Dialog.Handle.setAttribute("aria-modal", "true");
        Dialog.Handle.setAttribute("aria-labelledby", Dialog.Header.id);
        this.Workspace = document.getElementById("Workspace");
        this.WorkspaceWasInert = this.Workspace.inert;
        this.Workspace.inert = true;
        Dialog.CreateFooterButton("Close", tp._L("Close"), tp.DialogResult.Cancel).Handle.focus();
    }

    /** Restores access to the workspace when the modal closes. */
    DoDispose() {
        if (this.Workspace) {
            this.Workspace.inert = this.WorkspaceWasInert;
        }
        super.DoDispose();
    }
};
