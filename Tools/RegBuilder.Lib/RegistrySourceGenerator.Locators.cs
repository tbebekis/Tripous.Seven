using System.Text;
using Tripous.Data;

namespace RegBuilder.Lib;

static public partial class RegistrySourceGenerator
{
    /// <summary>
    /// Generates locators from foreign-key fields and includes their snapshot source columns.
    /// </summary>
    static public string GenerateLocators(string Sql, string NamespaceName, int VersionNumber)
    {
        return GenerateLocators(SchemaParser.Parse(Sql), NamespaceName, VersionNumber);
    }

    /// <summary>Generates source from the resolved schema tables.</summary>
    static internal string GenerateLocators(IReadOnlyList<SchemaTable> ParsedTables, string NamespaceName, int VersionNumber)
    {
        SchemaSourceGenerator.ValidateTarget(NamespaceName, VersionNumber);
        IReadOnlyList<SchemaTable> Tables = ParsedTables;
        var Locators = CollectLocators(Tables);
        StringBuilder Source = BeginRegistration(NamespaceName, VersionNumber, "Locators", "locators");
        foreach (var Entry in Locators)
        {
            var (Table, Key, Form, WebForm, ClassName, Fields) = Entry.Value;
            string[] ResultFields = Table.Columns.Where(Column => Fields.Contains(Column.Name)).Select(Column => Column.Name).ToArray();
            string[] SearchFields = Table.Columns.Where(Column => Fields.Contains(Column.Name) && !Same(Column.Name, Key)
                && FieldType(Column).Type == DataFieldType.String).Select(Column => Column.Name).ToArray();

            Source.AppendLine("        {");
            Source.AppendLine($"            LocatorDef Locator = DataRegistry.AddOrUpdateLocator({Literal(Entry.Key)});");
            Source.AppendLine($"            Locator.Source = {Literal($"select {string.Join(", ", ResultFields.Select(SqlName))} from {SqlName(Table.Name)}")};");
            Source.AppendLine($"            Locator.KeyField = {Literal(Key)};");
            if (Form != null)
            {
                Source.AppendLine($"            Locator.Form = {Literal(Form)};");
            }
            if (WebForm != null)
            {
                Source.AppendLine($"            Locator.WebForm = {Literal(WebForm)};");
            }
            if (ClassName != null)
            {
                Source.AppendLine($"            Locator.ClassName = typeof({TypeName(ClassName)}).FullName;");
            }

            foreach (string Field in ResultFields)
            {
                SchemaColumn Column = Table.Columns.Single(Item => Same(Item.Name, Field));
                Source.AppendLine($"            Locator.Add({Literal(Field)}, DataFieldType.{FieldType(Column).Type});");
            }
            Source.AppendLine($"            Locator.AddResultFields({string.Join(", ", ResultFields.Select(Literal))});");
            if (SearchFields.Length > 0)
            {
                Source.AppendLine($"            Locator.AddSearchFields({string.Join(", ", SearchFields.Select(Literal))});");
            }
            Source.AppendLine("        }");
        }

        return EndRegistration(Source);
    }

    /// <summary>
    /// Collects locator targets and combines the returned columns required by each usage.
    /// </summary>
    static Dictionary<string, (SchemaTable Table, string Key, string Form, string WebForm, string ClassName, HashSet<string> Fields)>
        CollectLocators(IReadOnlyList<SchemaTable> Tables)
    {
        Dictionary<string, (SchemaTable Table, string Key, string Form, string WebForm, string ClassName, HashSet<string> Fields)> Result =
            new(StringComparer.OrdinalIgnoreCase);
        foreach (SchemaTable Table in Tables.Where(Table => !Table.IsReference))
        {
            foreach (SchemaColumn Column in Table.Columns.Where(Column => MetadataValue(Column, "Locator") != null))
            {
                string Name = ReferenceName(Column, "Locator");
                SchemaTable Target = FindTable(Tables, Column.ForeignKey?.Table ?? Name, "locator");
                string Key = Column.ForeignKey?.Key ?? GetKey(Target).Name;
                if (PreferredColumn(Target, Key) == null)
                {
                    throw new FormatException($"Locator '{Name}' refers to an unknown key '{Target.Name}.{Key}'.");
                }

                Dictionary<string, string> Options = ReadLocatorOptions(Column);
                string Form = Options.GetValueOrDefault("Form") ?? DefaultForm(Target);
                SchemaModule Module = DefaultModule(Target);
                string WebForm = Options.GetValueOrDefault("WebForm");
                if (WebForm == null && Module?.WebFormName != null)
                {
                    string DefaultWebForm = ResolveWebFormName(Module);
                    WebForm = Same(DefaultWebForm, Form) ? null : DefaultWebForm;
                }
                string ClassName = Options.GetValueOrDefault("ClassName");
                if (!Result.TryGetValue(Name, out var Definition))
                {
                    Definition = (Target, Key, Form, WebForm, ClassName, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Key });
                    Result.Add(Name, Definition);
                }
                else if (Definition.Table != Target || !Same(Definition.Key, Key) || !Same(Definition.Form, Form)
                    || !Same(Definition.WebForm, WebForm) || !Same(Definition.ClassName, ClassName))
                {
                    throw new FormatException($"Locator '{Name}' has conflicting source declarations.");
                }

                foreach (SchemaColumn Field in Target.Columns.Where(Field => new[] { "Code", "Name", "UserName", "FullName" }
                    .Contains(Field.Name, StringComparer.OrdinalIgnoreCase)
                    || Table.Columns.Any(Item => Same(Item.SnapshotOf, $"{Target.Name}.{Field.Name}"))))
                {
                    Definition.Fields.Add(Field.Name);
                }
            }
        }

        return Result;
    }

    /// <summary>
    /// Reads the optional class and navigation targets declared on a locator field.
    /// </summary>
    static Dictionary<string, string> ReadLocatorOptions(SchemaColumn Column)
    {
        string[] Parts = SplitOptions(MetadataValue(Column, "Locator"));
        if (Parts.Length > 0 && Parts[0].Contains(':', StringComparison.Ordinal))
        {
            throw new FormatException($"Locator options on '{Column.Name}' require an explicit locator name.");
        }

        Dictionary<string, string> Result = new(StringComparer.OrdinalIgnoreCase);
        foreach (string Part in Parts.Skip(1))
        {
            string[] Option = Part.Split(':', 2);
            if (Option.Length != 2 || Option[1].Length == 0
                || !new[] { "ClassName", "Form", "WebForm" }.Contains(Option[0], StringComparer.OrdinalIgnoreCase)
                || !Result.TryAdd(Option[0], Option[1]))
            {
                throw new FormatException($"Invalid Locator option '{Part}' on '{Column.Name}'.");
            }
        }
        return Result;
    }
}
