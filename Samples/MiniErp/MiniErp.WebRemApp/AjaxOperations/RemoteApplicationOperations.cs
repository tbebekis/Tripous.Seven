namespace MiniErp.WebRemApp;

/// <summary>
/// Adapts the shared web dialogs to the corresponding MiniErp WebApi operations.
/// </summary>
[AjaxOperation("Settings.Load")]
[AjaxOperation("Settings.Save")]
[AjaxOperation("AppUser.ChangePassword")]
[AjaxOperation("AppUser.Create")]
[AjaxOperation("App.ConnectionInfo")]
[AjaxOperation("App.ToggleLogSql")]
[AjaxOperation("App.GetStringResources")]
[AjaxOperation("Translations.Load")]
[AjaxOperation("Translations.Save")]
[AjaxOperation("Translations.Delete")]
public sealed class RemoteApplicationOperations : AjaxOperation
{
    readonly WebSession fSession;

    /// <summary>
    /// Receives the authenticated browser session accessor.
    /// </summary>
    public RemoteApplicationOperations(WebSession Session)
    {
        fSession = Session;
    }

    /// <inheritdoc />
    public override async Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        HttpContext Http = Context.Controller.HttpContext;
        WebSession.Session Session = fSession.Find(Http) ?? throw new UnauthorizedAccessException();
        string Operation = Request.OperationName.ToUpperInvariant();
        if (Operation is "APPUSER.CREATE" or "APP.CONNECTIONINFO" or "APP.TOGGLELOGSQL"
            or "TRANSLATIONS.LOAD" or "TRANSLATIONS.SAVE" or "TRANSLATIONS.DELETE")
        {
            if (!(Session.User.IsAdmin || Session.User.IsGod))
            {
                throw new UnauthorizedAccessException();
            }
        }

        switch (Operation)
        {
            case "APPUSER.CREATE":
            case "APPUSER.CHANGEPASSWORD":
                if (Operation == "APPUSER.CHANGEPASSWORD"
                    && GetStringParam(Request, "NewPassword") != GetStringParam(Request, "ConfirmPassword"))
                {
                    return new RemoteResponse { IsSuccess = false };
                }
                if (Operation == "APPUSER.CREATE" &&
                    GetStringParam(Request, "Password") != GetStringParam(Request, "ConfirmPassword"))
                {
                    return new RemoteResponse { IsSuccess = false };
                }
                break;
            case "TRANSLATIONS.LOAD":
                Request.OperationName = "App.ResourceTranslations.Load";
                break;
            case "TRANSLATIONS.SAVE":
                Request.OperationName = "App.ResourceTranslations.Save";
                Request["ResKey"] = GetStringParam(Request, "Key");
                Request["ResValue"] = GetStringParam(Request, "Value");
                break;
            case "TRANSLATIONS.DELETE":
                Request.OperationName = "App.ResourceTranslations.Delete";
                Request["ResKey"] = GetStringParam(Request, "Key");
                break;
        }

        Request["IncludeSqlLog"] = false;
        RemoteResponse Result = await RemoteDataOperations.ForwardAsync(Session.Api, Request, Http.RequestAborted);
        if (!Result.IsSuccess)
        {
            return Result;
        }

        if (Operation == "TRANSLATIONS.LOAD")
        {
            SetTranslationColumns(Result);
        }
        else if (Operation == "SETTINGS.SAVE" && Request["Changes"] is JsonElement Changes
            && Changes.TryGetProperty("Scope", out JsonElement Scope) && Scope.GetString() == "User"
            && Changes.TryGetProperty("Values", out JsonElement Values))
        {
            if (Values.TryGetProperty("Ui.Theme", out JsonElement Theme)
                && RemoteWorkspaceOperations.Themes.Contains(Theme.GetString()))
            {
                Session.Theme = Theme.GetString();
            }

            if (Values.TryGetProperty("Ui.OpenDashboardOnStartup", out JsonElement Dashboard)
                && bool.TryParse(Dashboard.GetString(), out bool OpenDashboard))
            {
                Session.OpenDashboard = OpenDashboard;
            }
        }

        return Result;
    }

    /// <summary>
    /// Combines the API table schema and language metadata for the shared translation grid.
    /// </summary>
    static void SetTranslationColumns(RemoteResponse Result)
    {
        JsonArray Languages = (JsonArray)Result["Languages"];
        JsonArray Columns = ((JsonNode)Result["Table"])["Columns"].AsArray();
        Result["Columns"] = Columns.Select(Column =>
        {
            string Name = Column["Name"].GetValue<string>();
            JsonNode Language = Languages.FirstOrDefault(Item => Item["ColumnName"]?.GetValue<string>() == Name);
            return new
            {
                Name,
                Id = Language?["LanguageId"]?.GetValue<string>(),
                Caption = Column["Title"]?.GetValue<string>() ?? Name,
                ReadOnly = Language == null || Language["ReadOnly"]?.GetValue<bool>() == true,
            };
        }).ToArray();
    }
}
