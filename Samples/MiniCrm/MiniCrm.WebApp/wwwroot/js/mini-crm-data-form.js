"use strict";

/** Displays a read-only audit timestamp with minute precision. */
class MiniCrmAuditTimestampBox extends tp.TextBox {
    /** Formats the bound timestamp for display. */
    DataValueToDataProperty(Value) {
        const Parts = tp.WebDetailDatePartColumn.MatchDateTime(Value);
        return Parts?.[2] ? Parts[1] + " " + Parts[2] : super.DataValueToDataProperty(Value);
    }
}

tp.Ui.RegisterType("MiniCrmAuditTimestampBox", MiniCrmAuditTimestampBox);

/**
 * Keeps detail locator focus and its reference menu inside the same edit operation.
 */
class MiniCrmDetailLocatorEditor extends tp.GridInplaceEditorLocator {
    /**
     * Refreshes the locator display without scrolling the grid out of edit mode.
     * @returns {void}
     */
    ShowControl() {
        const Box = this.LocatorBox;
        const Row = Box.GetTargetRow();
        Box.ReadOnly = this.Column.ReadOnly;
        Box.EnsureInfoAsync().then(() => {
            if (this.Column.Grid.Editor !== this || Box.GetTargetRow() !== Row) {
                return;
            }

            Box.RefreshInputValuesFromTargetRow();
            const Input = this.GetInput();
            Input?.focus({ preventScroll: true });
            Input?.select();
        }).catch(Error => tp.ErrorNote("Could not load the reference: " + tp.ExceptionText(Error)));
    }
    /**
     * Treats a click in the locator menu as part of the current cell edit.
     * @param {HTMLElement} Element The clicked element.
     * @returns {boolean}
     */
    ContainsHandle(Element) {
        return super.ContainsHandle(Element)
            || Boolean(this.LocatorBox.ReferenceContextMenu?.Menu?.Handle?.contains(Element));
    }
}

/**
 * Builds MiniCrm item editors, including text-backed memo fields.
 */
class MiniCrmItemPageBuilder extends tp.WebItemPageBuilder {
    // ● fields
    /** @type {WeakMap<tp.Grid, boolean>} The fitted grids and whether they contained rows when fitted. */
    FittedDetailGrids = new WeakMap();

