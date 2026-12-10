namespace MiniErp.WebApp;

/// <summary>
/// Supplies the MiniErp user context and request-scoped SQL diagnostics to WebDesk.
/// </summary>
public sealed class AjaxController : WebDeskAjaxController
{
    /// <inheritdoc />
    protected override UserContext GetUserContext()
    {
        return HttpContext.RequestServices.GetRequiredService<WebSession>().UserContext;
    }

    /// <inheritdoc />
    public override async Task OnActionExecutionAsync(ActionExecutingContext Context, ActionExecutionDelegate Next)
    {
        if (HttpContext.RequestServices.GetRequiredService<AppDb>().IsPublicDemo)
        {
            if (Context.ActionArguments.TryGetValue("Request", out object Argument)
                && Argument is RemoteRequest DemoRequest && !PublicDemo.AllowsOperation(DemoRequest.OperationName))
            {
                Context.Result = StatusCode(StatusCodes.Status403Forbidden);
                return;
            }

            await base.OnActionExecutionAsync(Context, Next);
            return;
        }

        AppUser User = GetUserContext()?.CurrentUser;
        if (User == null || !(User.IsAdmin || User.IsGod) || !Db.Settings.LogSqlStatements
            || HttpContext.Request.Headers["X-MiniErp-Log-Sql"] != "1"
            || !Context.ActionArguments.TryGetValue("Request", out object Value)
            || Value is not RemoteRequest Request
            || Request.OperationName?.StartsWith("DataModule.", StringComparison.OrdinalIgnoreCase) != true)
        {
            await base.OnActionExecutionAsync(Context, Next);
            return;
        }

        List<string> Statements = [];
        int Remaining = 64_000;
        ActionExecutedContext Executed = await SqlStore.CaptureSqlStatements(() => Next(), Statement =>
        {
            if (Statement.Length <= Remaining)
            {
                Statements.Add(Statement);
                Remaining -= Statement.Length;
            }
        });
        if (Statements.Count > 0 && Executed.Result is JsonResult Result)
        {
            var Options = Tripous.Json.CreateJsonOptions(Formatted: false);
            var Envelope = JsonSerializer.SerializeToElement(Result.Value, Options);
            var Output = Envelope.EnumerateObject().ToDictionary(Item => Item.Name, Item => (object)Item.Value);
            Output["SqlStatements"] = Statements;
            Result.Value = Output;
        }
    }
}
