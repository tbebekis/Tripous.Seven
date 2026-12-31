"use strict";

/** Edits the application's translations in a WebDesk tab. */
app.StringResourcesForm = class extends tp.WebForm {
    /** Initializes the toolbar and grid in the server-rendered form. */
    FormInitialize() {
        super.FormInitialize();
        const ToolbarElement = this.Handle.querySelector('[data-role="toolbar"]');
        const GridHost = this.Handle.querySelector('[data-role="grid"]');
        const Status = tp.GetComponent(document.getElementById("WorkspaceStatus"));
        const ToolBar = new tp.ToolBar(ToolbarElement);
        ToolBar.NoText = true;
        const IconsUrl = document.getElementById("Workspace").dataset.iconsUrl;
        const btnReload = app.AddToolBarCommand(ToolBar, IconsUrl, "ReloadResources", tp._L("Refresh"), "table_refresh.png");
        const btnDelete = app.AddToolBarCommand(ToolBar, IconsUrl, "DeleteResource", tp._L("Delete Resource"), "table_delete.png");
        const ReloadButton = tp.GetComponent(btnReload);
        const DeleteButton = tp.GetComponent(btnDelete);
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
        this.Grid = Grid;
        this.ToolBar = ToolBar;
        let Source;
        let Busy = false;
        let Restoring = false;
        this.LoadTranslations = async () => {
            await ChangeResources(async () => BindTranslations(await tp.AjaxRequest.Execute("Translations.Load")), false);
        };

        btnReload.addEventListener("click", async function () {
            await ChangeResources(async () => BindTranslations(await tp.AjaxRequest.Execute("Translations.Load")));
        });
        btnDelete.addEventListener("click", async function () {
            const Row = Source?.Current;
            if (Row && window.confirm(tp._L("Delete this resource key and its translations?"))) {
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
                    Column.Text = Definition.Name === "ResKey" ? tp._L("Resource Key", Definition.Caption) : Definition.Caption;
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
         * @param {boolean} ReportSuccess Whether to report a successful change.
         * @returns {Promise<boolean>}
         */
        async function ChangeResources(Execute, ReportSuccess = true) {
            if (Busy) {
                return false;
            }

            Busy = true;
            ReloadButton.Enabled = false;
            DeleteButton.Enabled = false;
            Grid.ReadOnly = true;
            try {
                await Execute();
                if (ReportSuccess && !Grid.IsDisposed) {
                    Status.Message = tp._L("String resources updated.");
                }
                return true;
            } catch (Error) {
                if (!Grid.IsDisposed) {
                    Status.Message = ReportSuccess ? "Could not update string resources." : "Could not load string resources.";
                }
                console.error(Error);
                return false;
            } finally {
                Busy = false;
                if (!Grid.IsDisposed) {
                    Grid.ReadOnly = false;
                    ReloadButton.Enabled = true;
                    DeleteButton.Enabled = true;
                }
            }
        }
    }

    /** Loads the current translations into the grid. */
    async LoadDataAsync() {
        await this.LoadTranslations();
    }

    /** Releases the controls owned by this form. */
    DoDispose() {
        this.Grid?.Dispose();
        this.ToolBar?.Dispose();
        super.DoDispose();
    }
};