    // ● protected
    /**
     * Includes text-backed memos in the scalar item fields.
     * @param {tp.DataColumn} Column The field definition.
     * @param {tp.DataTable} Table The item table.
     * @returns {boolean}
     */
    CanRenderColumn(Column, Table) {
        if (Column instanceof tp.DataColumn && Table instanceof tp.DataTable
            && ((Column.Name.startsWith("Customer__") && Table.FindColumn("CustomerId")?.IsLocator)
                || (Column.Name.startsWith("Contact__") && Table.FindColumn("ContactId")?.IsLocator))) {
            return false;
        }
        if (Column instanceof tp.DataColumn && Column.DataType === tp.DataType.TextBlob
            && (Column.IsMemo || Column.IsLargeMemo)
            && Column.IsBindable && !Column.IsNoInsertOrUpdate && !Column.IsExtraField && !Column.IsImage) {
            return true;
        }

        return super.CanRenderColumn(Column, Table);
    }
    /**
     * Defers locator binding until its module and reference metadata are assigned.
     * @param {tp.DataColumn} Column The field definition.
     * @returns {object} The editor configuration.
     */
    CreateControlParams(Column) {
        const Params = super.CreateControlParams(Column);
        if (Column.IsLocator) {
            Params.DataSource = null;
        }
        if (Params.ReadOnly && (Column.Name === "CreatedAt" || Column.Name === "UpdatedAt")) {
            Params.TypeName = "MiniCrmAuditTimestampBox";
        }
        return Params;
    }
    /**
     * Binds the lookup table loaded for a generated scalar editor.
     * @param {HTMLElement} Parent The host for the field row.
     * @param {tp.DataColumn} Column The field definition.
     * @returns {tp.Component} The bound field row.
     */
    CreateFieldRow(Parent, Column) {
        const Row = super.CreateFieldRow(Parent, Column);
        this.ApplyComboBoxListSource(Row.Control);
        if (Row.Control instanceof tp.LocatorBox) {
            Row.Control.DataSource = this.DataSource;
        }
        return Row;
    }
    /**
     * Shows the mapped locator display fields in place of their reference key.
     * @param {tp.DataColumn} Column The detail table column.
     * @param {tp.DataTable} Table The detail table.
     * @returns {boolean}
     */
    CanRenderDetailGridColumn(Column, Table) {
        if (!super.CanRenderDetailGridColumn(Column, Table)) {
            return false;
        }
        if (!Column.IsLocator || !Table.Locators) {
            return true;
        }

        return !Table.Locators.Items.some(Locator => {
            if (!tp.IsSameText(Locator.MapPlan?.ReferenceField, Column.Name)) {
                return false;
            }
            const SearchFields = Locator.GetInputFields(true);
            return Locator.MapPlan.Items.some(Item =>
                !tp.IsSameText(Item.TargetField, Column.Name)
                && SearchFields.some(Field => tp.IsSameText(Field, Item.SourceField))
                && super.CanRenderDetailGridColumn(Table.FindColumn(Item.TargetField), Table));
        });
    }
    /**
     * Supplies module context for the menu opened by each detail locator button.
     * @param {tp.Grid} Grid The configured detail grid.
     * @returns {void}
     */
    ApplyDetailGridReferenceMenus(Grid) {
        const Table = Grid.DataSource.Table;
        for (const Column of Grid.Columns) {
            if (!Column.IsLocator) {
                continue;
            }

            Column.LocatorModuleName = this.Form.ModuleName;
            Column.LocatorTableName = Table.Name;
            if (Column.LocatorFields.length === 0) {
                const Locator = Table.Locators?.Items.find(Item =>
                    tp.IsSameText(Item.MapPlan?.ReferenceField, Column.LocatorReferenceField));
                const Fields = Locator?.GetInputFields(true) || [];
                Column.LocatorFields = Fields;
                Column.LocatorSearchFields = Fields;
            }
            if (!Column.ReadOnly) {
                Column.Editor = new MiniCrmDetailLocatorEditor(Column);
            }
        }

        super.ApplyDetailGridReferenceMenus(Grid);
    }
    /**
     * Lays out visible detail grids and fits their columns when first shown.
     * @returns {void}
     */
    RefreshDetailGridLayout() {
        requestAnimationFrame(() => {
            for (const Grid of this.DetailGrids) {
                if (Grid.IsDisposed || Grid.Editor || !Grid.Handle?.getClientRects().length) {
                    continue;
                }

                Grid.RefreshLayout();
                const HasRows = Grid.DataSource.Rows.length > 0;
                if (this.FittedDetailGrids.get(Grid) === HasRows) {
                    continue;
                }

                if (HasRows) {
                    Grid.BestFitColumns();
                } else {
                    this.FitDetailHeaders(Grid);
                }
                for (const Column of Grid.Columns) {
                    if (Column instanceof tp.WebDetailDatePartColumn) {
                        Column.SetWidth(Math.max(Column.Width, Column.IsTime ? 64 : 104));
                    } else if (Column.IsLocator && Column.Width < 80) {
                        Column.SetWidth(80);
                    }
                }
                Grid.RefreshLayout();
                this.FittedDetailGrids.set(Grid, HasRows);
            }
        });
    }
    /**
     * Fits column captions for a detail grid that has no data cells to measure.
     * @param {tp.Grid} Grid The visible detail grid.
     * @returns {void}
     */
    FitDetailHeaders(Grid) {
        const Header = Grid.Columns.find(Column => Column.Handle?.getClientRects().length);
        if (!Header) {
            return;
        }

        const Ruler = tp.TextSizeInfo.CreateRulerElement(Header.Handle);
        try {
            for (const Column of Grid.Columns) {
                if (Column.Handle?.getClientRects().length) {
                    Column.SetWidth(Math.ceil(tp.TextSizeInfo.WidthOf(Column.Text, Ruler)) + 12);
                }
            }
        } finally {
            Ruler.remove();
        }
    }
}

