namespace MiniErp.WebRemApp;

/// <summary>
/// Supplies the remote workspace commands and renders its registered ERP forms.
/// </summary>
[AjaxOperation("App.GetCommands")]
[AjaxOperation("App.GetWebForm")]
[AjaxOperation("App.SaveTheme")]
public sealed class RemoteWorkspaceOperations : AjaxOperation
{
    internal static readonly IReadOnlyList<string> Themes = Array.AsReadOnly(
        new[] { "Default", "Light", "Dark", "Slate", "Forest", "Coffee" });

    static readonly WebFormDef fAboutForm =
        CreateSpecialForm("AboutDialog", "About", "app.AboutDialog", "about-dialog", "General", CommandDisplayMode.Dialog);

    static readonly IReadOnlyList<WebFormDef> fSpecialForms = Array.AsReadOnly(new[]
    {
        fAboutForm,
        CreateSpecialForm("ApplicationSettingsDialog", "Application Settings", "app.AppSettingsDialog", "application-settings", "System", CommandDisplayMode.Dialog),
        CreateSpecialForm("ChangePasswordDialog", "Change Password", "app.ChangePasswordDialog", "change-password", "General", CommandDisplayMode.Dialog),
        CreateSpecialForm("ConnectionInfoDialog", "Connection Info", "app.ConnectionInfoDialog", "connection-info", "System", CommandDisplayMode.Dialog, UserLevel.Admin),
        CreateSpecialForm("StringResources", "String Resources", "app.StringResourcesForm", "string-resources", "System", CommandDisplayMode.TabPage, UserLevel.Admin),
    });

    readonly WebSession fSession;

    /// <summary>
    /// Receives the authenticated browser session accessor.
    /// </summary>
    public RemoteWorkspaceOperations(WebSession Session)
    {
        fSession = Session;
    }

