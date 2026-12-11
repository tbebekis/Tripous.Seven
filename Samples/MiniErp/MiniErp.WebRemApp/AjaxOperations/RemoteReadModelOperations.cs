namespace MiniErp.WebRemApp;

/// <summary>
/// Renders the dashboard and query results received from the MiniErp API.
/// </summary>
[AjaxOperation("Dashboard.Load")]
[AjaxOperation("SelectView.Execute")]
public sealed class RemoteReadModelOperations : AjaxOperation
{
    // ● private fields
    readonly WebSession fSession;

    // ● constructor
    /// <summary>
    /// Receives the browser session that owns the remote client.
    /// </summary>
    public RemoteReadModelOperations(WebSession Session)
    {
        fSession = Session;
    }

    // ● public
    /// <summary>
    /// Forwards the request and renders the returned tables using the shared partials.
    /// </summary>
    public override async Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        HttpContext Http = Context.Controller.HttpContext;
        WebSession.Session Session = fSession.Find(Http) ?? throw new UnauthorizedAccessException();
        RemoteResponse Result = await RemoteDataOperations.ForwardAsync(Session.Api, Request, Http.RequestAborted);
        if (Result.IsSuccess && Result["Tables"] is JsonArray Tables)
        {
            string Partial = Request.OperationName.IsSameText("Dashboard.Load")
                ? "/Views/WebForms/AppDashboardTables.cshtml" : "/Views/WebForms/ReadModelTables.cshtml";
            JsonDataTable[] Model = Tripous.Json.Deserialize<JsonDataTable[]>(Tables.ToJsonString());
            Result["Html"] = await Context.Controller.ViewToStringAsync(Partial, Model);
        }

        return Result;
    }
}
