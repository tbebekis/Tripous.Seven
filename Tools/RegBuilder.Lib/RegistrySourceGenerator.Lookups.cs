using System.Text;
using System.Text.RegularExpressions;

namespace RegBuilder.Lib;

static public partial class RegistrySourceGenerator
{
    /// <summary>
    /// Generates registrations for explicit table, enum and custom lookups.
    /// </summary>
    static public string GenerateLookups(string Sql, string NamespaceName, int VersionNumber)
    {
        return GenerateLookups(SchemaParser.Parse(Sql), NamespaceName, VersionNumber);
    }

    /// <summary>Generates source from the resolved schema tables.</summary>
    static internal string GenerateLookups(IReadOnlyList<SchemaTable> ParsedTables, string NamespaceName, int VersionNumber, ReferenceEnums Enums = null)
    {
        SchemaSourceGenerator.ValidateTarget(NamespaceName, VersionNumber);
        IReadOnlyList<SchemaTable> Tables = ParsedTables;
        var Lookups = CollectLookups(Tables);
        StringBuilder Source = BeginRegistration(NamespaceName, VersionNumber, "Lookups", "lookups");
        foreach (var Entry in Lookups)
        {
            Source.AppendLine("        {");
            Source.AppendLine($"            LookupDef Lookup = DataRegistry.AddOrUpdateLookup({Literal(Entry.Key)});");
            var (Table, EnumType, ClassName) = Entry.Value;
            if (Table != null)
            {
                SchemaColumn Key = GetKey(Table);
                SchemaColumn Display = PreferredColumn(Table, "Name", "FullName", "UserName", "Code") ?? Key;
                Source.AppendLine($"            Lookup.TableName = {Literal(Table.Name)};");
                Source.AppendLine($"            Lookup.ValueField = {Literal(Key.Name)};");
                Source.AppendLine($"            Lookup.DisplayField = {Literal(Display.Name)};");
                string Form = DefaultForm(Table);
                if (Form != null)
                {
                    Source.AppendLine($"            Lookup.Form = {Literal(Form)};");
                }
            }
            else if (EnumType != null)
            {
                Source.AppendLine($"            Lookup.EnumTypeName = typeof({TypeName(Enums?.Resolve(EnumType) ?? EnumType)}).AssemblyQualifiedName;");
            }
            else
            {
                Source.AppendLine($"            Lookup.ClassName = typeof({TypeName(ClassName)}).FullName;");
            }
            Source.AppendLine("        }");
        }

        return EndRegistration(Source);
    }

    /// <summary>
    /// Registers enum types and custom lookup source classes for discovery by Seven.
    /// </summary>
    static public string GenerateLookupSources(string Sql, string NamespaceName, int VersionNumber)
    {
        return GenerateLookupSources(SchemaParser.Parse(Sql), NamespaceName, VersionNumber);
    }

    /// <summary>Generates source from the resolved schema tables.</summary>
    static internal string GenerateLookupSources(IReadOnlyList<SchemaTable> ParsedTables, string NamespaceName, int VersionNumber, ReferenceEnums Enums = null)
    {
        SchemaSourceGenerator.ValidateTarget(NamespaceName, VersionNumber);
        var Lookups = CollectLookups(ParsedTables);
        StringBuilder Source = BeginRegistration(NamespaceName, VersionNumber, "LookupSources", "lookup source types");
        foreach (string Type in Lookups.Values.Select(Lookup => Lookup.EnumType != null ? Enums?.Resolve(Lookup.EnumType) ?? Lookup.EnumType : Lookup.ClassName)
            .Where(Name => Name != null).Distinct(StringComparer.Ordinal))
        {
            Source.AppendLine($"        TypeStore.Register(typeof({TypeName(Type)}));");
        }

        return EndRegistration(Source);
    }

