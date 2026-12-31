"use strict";

/** Displays a standalone read-only query or the application dashboard. */
app.ReadModelForm = class extends tp.WebForm {
    /** Connects the filter form to the browser operation. */
    FormInitialize() {
        super.FormInitialize();
        this.ReadModel = this.Handle;

        this.FilterRows = Array.from(this.Handle.querySelectorAll("[data-filter-row]"), Element =>
            new tp.SelectFilterRow({
                ElementOrSelector: Element,
                SelectName: Element.dataset.selectName,
                FilterName: Element.dataset.filterName,
                Title: Element.dataset.title,
                TitleKey: Element.dataset.titleKey,
                FilterDataType: Element.dataset.filterType,
                BoolOp: Element.dataset.boolOp,
                ConditionOp: Element.dataset.conditionOp
            }));
        for (const Row of this.FilterRows) {
            Row.elBoolRow.classList.add("read-filter-operators");
            Row.elText.classList.add("read-filter-label");
        }
        this.Results = this.Handle.querySelector("[data-read-results]");
        this.Results.addEventListener("click", Event => {
            const Button = Event.target.closest("[data-dashboard-target]");
            if (Button) {
                this.SelectDashboardPanel(Button.dataset.dashboardTarget);
            }
        });
        const ToolBar = new tp.ControlBar(this.Handle.querySelector("[data-read-toolbar]"));
        tp.AddClass(ToolBar.Handle, tp.Classes.WebDataFormToolBar);
        const AddButton = (Name, Title, Image, Action) => {
            Title = tp._L(Title);
            const Button = ToolBar.AddButton(Title, Name, Action, Title, "", "", "/images/toolbar/" + Image);
            Button.Handle.dataset.command = Name;
            Button.Handle.setAttribute("aria-label", Title);
            return Button;
        };

        this.btnRefresh = AddButton("btnRefresh", "Refresh", "table_refresh.png", () => this.LoadDataAsync());
        const Sidebar = this.Handle.querySelector(".read-view-filters");
        if (Sidebar) {
            Sidebar.querySelector("h2").textContent = tp._L("Filters");
            const Splitter = new tp.Splitter(this.Handle.querySelector("[data-read-splitter]"));
            Splitter.Panel1MinSize = 240;
            Splitter.Panel1MaxSize = 640;
            Splitter.Panel2MinSize = 180;
            const Toggle = AddButton("btnToggleFilters", "Toggle Filters", "find.png", () => {
                Sidebar.hidden = !Sidebar.hidden;
                Splitter.Handle.hidden = Sidebar.hidden;
                Toggle.Handle.setAttribute("aria-expanded", String(!Sidebar.hidden));
            });
            Toggle.Handle.setAttribute("aria-expanded", "true");
            AddButton("btnClearFilters", "Clear Filters", "textfield_clear.png", () => {
                this.FilterRows.forEach(Row => Row.Clear());
                this.LoadDataAsync();
            });
        }

        ToolBar.AddSeparator();
        this.btnClose = AddButton("btnClose", "Close", "door_out.png", () => this.CloseForm());
    }

    /** Shows one dashboard table and marks its navigation button as selected. */
    SelectDashboardPanel(Name) {
        for (const Button of this.Results.querySelectorAll("[data-dashboard-target]")) {
            Button.setAttribute("aria-pressed", String(Button.dataset.dashboardTarget === Name));
        }
        for (const Panel of this.Results.querySelectorAll("[data-dashboard-panel]")) {
            Panel.hidden = Panel.dataset.dashboardPanel !== Name;
        }
    }

    /** Fetches the results for the current filter values. */
    async LoadDataAsync() {
        const Button = this.btnRefresh;
        const Status = this.ReadModel.querySelector("[role=status]");
        if (!Button.Enabled) {
            return;
        }

        Button.Enabled = false;
        Status.textContent = tp._L("Loading…");
        try {
            const Packet = await tp.AjaxRequest.Execute(this.ReadModel.dataset.readModel, {
                ViewName: this.ReadModel.dataset.viewName,
                Filters: this.FilterRows.map(Row => Row.GetActiveFilter()).filter(Boolean)
            });
            if (!this.IsDisposed) {
                const Selected = this.Results.querySelector('[data-dashboard-target][aria-pressed="true"]');
                this.Results.innerHTML = Packet.Html;
                for (const Label of this.Results.querySelectorAll("th, .read-model-empty, [data-dashboard-target], .read-model-table h2")) {
                    Label.textContent = tp._L(Label.dataset.titleKey || Label.textContent, Label.textContent);
                }
                if (Selected) {
                    this.SelectDashboardPanel(Selected.dataset.dashboardTarget);
                }
                Status.textContent = "";
            }
        } catch (Error) {
            if (!this.IsDisposed) {
                Status.textContent = Error.message || tp._L("Could not load data.");
            }
        } finally {
            if (!this.IsDisposed) {
                Button.Enabled = true;
            }
        }
    }
};