/**
 * A MiniCrm data form with a Home menu for item commands.
 */
window.MiniCrmDataForm = class extends tp.WebDataForm {
    // ● protected
    /** Creates the form controls and installs the MiniCrm item editor builder. */
    CreateControls() {
        super.CreateControls();
        this.ItemPageBuilder = new MiniCrmItemPageBuilder(this);
    }
    /**
     * Lets a locator dismiss its own editor or menu before the form handles Escape.
     * @param {KeyboardEvent} Event The shortcut event.
     * @returns {Promise<void>}
     */
    async HandleWindowKeyDown(Event) {
        if (Event.key === "Escape" && Event.target instanceof HTMLElement
            && Event.target.closest(".tp-ContextMenu, .tp-LocatorBox, .tp-LocatorBox-DropDown")) {
            return;
        }

        await super.HandleWindowKeyDown(Event);
    }
    /** Fits detail columns after the edit surface becomes visible. */
    ShowItemPage() {
        super.ShowItemPage();
        this.ItemPageBuilder.RefreshDetailGridLayout();
    }
    /**
     * Adds the FactBox menu to the form toolbar.
     * @param {HTMLElement} Element The toolbar host.
     * @returns {void}
     */
    CreateToolBar(Element) {
        super.CreateToolBar(Element);

        const Home = this.Buttons.Home.Handle;
        const Menu = document.createElement("div");
        Menu.className = "crm-form-home-menu";
        Menu.popover = "auto";
        Menu.setAttribute("role", "menu");
        Menu.setAttribute("aria-label", "Home");

        const Item = document.createElement("button");
        Item.type = "button";
        Item.textContent = "Show FactBox";
        Item.setAttribute("role", "menuitemcheckbox");
        Item.addEventListener("click", () => {
            this.ToggleFactBoxPane();
            Menu.hidePopover();
            Home.focus();
        });

        Menu.appendChild(Item);
        Element.appendChild(Menu);
        this.HomeMenu = Menu;
        this.mnuFactBox = Item;
        Home.setAttribute("aria-haspopup", "menu");
        Home.setAttribute("aria-expanded", "false");

        // Native light dismissal can close the popover before Home receives its click.
        let WasOpenOnPointerDown = false;
        Home.addEventListener("pointerdown", () => {
            WasOpenOnPointerDown = Menu.matches(":popover-open");
        });
        Home.addEventListener("click", Event => {
            if (Event.detail > 0 && WasOpenOnPointerDown) {
                Menu.hidePopover();
                Event.preventDefault();
                Event.stopImmediatePropagation();
            }
            WasOpenOnPointerDown = false;
        }, true);

        Menu.addEventListener("toggle", () => {
            Home.setAttribute("aria-expanded", String(Menu.matches(":popover-open")));
        });
        this.EnableCommands();
    }
    /**
     * Adds a toolbar command while reserving FactBox for the Home menu.
     * @param {string} Command The toolbar command.
     * @param {string} ToolTip The tooltip.
     * @param {string} ImageFileName The toolbar image.
     * @returns {tp.ButtonEx|null} The command button, when present.
     */
    AddToolBarButton(Command, ToolTip, ImageFileName) {
        if (Command === "FactBox") {
            return null;
        }
        return super.AddToolBarButton(Command, ToolTip, ImageFileName);
    }
    /**
     * Opens the Home menu and routes other toolbar commands to the data form.
     * @param {tp.ToolBarItemClickEventArgs} Args The command event.
     * @returns {Promise<void>}
     */
    async HandleToolBarButtonClick(Args) {
        if (Args?.Command !== "Home") {
            await super.HandleToolBarButtonClick(Args);
            return;
        }

        const Home = this.Buttons.Home.Handle;
        const Bounds = Home.getBoundingClientRect();
        this.HomeMenu.style.top = Bounds.bottom + "px";
        this.HomeMenu.style.left = Bounds.left + "px";
        if (this.HomeMenu.matches(":popover-open")) {
            this.HomeMenu.hidePopover();
            return;
        }
        this.HomeMenu.showPopover({ source: Home });
        if (!this.mnuFactBox.disabled) {
            this.mnuFactBox.focus();
        }
    }
    /**
     * Synchronizes the menu with the active item and the pane visibility.
     * @returns {void}
     */
    EnableCommands() {
        super.EnableCommands();
        if (this.ModuleName === "SysAppUsers") {
            this.SetButtonVisible("Insert", false);
            this.SetButtonVisible("Delete", false);
            this.SetButtonEnabled("Insert", false);
            this.SetButtonEnabled("Delete", false);
        }
        const Available = tp.ShowDataFormFactBoxPane !== false;
        this.SetButtonEnabled("Home", Available);
        if (this.mnuFactBox) {
            this.mnuFactBox.disabled = !Available || this.FormState === tp.WebDataFormState.List
                || !this.FactBoxTabsHost?.hasChildNodes();
            this.mnuFactBox.setAttribute("aria-checked", String(this.FactBoxPaneVisible));
        }
    }
    /**
     * Renders the built-in FactBox tabs and the FactBoxes registered for the item.
     * @param {string} Html Optional server-rendered FactBox markup.
     * @returns {void}
     */
    RenderFactBoxes(Html) {
        this.DisposeFactBoxTabs();
        super.RenderFactBoxes(Html);
        if (!tp.IsBlankString(Html) || !this.FactBoxTabsHost) {
            return;
        }

        const Host = this.CreateElement("div", "crm-factbox-tabs");
        this.FactBoxTabsHost.appendChild(Host);
        const Tabs = new tp.TabControl(Host);
        this.FactBoxTabControl = Tabs;
        Tabs.AddPage("Info").Handle.appendChild(this.CreateInfoFactBoxPage());

        if (this.CanShowDataFactBox()) {
            const Page = Tabs.AddPage("Data").Handle;
            const Content = this.CreateElement("div", "tp-WebDataForm-DataFactBoxPage");
            this.DataFactBoxTableList = document.createElement("select");
            this.DataFactBoxTableList.size = 6;
            this.DataFactBoxTableList.setAttribute("aria-label", "Item tables");
            Content.append(this.DataFactBoxTableList, this.CreateElement("div", "tp-WebDataForm-DataFactBoxGridHost"));
            Page.appendChild(Content);
            this.InitializeDataFactBox();
        }

        for (const FactBox of this.FactBoxes) {
            const Page = Tabs.AddPage(FactBox.Title || FactBox.Name);
            Page.Handle.appendChild(this.RenderFactBoxPage(FactBox));
        }
        Tabs.SelectedIndex = 0;
    }
    /**
     * Returns true when the signed-in user may see the diagnostic Data tab.
     * @returns {boolean}
     */
    CanShowDataFactBox() {
        return document.getElementById("Workspace").dataset.canShowDataFactBox === "true";
    }
    /**
     * Creates the standard item information page from the current row and structure packet.
     * @returns {HTMLElement}
     */
    CreateInfoFactBoxPage() {
        const Page = this.CreateElement("div", "tp-WebDataForm-FactBoxPage");
        const Data = this.FactBoxes.find(FactBox => FactBox.Name === "Structure")?.Data;
        Page.append(
            this.CreateKeyValueRow("Module", this.ModuleName),
            this.CreateKeyValueRow("Table", this.Module.Row?.Table?.Name || Data?.Table?.Name || ""),
            this.CreateKeyValueRow("Key", this.Module.Id),
            this.CreateKeyValueRow("RowState", this.GetCurrentRowStateText())
        );
        if (Data) {
            this.RenderModuleStructure(Page, Data);
        }
        return Page;
    }
    /**
     * Renders the desktop-style summary and table structure.
     * @param {HTMLElement} Parent The page to populate.
     * @param {object} Data The structure packet.
     * @returns {void}
     */
    RenderModuleStructure(Parent, Data) {
        Parent.append(
            this.CreateKeyValueRow("Group", Data.ModuleGroup || ""),
            this.CreateKeyValueRow("Module Class", this.FormatClassInfo(Data.ModuleJsClassName, Data.ModuleClassName)),
            this.CreateKeyValueRow("Tables", String(Data.VisibleTableCount || 0) + "/" + String(Data.TableCount || 0) + " visible"),
            this.CreateKeyValueRow("Stocks", Data.StockCount || 0)
        );
        if (Data.Table) {
            this.RenderTableAccordion(Parent, Data.Table);
        }
    }
    /**
     * Renders the Structure tab with the module caption followed by its summary.
     * @param {HTMLElement} Parent The page to populate.
     * @param {object} Data The structure packet.
     * @returns {void}
     */
    RenderStructureFactBox(Parent, Data) {
        Parent.appendChild(this.CreateKeyValueRow("Module", (Data.ModuleTitle || "") + " (" + (Data.ModuleName || "") + ")"));
        this.RenderModuleStructure(Parent, Data);
    }
    /**
     * Releases the tab and diagnostic grid controls before rebuilding the pane.
     * @returns {void}
     */
    DisposeFactBoxTabs() {
        this.DataFactBoxGrid?.Dispose();
        this.FactBoxTabControl?.Dispose();
        this.DataFactBoxGrid = null;
        this.FactBoxTabControl = null;
    }
    /** Clears the FactBox controls before leaving the item. */
    ClearItemPage() {
        this.DisposeFactBoxTabs();
        super.ClearItemPage();
    }
    /** Releases FactBox controls when the form closes. */
    DoDispose() {
        this.DisposeFactBoxTabs();
        super.DoDispose();
    }
};


