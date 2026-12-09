namespace RemoteWebTemplateApp;

/// <summary>
/// Supplies the remote workspace commands and renders forms from the API registry.
/// </summary>
[AjaxOperation("App.GetCommands")]
[AjaxOperation("App.GetWebForm")]
[AjaxOperation("App.SaveTheme")]
public sealed class RemoteWorkspaceOperations : AjaxOperation
{
    internal static readonly IReadOnlyList<string> Themes = Array.AsReadOnly(
        new[] { "Default", "Light", "Dark", "Slate", "Forest", "Coffee" });

    static readonly IReadOnlyList<WebFormDef> fSpecialForms = Array.AsReadOnly(new[]
    {
        CreateSpecialForm("ApplicationSettingsDialog", "Application Settings", "app.AppSettingsDialog", "application-settings", "General", CommandDisplayMode.Dialog),
        CreateSpecialForm("ChangePasswordDialog", "Change Password", "app.ChangePasswordDialog", "change-password", "General", CommandDisplayMode.Dialog),
        CreateSpecialForm("ConnectionInfoDialog", "Connection Info", "app.ConnectionInfoDialog", "connection-info", "Setup", CommandDisplayMode.Dialog, UserLevel.Admin),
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
        switch (Request.OperationName.ToUpperInvariant())
        {
            case "APP.GETCOMMANDS":
                Result["Commands"] = Session.Commands
                    .Where(Command => Command.Name != "ShowAppFolder")
                    .Select(Command => CreateCommand(Command.Name,
                        Command.Name == "Logout" ? "Logout" : Command.Title, Command.ImageFileName, Command.PlaceIn,
                        fSpecialForms.FirstOrDefault(Form => Form.Name.IsSameText(Command.Form)), Command.DisplayMode))
                    .Concat(Session.Forms.Where(Form => Form.CanAccess(Session.User) && Session.Modules.ContainsKey(Form.Module))
                        .Select(Form => CreateCommand(Form.Name, Form.Title, "", CommandPlace.TreeView, Form)))
                    .ToArray();
                break;

            case "APP.GETWEBFORM":
                string Name = GetStringParam(Request, "WebFormName");
                WebFormDef Form = Session.Forms.Concat(fSpecialForms).FirstOrDefault(Item => Item.Name.IsSameText(Name)
                    && Item.CanAccess(Session.User)
                    && (Item.IsCustom || Session.Modules.ContainsKey(Item.Module)))
                    ?? throw new UnauthorizedAccessException();
                WebFormProviderContext Provider = new(Form, Context.Controller, Context.UserContext);
                WebFormProviderPacket Packet = await WebFormProviders.ExecuteAsync(Provider);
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
    /// Converts an authorized API form descriptor into a standard browser form.
    /// </summary>
    static internal WebFormDef CreateForm(JsonNode Descriptor)
    {
        string Name = Descriptor["Name"].GetValue<string>();
        bool IsUsersForm = Name == "SysAppUsers";
        WebFormDef Form = new()
        {
            Name = Name,
            TitleKey = Descriptor["TitleKey"]?.GetValue<string>() ?? Name,
            Module = Descriptor["Module"].GetValue<string>(),
            Group = Descriptor["Group"]?.GetValue<string>(),
            SecurityLevel = Descriptor["SecurityLevel"] is JsonNode Level ? Tripous.Json.Deserialize<UserLevel>(Level.ToJsonString()) : UserLevel.None,
            IsReadOnly = Descriptor["IsReadOnly"]?.GetValue<bool>() == true,
            JsFormClassType = IsUsersForm ? "app.AppUsersForm" : "tp.WebDataForm",
            ViewName = "/Views/WebForms/WebDataForm.cshtml",
        };
        if (IsUsersForm)
        {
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
    static object CreateCommand(string Name, string Title, string Icon, CommandPlace Place, WebFormDef Form = null, CommandDisplayMode Mode = CommandDisplayMode.TabPage)
    {
        return new
        {
            Name,
            Title,
            Group = Form?.Group ?? "General",
            ImageFileName = Icon,
            PlaceIn = (int)Place,
            FormName = Form?.Name,
            DisplayMode = Mode,
        };
    }
}
