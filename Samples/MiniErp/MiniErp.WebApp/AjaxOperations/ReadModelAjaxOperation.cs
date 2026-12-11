namespace MiniErp.WebApp;

/// <summary>
/// Renders the dashboard and select-view tables inside the browser workspace.
/// </summary>
[AjaxOperation(MiniErp.WebApi.ReadModelOperation.SelectViewOperation)]
[AjaxOperation(MiniErp.WebApi.ReadModelOperation.DashboardOperation)]
public sealed class ReadModelAjaxOperation : AjaxOperation
{
    /// <summary>
    /// Adds the rendered tables to the same packet used by remote clients.
    /// </summary>
    public override async Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        RemoteResponse Response = RemoteOperations.Execute(Request, Context.UserContext);
        if (Response.IsSuccess)
        {
            string Partial = Request.OperationName.IsSameText(MiniErp.WebApi.ReadModelOperation.DashboardOperation)
                ? "/Views/WebForms/AppDashboardTables.cshtml" : "/Views/WebForms/ReadModelTables.cshtml";
            Response["Html"] = await Context.Controller.ViewToStringAsync(Partial, Response["Tables"]);
        }

        return Response;
    }
}
