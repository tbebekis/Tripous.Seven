namespace MiniErp.WebApp;

/// <summary>
/// Dispatches document actions from writable browser forms.
/// </summary>
[AjaxOperation("Document.Calculate")]
[AjaxOperation("Document.Post")]
[AjaxOperation("Document.Transform")]
public sealed class DocumentOperation : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        string ModuleName = GetStringParam(Request, "ModuleName");
        string FormName = GetStringParam(Request, "WebFormName");
        AppUser User = Context.UserContext.CurrentUser;
        ModuleDef Module = DataRegistry.Modules.Find(ModuleName);
        WebFormDef Form = WebDeskRegistry.FindForm(FormName);
        if (Module == null || !Module.CanAccess(User) || Form == null || Form.IsReadOnly
            || !string.Equals(Form.Module, ModuleName, StringComparison.OrdinalIgnoreCase) || !Form.CanAccess(User))
        {
            throw new UnauthorizedAccessException();
        }

        if (Request.OperationName.Equals("Document.Transform", StringComparison.OrdinalIgnoreCase))
        {
            string TargetModuleName = GetStringParam(Request, "TargetModuleName");
            ModuleDef TargetModule = DataRegistry.Modules.Find(TargetModuleName);
            WebFormDef TargetForm = WebDeskRegistry.FindForm(TargetModuleName);
            if (TargetModule == null || !TargetModule.CanAccess(User) || TargetForm == null || TargetForm.IsReadOnly
                || !string.Equals(TargetForm.Module, TargetModuleName, StringComparison.OrdinalIgnoreCase)
                || !TargetForm.CanAccess(User))
            {
                throw new UnauthorizedAccessException();
            }
        }

        return Task.FromResult(RemoteOperations.Execute(Request, Context.UserContext));
    }
}
