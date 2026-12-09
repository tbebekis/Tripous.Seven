using System.Text;

namespace RegBuilder.Lib;

static public partial class RegistrySourceGenerator
{
    /// <summary>
    /// Generates the Avalonia form registrations for the declared top-table modules.
    /// </summary>
    static public string GenerateForms(string Sql, string NamespaceName, int VersionNumber)
    {
        return GenerateForms(SchemaParser.Parse(Sql), NamespaceName, VersionNumber);
    }

    /// <summary>Generates source from the resolved schema tables.</summary>
    static internal string GenerateForms(IReadOnlyList<SchemaTable> ParsedTables, string NamespaceName, int VersionNumber)
    {
        SchemaSourceGenerator.ValidateTarget(NamespaceName, VersionNumber);
        IReadOnlyList<SchemaTable> Tables = ParsedTables;
        StringBuilder Source = BeginRegistration(NamespaceName, VersionNumber, "Forms", "desktop forms",
            "using Tripous.Avalon.Desktop;");
        HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase);
        foreach (SchemaTable Table in Tables.Where(Table => !Table.IsReference))
        {
            foreach (SchemaModule Module in Table.ModuleDefinitions)
            {
                string Name = ResolveFormName(Module);
                if (!Names.Add(Name))
                {
                    throw new FormatException($"Duplicate desktop form name '{Name}'.");
                }

                Source.AppendLine($"        DesktopRegistry.AddForm({Literal(Name)}, TitleKey: {Literal(Name)}, Module: {Literal(Module.Name)},");
                Source.AppendLine($"            ClassName: {Literal(Module.FormClassName)}, Group: {Literal(Module.Group)},");
                Source.AppendLine($"            ItemClassName: {Literal(Module.ItemPageClassName)}, IsReadOnly: {(Table.IsReadOnly ? "true" : "false")},");
                Source.AppendLine($"            SecurityLevel: (UserLevel){(int)Module.SecurityLevel});");
            }
        }

        return EndRegistration(Source);
    }

    /// <summary>Generates the WebDesk form registrations for the declared top-table modules.</summary>
    static public string GenerateWebForms(string Sql, string NamespaceName, int VersionNumber)
    {
        return GenerateWebForms(SchemaParser.Parse(Sql), NamespaceName, VersionNumber);
    }

    /// <summary>Generates the web registrations from the resolved schema tables.</summary>
    static internal string GenerateWebForms(IReadOnlyList<SchemaTable> Tables, string NamespaceName, int VersionNumber)
    {
        SchemaSourceGenerator.ValidateTarget(NamespaceName, VersionNumber);
        StringBuilder Source = BeginRegistration(NamespaceName, VersionNumber, "WebForms", "web forms",
            "using Tripous.WebDesk;");
        HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase);
        foreach (SchemaTable Table in Tables.Where(Table => !Table.IsReference))
        {
            foreach (SchemaModule Module in Table.ModuleDefinitions)
            {
                string Name = ResolveWebFormName(Module);
                if (!Names.Add(Name))
                {
                    throw new FormatException($"Duplicate web form name '{Name}'.");
                }

                string View = Module.WebViewName == null || Same(Module.WebViewName, "Default") || Same(Module.WebViewName, "WebDataForm")
                    ? "/Views/WebForms/WebDataForm.cshtml" : Module.WebViewName;
                string ItemView = Same(Module.WebItemViewName, "Default") ? null : Module.WebItemViewName;
                Source.AppendLine($"        WebDeskRegistry.AddForm({Literal(Name)}, TitleKey: {Literal(Name)}, Module: {Literal(Module.Name)},");
                Source.AppendLine($"            ViewName: {Literal(View)}, ItemViewName: {Literal(ItemView)}, Group: {Literal(Module.Group)},");
                Source.AppendLine($"            IsReadOnly: {(Table.IsReadOnly ? "true" : "false")}, SecurityLevel: (UserLevel){(int)Module.SecurityLevel}).JsFormClassType = \"tp.WebDataForm\";");
            }
        }

        return EndRegistration(Source);
    }

    /// <summary>Uses the desktop form name when no custom web form name is declared.</summary>
    static string ResolveWebFormName(SchemaModule Module)
    {
        return Module.WebFormName == null || Same(Module.WebFormName, "Default") || Same(Module.WebFormName, "WebDataForm")
            ? ResolveFormName(Module) : Module.WebFormName;
    }

    /// <summary>
    /// Resolves an omitted or default form name to its module name.
    /// </summary>
    static string ResolveFormName(SchemaModule Module)
    {
        return Module.FormName == null || Same(Module.FormName, "Default") || Same(Module.FormName, "DataForm")
            ? Module.Name : Module.FormName;
    }
}
