const assert = require("node:assert/strict");
const test = require("node:test");
const { readFileSync } = require("node:fs");
const { resolve } = require("node:path");
const { createContext, runInContext } = require("node:vm");

/** Exercise the shared browser form with real TripousJS rows and a controlled AJAX response. */
function createForm(options = {}) {
    const context = createContext({
        document: { readyState: "loading", addEventListener() {}, querySelector() { return null; } },
        app: {}, setTimeout, clearTimeout
    });
    function load(path) {
        const filename = resolve(__dirname, path);
        runInContext(readFileSync(filename, "utf8"), context, { filename });
    }
    for (const name of ["tp", "tp-Data", "tp-UI", "tp-Grid", "tp-WebDesk"]) {
        load("../../../../TripousJS/TripousJS.Assets/wwwroot/js/" + name + ".js");
    }
    load("../MiniErp.WebApp/wwwroot/js/item-page.js");
    load("../MiniErp.WebApp/wwwroot/js/document-form.js");
    const tp = runInContext("tp", context);
    const table = (Name, Fields, Data) => ({
        Name, KeyField: "Id", Columns: Fields.map(Name => ({ Name })),
        Rows: [{ State: tp.DataRowState.Unchanged, Data }]
    });
    const form = Object.create(context.app.DocumentForm.prototype);
    const requests = [];
    const errors = [];
    const saved = [];
    form.Module = new tp.DataModule({
        Name: "SalesOrder", ItemTableName: "Trade", State: tp.DataMode.Edit,
        Tables: [
            table("Trade", ["Id", "TradeStatusId", "TotalAmount"], ["order", options.status ?? 1, 10]),
            table("TradeLine", ["Id", "Quantity", "DiscountAmount", "Description"], ["line", 1, 0, ""])
        ]
    });
    form.FormState = tp.WebDataFormState.Edit;
    form.IsReadOnly = !!options.readOnly;
    form.ReportError = text => errors.push(text);
    form.UpdateToolBar = () => {};
    tp.WebDataForm.prototype.SaveAsync = async () => saved.push(form.Module.Row.Get("TotalAmount"));
    tp.AjaxRequest.Execute = async (operation, args) => {
        requests.push({ operation, args });
        const packet = structuredClone(args.DataModule);
        const line = packet.Tables[1].Rows[0]?.Data;
        packet.Tables[0].Rows[0].Data[2] = line ? line[1] * 10 - line[2] : 0;
        if (line && args.FieldName === "Quantity") {
            line[2] = 0;
        }
        await options.respond?.(requests.length);
        return { DataModule: packet };
    };
    form.WatchDraft();
    return { form, requests, errors, saved, line: form.Module.FindTable("TradeLine").Rows[0] };
}

test("committed edits calculate automatically without saving or rebuilding the grid", async () => {
    const { form, line, requests, saved } = createForm();
    line.Set("Description", "On this order only");
    assert.equal(form.Draft.Changes.length, 0);
    line.Set("Quantity", 2);
    line.Set("Quantity", 3);
    await new Promise(resolve => setTimeout(resolve, 220));
    assert.equal(requests.length, 1);
    assert.equal(requests[0].operation, "Document.Calculate");
    assert.equal(requests[0].args.TableName, "TradeLine");
    assert.equal(requests[0].args.FieldName, "Quantity");
    assert.equal(requests[0].args.RowKey, "line");
    assert.equal(form.Module.Row.Get("TotalAmount"), 30);
    assert.equal(form.Module.FindTable("TradeLine").Rows[0], line);
    assert.equal(line.Get("Description"), "On this order only");
    line.Remove();
    await form.FlushCalculations(form.Draft);
    assert.equal(form.Module.Row.Get("TotalAmount"), 0);
    assert.deepEqual(saved, []);
});

test("save waits for a new calculation when typing continues during a request", async () => {
    const gate = Promise.withResolvers();
    const { form, line, saved, requests } = createForm({ respond: () => gate.promise });
    line.Set("Quantity", 2);
    const pending = form.FlushCalculations(form.Draft);
    line.Set("Quantity", 3);
    line.Set("DiscountAmount", 5);
    const save = form.SaveAsync();
    assert.deepEqual(saved, []);
    gate.resolve();
    await pending;
    await save;
    assert.equal(requests.length, 3);
    assert.equal(line.Get("DiscountAmount"), 5);
    assert.deepEqual(saved, [25]);
});

test("a closed draft ignores a late reply and detaches its listeners", async () => {
    const { form, line, requests } = createForm();
    line.Set("Quantity", 2);
    const pending = form.FlushCalculations(form.Draft);
    form.StopWatchingDraft();
    line.Set("Quantity", 4);
    assert.equal(await pending, false);
    assert.equal(form.Module.Row.Get("TotalAmount"), 10);
    assert.equal(requests.length, 1);
});

test("a failed preview keeps edits and can be retried on Save", async () => {
    const { form, line, errors, saved } = createForm({
        respond(count) {
            if (count === 1) {
                throw new Error("Offline");
            }
        }
    });
    line.Set("Quantity", 4);
    await form.SaveAsync();
    assert.equal(errors.length, 1);
    assert.equal(line.Get("Quantity"), 4);
    assert.deepEqual(saved, []);
    await form.SaveAsync();
    assert.deepEqual(saved, [40]);
});

test("posted and read-only documents have no calculation listeners", () => {
    for (const options of [{ status: 2 }, { readOnly: true }]) {
        const { form } = createForm(options);
        assert.ok(!form.Draft);
    }
});
