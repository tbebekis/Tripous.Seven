namespace MiniCrm.WebApp;

/// <summary>
/// Runs locators for registered, accessible MiniCrm web forms.
/// </summary>
[AjaxOperation("Locator.GetInfo")]
[AjaxOperation("Locator.Execute")]
public sealed class LocatorOperation : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        AppUser User = Context.UserContext.CurrentUser;
        string ModuleName = GetStringParam(Request, "ModuleName");
        ModuleDef Module = DataRegistry.Modules.Find(ModuleName ?? "");
        if (Module == null || !Module.CanAccess(User) ||
            !WebDeskRegistry.Forms.Any(Form => Form.Module.IsSameText(Module.Name) && Form.CanAccess(User)))
        {
            throw new UnauthorizedAccessException();
        }

        RemoteResponse Response = RemoteOperations.Execute(Request, Context.UserContext);
        if (Response["Locator"] is JsonLocatorDef Locator)
        {
            WebFormDef Target = WebDeskRegistry.Forms.FirstOrDefault(Form =>
                Form.Module.IsSameText(Locator.Form) && Form.CanAccess(User));
            ModuleDef TargetModule = Target == null ? null : DataRegistry.Modules.Find(Target.Module);
            Locator.WebForm = TargetModule?.CanAccess(User) == true ? Target.Name : "";
            Locator.Form = Locator.WebForm;
        }

        return Task.FromResult(Response);
    }
}
