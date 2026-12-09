namespace MiniErp.WebRemApp;

/// <summary>
/// Forwards the ERP form operations supported by WebRemApp to MiniErp.WebApi.
/// </summary>
[AjaxOperation("Document.Calculate")]
[AjaxOperation("Document.Post")]
[AjaxOperation("Document.Transform")]
[AjaxOperation("DataModule.Initialize")]
[AjaxOperation("DataModule.SelectList")]
[AjaxOperation("DataModule.Edit")]
[AjaxOperation("DataModule.GetFactBoxes")]
[AjaxOperation("DataModule.Insert")]
[AjaxOperation("DataModule.Commit")]
[AjaxOperation("DataModule.Delete")]
[AjaxOperation("Lookup.GetList")]
[AjaxOperation("Locator.GetInfo")]
[AjaxOperation("Locator.Execute")]
public sealed class RemoteDataOperations : AjaxOperation
{
    readonly WebSession fSession;

    /// <summary>
    /// Receives the browser session that owns the remote client.
    /// </summary>
    public RemoteDataOperations(WebSession Session)
    {
        fSession = Session;
    }

    /// <inheritdoc />
    public override async Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        HttpContext Http = Context.Controller.HttpContext;
        WebSession.Session Session = fSession.Find(Http) ?? throw new UnauthorizedAccessException();
        if (Request.OperationName.IsSameText("Lookup.GetList"))
        {
            ResolveLookup(Request, Session);
        }

        string Module = GetStringParam(Request, "ModuleName");
        string Form = GetStringParam(Request, "WebFormName");
        bool Write = Request.OperationName.IsSameText("DataModule.Insert")
            || Request.OperationName.IsSameText("DataModule.Commit")
            || Request.OperationName.IsSameText("DataModule.Delete")
            || Request.OperationName.StartsWith("Document.", StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(Module) || !Session.Modules.ContainsKey(Module)
            || !Session.Forms.Values.Any(Item => Item.Module.IsSameText(Module)
                && (string.IsNullOrWhiteSpace(Form) || Item.Name.IsSameText(Form))
                && Item.CanAccess(Session.User) && (!Write || !Item.IsReadOnly)))
        {
            throw new UnauthorizedAccessException();
        }

        if (Request.OperationName.IsSameText("Document.Transform"))
        {
            string TargetModule = GetStringParam(Request, "TargetModuleName");
            if (string.IsNullOrWhiteSpace(TargetModule) || !Session.Forms.TryGetValue(TargetModule, out WebFormDef Target)
                || Target.IsReadOnly || !Target.Module.IsSameText(TargetModule))
            {
                throw new UnauthorizedAccessException();
            }
        }

        Request["IncludeSqlLog"] = (Session.User.IsAdmin || Session.User.IsGod)
            && Http.Request.Headers["X-MiniErp-Log-Sql"] == "1";
        RemoteResponse Result = await ForwardAsync(Session.Api, Request, Http.RequestAborted);
        if (Result["Locator"] is JsonObject Locator)
        {
            string TargetModule = Locator["Form"]?.GetValue<string>();
            string Target = Session.Forms.Values.FirstOrDefault(Item => Item.Module.IsSameText(TargetModule) && Session.Modules.ContainsKey(Item.Module))?.Name;
            Locator["WebForm"] = Target ?? "";
            Locator["Form"] = Target ?? "";
        }
        return Result;
    }

    /// <summary>
    /// Resolves a WebDesk lookup name to a field in a ERP module available to this session.
    /// </summary>
    void ResolveLookup(RemoteRequest Request, WebSession.Session Session)
    {
        string Name = GetStringParam(Request, "LookupName");
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new UnauthorizedAccessException();
        }

        foreach (WebFormDef Form in Session.Forms.Values)
        {
            if (Session.Modules.TryGetValue(Form.Module, out JsonNode Module)
                && FindLookupField(Module["Table"], Name) is { } Reference)
            {
                Request["ModuleName"] = Form.Module;
                Request["WebFormName"] = Form.Name;
                Request["TableName"] = Reference.Table;
                Request["ReferenceField"] = Reference.Field;
                return;
            }
        }

        throw new UnauthorizedAccessException();
    }

    /// <summary>
    /// Finds a lookup field in the main table or its detail tables.
    /// </summary>
    static (string Table, string Field)? FindLookupField(JsonNode Table, string LookupName)
    {
        if (Table == null)
        {
            return null;
        }

        if (Table["Fields"] is JsonArray Fields)
        {
            foreach (JsonNode Field in Fields)
            {
                if (LookupName.IsSameText(Field["LookupSource"]?.GetValue<string>()))
                {
                    return (Table["Name"].GetValue<string>(), Field["Name"].GetValue<string>());
                }
            }
        }

        if (Table["Details"] is JsonArray Details)
        {
            foreach (JsonNode Detail in Details)
            {
                if (FindLookupField(Detail, LookupName) is { } Reference)
                {
                    return Reference;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Converts the API response into the common WebDesk Ajax envelope.
    /// </summary>
    internal static async Task<RemoteResponse> ForwardAsync(WebApiClient Api, RemoteRequest Request, CancellationToken Cancellation)
    {
        try
        {
            JsonObject Packet = await Api.ExecuteAsync(Request, Cancellation);
            RemoteResponse Result = new() { IsSuccess = Packet["IsSuccess"]?.GetValue<bool>() == true };
            foreach (var Entry in Packet)
            {
                if (Entry.Key is not ("IsSuccess" or "ErrorText"))
                {
                    Result[Entry.Key] = Entry.Value;
                }
            }
            return Result;
        }
        catch (HttpRequestException Error) when (Error.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            throw new UnauthorizedAccessException("The WebApi refused the request.", Error);
        }
        catch (HttpRequestException)
        {
            return new RemoteResponse { IsSuccess = false };
        }
    }
}
