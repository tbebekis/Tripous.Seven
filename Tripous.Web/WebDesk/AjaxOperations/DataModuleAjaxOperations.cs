using Tripous.RemoteOps;
using Tripous.Data;

namespace Tripous.WebDesk;

/// <summary>
/// Dispatches the supported WebDesk data module operations through RemoteOps.
/// </summary>
[AjaxOperation("DataModule.Initialize")]
[AjaxOperation("DataModule.SelectList")]
[AjaxOperation("DataModule.Edit")]
[AjaxOperation("DataModule.GetFactBoxes")]
[AjaxOperation("DataModule.Insert")]
[AjaxOperation("DataModule.Commit")]
[AjaxOperation("DataModule.Delete")]
public sealed class DataModuleAjaxOperations : AjaxOperation
{
    static readonly HashSet<string> fWriteOperations = new(StringComparer.OrdinalIgnoreCase)
    {
        "DataModule.Insert",
        "DataModule.Commit",
        "DataModule.Delete",
    };

    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        string ModuleName = GetStringParam(Request, "ModuleName");
        string FormName = GetStringParam(Request, "WebFormName");
        AppUser User = Context.UserContext.CurrentUser;
        ModuleDef Module = string.IsNullOrWhiteSpace(ModuleName) ? null : DataRegistry.Modules.Find(ModuleName);
        if (Module == null || !Module.CanAccess(User))
        {
            throw new UnauthorizedAccessException();
        }

        bool Write = fWriteOperations.Contains(Request.OperationName);
        bool Allowed = WebDeskRegistry.Forms.Any(Form =>
            string.Equals(Form.Module, Module.Name, StringComparison.OrdinalIgnoreCase)
            && (string.IsNullOrWhiteSpace(FormName) || Form.Name.IsSameText(FormName))
            && Form.CanAccess(User) && (!Write || !Form.IsReadOnly));
        if (!Allowed)
        {
            throw new UnauthorizedAccessException();
        }

        return Task.FromResult(RemoteOperations.Execute(Request, Context.UserContext));
    }
}
