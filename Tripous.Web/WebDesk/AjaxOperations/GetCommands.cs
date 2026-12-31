using Tripous.Data;
using Tripous.RemoteOps;

namespace Tripous.WebDesk;

/// <summary>
/// Supplies the workspace commands available to the authenticated user.
/// </summary>
[AjaxOperation("App.GetCommands")]
public sealed class GetCommands : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        var Commands = WebDeskRegistry.Commands
            .Where(Definition => new Command(Definition).CanAccess(Context.UserContext)
                && CanAccessForm(Definition.Form, Context.UserContext.CurrentUser))
            .Select(Definition => new
            {
                Definition.Name,
                Definition.TitleKey,
                Definition.Title,
                Definition.Group,
                Definition.ImageFileName,
                PlaceIn = (int)Definition.PlaceIn,
                FormName = Definition.Form,
                Definition.DisplayMode,
            })
            .ToArray();

        RemoteResponse Response = new();
        Response["Commands"] = Commands;
        return Task.FromResult(Response);
    }

    /// <summary>
    /// Checks access to the target form and its module, when present.
    /// </summary>
    static bool CanAccessForm(string Name, AppUser User)
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            return true;
        }

        WebFormDef Form = WebDeskRegistry.FindForm(Name);
        return Form?.CanAccess(User) == true && (string.IsNullOrWhiteSpace(Form.Module)
            || DataRegistry.Modules.Find(Form.Module)?.CanAccess(User) == true);
    }
}
