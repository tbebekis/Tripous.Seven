using Tripous.RemoteOps;
using Tripous.Data;

namespace Tripous.WebDesk;

/// <summary>
/// Provides the Razor fragment and metadata for a registered form.
/// </summary>
[AjaxOperation("App.GetWebForm")]
public sealed class GetWebForm : AjaxOperation
{
    /// <inheritdoc />
    public override async Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        string Name = GetStringParam(Request, "WebFormName");
        WebFormDef Form = string.IsNullOrWhiteSpace(Name) ? null : WebDeskRegistry.FindForm(Name);
        if (Form == null || !Form.CanAccess(Context.UserContext.CurrentUser))
        {
            throw new UnauthorizedAccessException();
        }

        if (!string.IsNullOrWhiteSpace(Form.Module))
        {
            ModuleDef Module = DataRegistry.Modules.Find(Form.Module);
            if (Module == null || !Module.CanAccess(Context.UserContext.CurrentUser))
            {
                throw new UnauthorizedAccessException();
            }
        }

        WebFormProviderContext ProviderContext = new(Form, Context.Controller, Context.UserContext);
        RemoteResponse Response = new();
        Response["Form"] = await WebFormProviders.ExecuteAsync(ProviderContext);
        return Response;
    }
}
