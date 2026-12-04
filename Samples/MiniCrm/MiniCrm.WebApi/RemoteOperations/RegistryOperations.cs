namespace MiniCrm.WebApi;

/// <summary>
/// Returns the definitions used by the remote desktop session.
/// </summary>
[RemoteOperation("App.GetDesktopRegistry")]
internal sealed class GetDesktopRegistryOperation : RemoteOperation
{
    // ● private fields
    static readonly JsonSerializerOptions fClientOptions = Json.CreateJsonOptions(Formatted: false,
        ExcludeProperties:
        [
            "SqlText", "ConnectionName", "ClassName", "ProviderClassName", "DesktopControlClassName",
            "WebViewName", "WebForm", "Source", "OrderBy", "EnumTypeName", "Tag", "Expression", "DefaultValue",
            "Value", "Value2",
        ]);

    // ● public
    /// <summary>
    /// Exports the desktop forms available to the authenticated user and their data definitions.
    /// </summary>
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        AppUser User = UserContext?.CurrentUser;
        if (User?.IsActive != true)
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = "An active session is required." };
        }

        (string Name, string Group, bool IsReadOnly)[] FormDefinitions =
        [
            ("SysLog", "System", true),
            ("SysAppUsers", "System", false),
            ("SysLang", "System", false),
            ("SysNumberSeries", "Setup", false),
            ("ActivityType", "Setup", false),
            ("Customer", "CRM", false),
            ("Contact", "CRM", false),
            ("Activity", "CRM", false),
        ];
        var Available = FormDefinitions
            .Select(Form => (Definition: DataRegistry.Modules.Get(Form.Name), Form.Group, Form.IsReadOnly))
            .Where(Form => Form.Definition.CanAccess(User)).ToArray();
        ModuleDef[] Modules = Available.Select(Form => Form.Definition).ToArray();
        FieldDef[] Fields = Modules.SelectMany(Module => EnumerateFields(Module.Table)).ToArray();
        var Forms = Available.Select(Form => new
        {
            Form.Definition.Name,
            Form.Definition.TitleKey,
            Form.Group,
            Form.IsReadOnly,
            Module = Form.Definition.Name,
        });
        var Packet = new
        {
            Forms,
            Modules,
            Lookups = Fields.Where(Field => Field.IsLookup).Select(Field => Field.LookupSource)
                .Distinct(StringComparer.OrdinalIgnoreCase).Select(DataRegistry.Lookups.Get),
            Locators = Fields.Where(Field => Field.IsLocator).Select(Field => Field.Locator)
                .Distinct(StringComparer.OrdinalIgnoreCase).Select(DataRegistry.Locators.Get),
        };

        RemoteResponse Result = new();
        Result["Registry"] = JsonSerializer.SerializeToElement(Packet, fClientOptions);
        Result["Commands"] = MiniCrmCommands.Create(Desktop: true)
            .Where(Definition => new Command(Definition).CanAccess(UserContext))
            .ToArray();
        return Result;
    }

    // ● private
    /// <summary>
    /// Enumerates the fields that can contribute references to a desktop form.
    /// </summary>
    static IEnumerable<FieldDef> EnumerateFields(TableDef Table)
    {
        foreach (FieldDef Field in Table.Fields)
        {
            yield return Field;
        }
        foreach (TableDef Detail in Table.Details)
        {
            foreach (FieldDef Field in EnumerateFields(Detail))
            {
                yield return Field;
            }
        }
    }
}
