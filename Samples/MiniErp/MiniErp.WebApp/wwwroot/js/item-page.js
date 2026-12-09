/** Builds nested details after both panels are attached to the splitter's parent. */
app.ItemPageBuilder = class extends tp.WebItemPageBuilder {
    /** Inserts the splitter handle ahead of the child panel. */
    CreateDetailSplitter(Parent) {
        const Element = Parent.ownerDocument.createElement("div");
        Element.style.flex = "0 0 5px";
        Element.style.backgroundColor = "#cccccc";
        Parent.appendChild(Element);
        queueMicrotask(() => {
            if (Element.previousElementSibling && Element.nextElementSibling) {
                new tp.Splitter({ ElementOrSelector: Element, IsHorizontal: true, Panel1MinSize: 180, Panel2MinSize: 160 });
            }
        });
    }
};

/** Uses the MiniErp builder for ordinary edit forms. */
app.ItemForm = class extends tp.WebDataForm {
    /** Renders the item page with support for nested details. */
    async RenderItemPageAsync() {
        if (!(this.ItemPageBuilder instanceof app.ItemPageBuilder)) {
            this.ItemPageBuilder = new app.ItemPageBuilder(this);
        }

        await super.RenderItemPageAsync();
    }
};