    /// <inheritdoc />
    public override async Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        HttpContext Http = Context.Controller.HttpContext;
        WebSession.Session Session = fSession.Find(Http) ?? throw new UnauthorizedAccessException();
        RemoteResponse Result = new();
        WebFormDef[] ReadModels = Session.SelectViews.Where(View => View.CanAccess(Session.User)).Select(View => CreateReadModelForm(View.Name, View.TitleKey, "Views", "SelectView"))
            .Prepend(CreateReadModelForm("Dashboard", "Dashboard", "General", "AppDashboard")).ToArray();
        switch (Request.OperationName.ToUpperInvariant())
        {
            case "APP.GETCOMMANDS":
                Result["Commands"] = Session.Commands
                    .Where(Command => Command.Name != "ShowAppFolder"
                        && UserLevels.CanAccess(Session.User.UserLevel, Command.SecurityLevel))
                    .SelectMany(Command =>
                    {
                        object Entry = CreateCommand(Command.Name,
                            Command.Name == "Logout" ? "Logout" : Command.Title, Command.ImageFileName, Command.PlaceIn,
                            fSpecialForms.FirstOrDefault(Form => Form.Name.IsSameText(Command.Form)), Command.DisplayMode,
                            Command.Name == "Logout" ? "Logout" : Command.TitleKey);
                        return Command.Name == "Logout"
                            ? new[] { CreateCommand("About", fAboutForm.Title, "emotion_question.png",
                                CommandPlace.ToolBar, fAboutForm, fAboutForm.DefaultDisplayMode), Entry }
                            : new[] { Entry };
                    })
                    .Concat(Session.Forms.Values.Where(Form => Form.CanAccess(Session.User) && Session.Modules.ContainsKey(Form.Module))
                        .Select(Form => CreateCommand(Form.Name, Form.Title, "", CommandPlace.TreeView, Form)))
                    .Concat(ReadModels.Select(Form => CreateCommand(Form.Name, Form.Title, "", CommandPlace.TreeView, Form)))
                    .ToArray();
                break;

            case "APP.GETWEBFORM":
                string Name = GetStringParam(Request, "WebFormName");
                WebFormDef Form = Session.Forms.Values.Concat(fSpecialForms).Concat(ReadModels).FirstOrDefault(Item => Item.Name.IsSameText(Name)
                    && Item.CanAccess(Session.User)
                    && (Item.IsCustom || Session.Modules.ContainsKey(Item.Module)))
                    ?? throw new UnauthorizedAccessException();
                WebFormProviderContext Provider = new(Form, Context.Controller, Context.UserContext);
                SelectViewDef View = Session.SelectViews.FirstOrDefault(Item => Item.Name.IsSameText(Name));
                WebFormProviderPacket Packet = View == null
                    ? await WebFormProviders.ExecuteAsync(Provider)
                    : await new SelectViewProvider(View).ExecuteAsync(Provider);
                if (!Form.IsCustom)
                {
                    AddSelects(Packet, Session.Modules[Form.Module]);
                }
                Result["Form"] = Packet;
                break;

            case "APP.SAVETHEME":
                string Theme = GetStringParam(Request, "Theme");
                if (!Themes.Contains(Theme))
                {
                    Result.IsSuccess = false;
                    break;
                }
                Request.OperationName = "Settings.Save";
                Request.Params.Clear();
                Request["Changes"] = new { Scope = "User", Values = new Dictionary<string, string> { ["Ui.Theme"] = Theme } };
                Result = await RemoteDataOperations.ForwardAsync(Session.Api, Request, Http.RequestAborted);
                if (Result.IsSuccess)
                {
                    Session.Theme = Theme;
                }
                break;
        }
        return Result;
    }

    /// <summary>
    /// Renders the shared select view partial with the display definition supplied by the API.
    /// </summary>
    sealed class SelectViewProvider : StandardWebFormProvider
    {
        readonly SelectViewDef fDefinition;

        /// <summary>
        /// Creates the provider for a standalone view.
        /// </summary>
        internal SelectViewProvider(SelectViewDef Definition)
        {
            fDefinition = Definition;
        }

        /// <summary>
        /// Passes the view filter definitions into the Razor partial.
        /// </summary>
        protected override Task<string> GetHtmlAsync(WebFormProviderContext Context)
        {
            return Context.ViewToStringConverter.ViewToStringAsync(Context.Form.ViewName, Context.Form,
                new Dictionary<string, object> { ["SelectView"] = fDefinition });
        }
    }

    /// <summary>
    /// Creates a standalone form that obtains its data from the MiniErp API.
    /// </summary>
    static WebFormDef CreateReadModelForm(string Name, string Title, string Group, string View)
    {
        WebFormDef Form = CreateSpecialForm(Name, Title, "app.ReadModelForm", "read-model", Group, CommandDisplayMode.TabPage);
        Form.IsReadOnly = true;
        Form.ViewName = $"/Views/WebForms/{View}.cshtml";
        return Form;
    }

    /// <summary>
    /// Builds a web form from the accessible ERP form and module descriptors supplied by the API.
    /// </summary>
    internal static WebFormDef CreateForm(JsonNode Descriptor, JsonNode Module)
    {
        string Name = Descriptor["Name"].GetValue<string>();
        string Group = Descriptor["Group"].GetValue<string>();
        string TableName = Module["Table"]?["Name"]?.GetValue<string>();
        WebFormDef Form = new()
        {
            Name = Name,
            TitleKey = Descriptor["TitleKey"]?.GetValue<string>() ?? Name,
            Module = Descriptor["Module"].GetValue<string>(),
            Group = Group,
            SecurityLevel = Group == "System" || Name == "SysNumberSeries" ? UserLevel.Admin : UserLevel.None,
            IsReadOnly = Descriptor["IsReadOnly"]?.GetValue<bool>() == true,
            JsFormClassType = "app.ItemForm",
            ViewName = "/Views/WebForms/WebDataForm.cshtml",
        };
        Form.JavaScriptFiles.Add("/js/item-page.js");
        if (TableName is "Trade" or "Payment" or "StockTrade" or "StockCount" or "JournalEntry")
        {
            Form.JsFormClassType = "app.DocumentForm";
            Form.JavaScriptFiles.Add("/js/document-form.js");
        }
        else if (Name == "SysAppUsers")
        {
            Form.JsFormClassType = "app.AppUsersForm";
            Form.JavaScriptFiles.Add("/js/app-users-form.js");
        }

        return Form;
    }

    /// <summary>
    /// Describes a custom dialog or tab supplied by the shared web views.
    /// </summary>
    static WebFormDef CreateSpecialForm(string Name, string Title, string JsClass, string Asset, string Group,
        CommandDisplayMode Mode, UserLevel Level = UserLevel.None)
    {
        WebFormDef Form = new()
        {
            Name = Name,
            TitleKey = Title,
            Group = Group,
            IsCustom = true,
            JsFormClassType = JsClass,
            DefaultDisplayMode = Mode,
            SecurityLevel = Level,
            ViewName = $"/Views/WebForms/{Name}.cshtml",
        };
        Form.JavaScriptFiles.Add($"/js/{Asset}.js");
        Form.CssFiles.Add($"/css/{Asset}.css");
        return Form;
    }

    /// <summary>
    /// Supplies WebDesk with the filtered list descriptors received from the API.
    /// </summary>
    static void AddSelects(WebFormProviderPacket Packet, JsonNode Module)
    {
        if (Module["SelectList"] is not JsonArray Selects)
        {
            return;
        }

        foreach (JsonNode Select in Selects)
        {
            WebFormSelectPacket Entry = new()
            {
                Name = Select["Name"]?.GetValue<string>(),
                TitleKey = Select["TitleKey"]?.GetValue<string>(),
                Title = Select["TitleKey"]?.GetValue<string>(),
                UseFilters = Select["UseFilters"]?.GetValue<bool>() == true,
            };
            if (Select["FilterDefs"] is JsonArray Filters)
            {
                foreach (JsonNode Filter in Filters)
                {
                    Entry.Filters.Add(Tripous.Json.Deserialize<WebFormSelectFilterPacket>(Filter.ToJsonString()));
                }
            }
            Packet.SelectList.Add(Entry);
        }
    }

    /// <summary>
    /// Creates a command packet for the shared browser workspace.
    /// </summary>
    static object CreateCommand(string Name, string Title, string Icon, CommandPlace Place, WebFormDef Form = null, CommandDisplayMode Mode = CommandDisplayMode.TabPage, string TitleKey = null)
    {
        return new
        {
            Name,
            Title,
            TitleKey = TitleKey ?? Form?.TitleKey ?? Title,
            Group = Form?.Group ?? "General",
            ImageFileName = Icon,
            PlaceIn = (int)Place,
            FormName = Form?.Name,
            DisplayMode = Mode,
        };
    }
}