// ● prototype
/** @type {HTMLElement|null} The Home menu. */
window.MiniCrmDataForm.prototype.HomeMenu = null;
/** @type {HTMLButtonElement|null} The Show FactBox menu item. */
window.MiniCrmDataForm.prototype.mnuFactBox = null;

/**
 * Opens an accessible reference data form inside a modal window.
 * @param {string} Name The registered web form name.
 * @param {object} Options The initial list, edit or insert action.
 * @returns {Promise<object>} The modal result and selected key.
 */
async function ShowWorkspaceReferenceForm(Name, Options) {
    const Packet = await tp.AjaxRequest.Execute("App.GetWebForm", { WebFormName: Name });
    const Form = Packet.Form;
    const Host = document.createElement("div");
    Host.className = "crm-reference-form";
    Host.innerHTML = Form.Html;
    let Component;
    let Resolve;
    const Closed = new Promise(Result => { Resolve = Result; });
    const Dialog = new tp.ContentWindow({
        Text: Form.Title,
        Width: Math.min(1100, document.documentElement.clientWidth - 24),
        Height: Math.min(700, document.documentElement.clientHeight - 24),
        Content: Host,
        ShowFooter: false,
        CloseFunc: function () {
            Resolve({
                DialogResult: Component?.ModalResult || tp.DialogResult.Cancel,
                ResultData: Context.ResultData,
            });
            Component?.Dispose();
            Host.remove();
        },
    });
    const Context = new tp.WebFormContext({
        FormId: Form.Name,
        ClassName: Form.JsFormClassType,
        DisplayMode: tp.WebFormDisplayMode.Dialog,
        ParentControl: Dialog,
        Title: Form.Title,
        WebFormDef: Form,
        Packet: Packet,
        Options: Options,
    });
    try {
        Component = await Context.CreateForm(Host.firstElementChild);
        Component.On("CloseRequested", () => Dialog.Close());
        Dialog.ShowModal();
        Component.LoadData();
    } catch (Error) {
        Dialog.Close();
        throw Error;
    }

    return Closed;
}