    /// <summary>
    /// Resolves declared lookups and rejects inconsistent definitions of the same name.
    /// </summary>
    static Dictionary<string, (SchemaTable Table, string EnumType, string ClassName)> CollectLookups(IReadOnlyList<SchemaTable> Tables)
    {
        Dictionary<string, (SchemaTable Table, string EnumType, string ClassName)> Result = new(StringComparer.OrdinalIgnoreCase);
        foreach (SchemaTable Table in Tables.Where(Table => !Table.IsReference))
        {
            if (Table.IsLookup ?? LooksLikeLookup(Table))
            {
                AddLookup(Result, Table.Name, (Table, null, null));
            }

            foreach (SchemaColumn Column in Table.Columns)
            {
                if (MetadataValue(Column, "Enum") != null)
                {
                    string Enum = EnumName(Column);
                    AddLookup(Result, Enum, (null, Enum, null));
                }

                string Value = MetadataValue(Column, "Lookup");
                if (Value == null)
                {
                    continue;
                }

                string[] Parts = SplitOptions(Value);
                string Name = ReferenceName(Column, "Lookup");
                if (Parts.Length > 2 || Name.Contains(':', StringComparison.Ordinal))
                {
                    throw new FormatException($"Invalid Lookup metadata on '{Table.Name}.{Column.Name}'.");
                }

                string[] Option = Parts.Length == 2 ? Parts[1].Split(':', 2) : [];
                if (Parts.Length == 2 && (Option.Length != 2 || Option[1].Length == 0))
                {
                    throw new FormatException($"Invalid Lookup source on '{Table.Name}.{Column.Name}'.");
                }

                if (Option.Length == 0 || Same(Option[0], "TableName"))
                {
                    string Target = Option.Length == 0 ? Column.ForeignKey?.Table ?? Name : Option[1];
                    AddLookup(Result, Name, (FindTable(Tables, Target, "lookup"), null, null));
                }
                else if (Same(Option[0], "EnumName"))
                {
                    AddLookup(Result, Name, (null, Option[1], null));
                }
                else if (Same(Option[0], "ClassName"))
                {
                    AddLookup(Result, Name, (null, null, Option[1]));
                }
                else
                {
                    throw new FormatException($"Unknown Lookup source '{Option[0]}' on '{Table.Name}.{Column.Name}'.");
                }
            }
        }

        return Result;
    }

    /// <summary>
    /// Detects the standard short reference tables exposed as top-level modules.
    /// </summary>
    static bool LooksLikeLookup(SchemaTable Table)
    {
        return Table.Modules.Count > 0
            && Table.Columns.Any(Column => Same(Column.Name, "Id"))
            && Table.Columns.Any(Column => Same(Column.Name, "Name"))
            && Table.Columns.All(Column => new[] { "Id", "Code", "Name", "IsActive" }
                .Contains(Column.Name, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Records a lookup definition, allowing multiple fields to reuse it.
    /// </summary>
    static void AddLookup(Dictionary<string, (SchemaTable Table, string EnumType, string ClassName)> Lookups,
        string Name, (SchemaTable Table, string EnumType, string ClassName) Definition)
    {
        if (Lookups.TryGetValue(Name, out var Existing)
            && (Existing.Table != Definition.Table || !Same(Existing.EnumType, Definition.EnumType)
                || !Same(Existing.ClassName, Definition.ClassName)))
        {
            throw new FormatException($"Lookup '{Name}' has conflicting source declarations.");
        }

        Lookups[Name] = Definition;
    }

    /// <summary>Finds the primary key of a registered lookup or locator target.</summary>
    static SchemaColumn GetKey(SchemaTable Table)
    {
        return Table.Columns.SingleOrDefault(Column => Column.IsPrimaryKey)
            ?? throw new FormatException($"Table '{Table.Name}' must declare an inline primary key for reference generation.");
    }

    /// <summary>Finds the first available column in a preference list.</summary>
    static SchemaColumn PreferredColumn(SchemaTable Table, params string[] Names)
    {
        foreach (string Name in Names)
        {
            SchemaColumn Column = Table.Columns.FirstOrDefault(Item => Same(Item.Name, Name));
            if (Column != null)
            {
                return Column;
            }
        }

        return null;
    }

    /// <summary>Returns the target's matching module name or its first declared module.</summary>
    static string DefaultForm(SchemaTable Table)
    {
        SchemaModule Module = DefaultModule(Table);
        return Module == null ? null : ResolveFormName(Module);
    }

    /// <summary>Returns the target’s matching module or its first declared module.</summary>
    static SchemaModule DefaultModule(SchemaTable Table)
    {
        return Table.ModuleDefinitions.FirstOrDefault(Item => Same(Item.Name, Table.Name))
            ?? Table.ModuleDefinitions.FirstOrDefault();
    }

    /// <summary>Finds a declared target for a lookup or locator.</summary>
    static SchemaTable FindTable(IReadOnlyList<SchemaTable> Tables, string Name, string Kind)
    {
        return Tables.FirstOrDefault(Table => Same(Table.Name, Name))
            ?? throw new FormatException($"Unknown {Kind} table '{Name}'.");
    }

    /// <summary>Splits metadata parameters without requiring a specific whitespace character.</summary>
    static string[] SplitOptions(string Value)
    {
        return Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
    }

    /// <summary>Validates an identifier or qualified C# type name before emitting it in typeof.</summary>
    static string TypeName(string Name)
    {
        if (!Regex.IsMatch(Name, @"\A(?:global::)?@?[A-Za-z_][A-Za-z0-9_]*(\.@?[A-Za-z_][A-Za-z0-9_]*)*\z"))
        {
            throw new FormatException($"Invalid C# type name '{Name}'.");
        }

        return Name;
    }
}
