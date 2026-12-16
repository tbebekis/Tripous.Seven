"use strict";

/** Opens the current startup step and wires its controls. */
app.InitializeStartup = function () {
    const StartupForm = document.getElementById("StartupDialogForm");
    const OpenStartupDialogButton = document.getElementById("OpenStartupDialog");

    if (StartupForm && OpenStartupDialogButton) {
        const SetupDatabase = StartupForm.dataset.preparing === "true";
        const Message = StartupForm.querySelector("[data-message]");
        let Submitting = false;
        let Dialog;

        OpenStartupDialogButton.addEventListener("click", OpenStartupDialog);
        StartupForm.querySelector("[data-cancel]").addEventListener("click", () => Dialog.Close());
        StartupForm.addEventListener("submit", () => {
            Submitting = true;
            if (SetupDatabase) {
                Dialog.Hide();
                OpenStartupDialogButton.hidden = true;
                document.getElementById("StartupStatus").textContent = "Preparing the database and schemas. Please wait...";
                document.getElementById("StartupProgress").hidden = false;
            }
        });

        if (SetupDatabase && StartupForm.dataset.testUrl) {
            InitializeDatabaseDialog();
        }
        OpenStartupDialog();

        /** Opens the current startup step in a TripousJS modal window. */
        function OpenStartupDialog() {
            Submitting = false;
            OpenStartupDialogButton.hidden = true;
            Dialog = new tp.ContentWindow({
                Text: StartupForm.dataset.title,
                Width: Number(StartupForm.dataset.width),
                Height: Number(StartupForm.dataset.height),
                ShowFooter: false,
                ResizeEdges: tp.Edge.None,
                InitialFocusSelector: StartupForm.querySelector("input:not([type=hidden]):not([disabled])")
                    ? "input:not([type=hidden]):not([disabled])" : "[data-cancel]",
                Content: StartupForm,
                CloseFunc: () => {
                    if (!Submitting) {
                        for (const Password of StartupForm.querySelectorAll("input[type=password]")) {
                            Password.value = "";
                        }
                        OpenStartupDialogButton.hidden = false;
                        requestAnimationFrame(() => OpenStartupDialogButton.focus());
                    }
                },
            });
            Dialog.Handle.classList.add("startup-window");
            Dialog.ShowModal();
        }

        /** Updates the provider fields, connection preview and server-side connection test. */
        function InitializeDatabaseDialog() {
            const Provider = document.getElementById("ServerType");
            const Preview = document.getElementById("ConnectionStringPreview");
            const Properties = document.getElementById("ConnectionProperties");
            const PropertiesTab = document.getElementById("ConnectionPropertiesTab");
            const PreviewTab = document.getElementById("ConnectionStringTab");
            const TestButton = document.getElementById("TestDatabaseConnection");

            TestButton.addEventListener("click", async () => {
                TestButton.disabled = true;
                Message.textContent = "Testing the connection...";
                try {
                    await SendConnectionRequest(StartupForm.dataset.testUrl, Message);
                } finally {
                    TestButton.disabled = false;
                }
            });

            if (!Provider) {
                return;
            }

            const Definitions = JSON.parse(Provider.dataset.providers);
            const Fields = Array.from(Properties.querySelectorAll("[data-property]"));
            ApplyProvider(false);
            Provider.addEventListener("change", () => ApplyProvider(true));
            PropertiesTab.addEventListener("click", () => SelectTab(false));
            PreviewTab.addEventListener("click", async () => {
                SelectTab(true);
                Preview.value = "Building the connection string...";
                await SendConnectionRequest(StartupForm.dataset.previewUrl, Preview);
            });
            StartupForm.addEventListener("invalid", () => SelectTab(false), true);

            /** Applies labels and validation rules for the current provider. */
            function ApplyProvider(ResetValues) {
                const ProviderDefinitions = Definitions[Provider.value];
                for (const Field of Fields) {
                    const Name = Field.dataset.property;
                    const Definition = ProviderDefinitions[Name];
                    const Label = Properties.querySelector(`[data-property-label="${Name}"]`) ?? Field.parentElement;
                    if (Definition && Label !== Field.parentElement) {
                        Label.textContent = Definition.Label;
                    }
                    Field.disabled = !Definition;
                    Field.required = Boolean(Definition?.IsRequired);
                    if (Field instanceof HTMLSelectElement) {
                        Field.replaceChildren(new Option(""));
                        for (const Value of Definition?.ValidValues ?? []) {
                            Field.add(new Option(Value));
                        }
                    }
                    if (ResetValues) {
                        if (Field.type === "checkbox") {
                            Field.checked = Definition?.DefaultValue?.toLowerCase() === "true";
                        } else {
                            Field.value = Definition?.DefaultValue ?? "";
                        }
                    }
                }
            }

            /** Switches between editable properties and the read-only preview. */
            function SelectTab(ShowPreview) {
                Properties.hidden = ShowPreview;
                Preview.hidden = !ShowPreview;
                PropertiesTab.setAttribute("aria-pressed", String(!ShowPreview));
                PreviewTab.setAttribute("aria-pressed", String(ShowPreview));
            }
        }

        /** Posts the draft and antiforgery token to a local setup action. */
        async function SendConnectionRequest(Url, Target) {
            let Text;
            try {
                const Response = await fetch(Url, { method: "POST", body: new FormData(StartupForm) });
                Text = Response.ok || Response.status === 400
                    ? await Response.text()
                    : "This setup action is unavailable.";
            } catch {
                Text = "Could not reach the application host.";
            }

            if (Target instanceof HTMLTextAreaElement) {
                Target.value = Text;
            } else {
                Target.textContent = Text;
            }
        }
    }
};

app.InitializeStartup();
