using Tripous.Data;
using Tripous.RemoteOps;

namespace Tripous.WebDesk;

/// <summary>
/// Lists the forms that the current user can open in the WebDesk workspace.
/// </summary>
[AjaxOperation("App.GetWebForms")]
public sealed class GetWebForms : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        AppUser User = Context.UserContext.CurrentUser;
        var Forms = WebDeskRegistry.Forms
            .Where(Form => Form.CanAccess(User))
            .Where(Form => string.IsNullOrWhiteSpace(Form.Module)
                || DataRegistry.Modules.Find(Form.Module)?.CanAccess(User) == true)
            .Select(Form => new { Form.Name, Form.Title, Form.Group })
            .ToArray();

        RemoteResponse Response = new();
        Response["WebForms"] = Forms;
        return Task.FromResult(Response);
    }
}
