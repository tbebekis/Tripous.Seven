using Tripous.RemoteOps;
using Tripous.Data;

namespace Tripous.WebDesk;

/// <summary>
/// Loads a lookup referenced by an accessible WebDesk data module.
/// </summary>
[AjaxOperation("Lookup.GetList")]
public sealed class GetLookupList : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        string Name = GetStringParam(Request, "LookupName");
        if (string.IsNullOrWhiteSpace(Name))
        {
            throw new UnauthorizedAccessException();
        }

        AppUser User = Context.UserContext.CurrentUser;
        foreach (WebFormDef Form in WebDeskRegistry.Forms)
        {
            if (string.IsNullOrWhiteSpace(Form.Module) || !Form.CanAccess(User))
            {
                continue;
            }

            ModuleDef Module = DataRegistry.Modules.Find(Form.Module);
            if (Module == null || !Module.CanAccess(User))
            {
                continue;
            }

            foreach (TableDef Table in Module.GetTables())
            {
                FieldDef Field = Table.Fields.FirstOrDefault(Item =>
                    string.Equals(Item.LookupSource, Name, StringComparison.OrdinalIgnoreCase));
                if (Field != null)
                {
                    Request["ModuleName"] = Module.Name;
                    Request["TableName"] = Table.Name;
                    Request["ReferenceField"] = Field.Name;
                    return Task.FromResult(RemoteOperations.Execute(Request, Context.UserContext));
                }
            }
        }

        throw new UnauthorizedAccessException();
    }
}
