using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Tripous;
using Tripous.Data;

namespace RegBuilder.Lib;

static public partial class RegistrySourceGenerator
{
    /// <summary>
    /// Generates module registrations, their item trees and declared list filters.
    /// </summary>
    static public string GenerateModules(string Sql, string NamespaceName, int VersionNumber)
    {
        return GenerateModules(SchemaParser.Parse(Sql), NamespaceName, VersionNumber);
    }

    /// <summary>Generates source from the resolved schema tables.</summary>
    static internal string GenerateModules(IReadOnlyList<SchemaTable> ParsedTables, string NamespaceName, int VersionNumber)
    {
        SchemaSourceGenerator.ValidateTarget(NamespaceName, VersionNumber);
        IReadOnlyList<SchemaTable> Tables = ParsedTables;
        StringBuilder Source = BeginRegistration(NamespaceName, VersionNumber, "Modules", "application modules");
        foreach (SchemaTable Table in Tables.Where(Table => !Table.IsReference))
        {
            foreach (SchemaModule Module in Table.ModuleDefinitions)
            {
                AppendModule(Source, Table, Module, Tables);
            }
        }

        return EndRegistration(Source);
    }

    /// <summary>
    /// Registers the module and its root table and appends the filters in the declared order.
    /// </summary>
    static void AppendModule(StringBuilder Source, SchemaTable Table, SchemaModule Module, IReadOnlyList<SchemaTable> Tables)
    {
        List<(string Alias, SchemaColumn Field, SchemaTable Target, string Key, SchemaColumn[] Display)> Joins =
            GetJoins(Table, Tables);
        Dictionary<string, SchemaColumn> ListFields = Table.Columns.ToDictionary(Column => Column.Name, StringComparer.OrdinalIgnoreCase);
        StringBuilder Sql = new($"select {SqlName(Table.Name)}.*");
        foreach (var Join in Joins)
        {
            foreach (SchemaColumn Column in Join.Display)
            {
                string Name = Join.Alias + "__" + Column.Name;
                Sql.AppendLine(",");
                Sql.Append($"    {SqlName(Join.Alias)}.{SqlName(Column.Name)} as {SqlName(Name)}");
                ListFields.Add(Name, Column);
            }
        }

        List<string> JoinsSql = Joins.Select(Join =>
            $"left join {SqlName(Join.Target.Name)} {SqlName(Join.Alias)} on {SqlName(Join.Alias)}.{SqlName(Join.Key)} = {SqlName(Table.Name)}.{SqlName(Join.Field.Name)}").ToList();
        foreach (SchemaColumn Column in Table.Columns.Where(Column => MetadataValue(Column, "Enum") != null))
        {
            string Name = EnumName(Column);
            if (ListFields.TryAdd(Name, Column))
            {
                Sql.AppendLine(",");
                Sql.Append($"    {SqlName(Table.Name)}.{SqlName(Column.Name)} as {SqlName(Name)}");
            }
        }

        Sql.AppendLine();
        Sql.Append($"from {SqlName(Table.Name)}");
        foreach (string JoinSql in JoinsSql)
        {
            Sql.AppendLine();
            Sql.Append(JoinSql);
        }
        if (!string.IsNullOrWhiteSpace(Module.ListWhere))
        {
            Sql.AppendLine();
            Sql.Append($"where {Module.ListWhere}");
        }

        Source.AppendLine("        {");
        Source.AppendLine($"            ModuleDef Module = DataRegistry.AddModule({Literal(Module.Name)},");
        Source.AppendLine($"                ClassName: {Literal(Module.ClassName)}, ListSelectSql: {Literal(Sql.ToString())}, SecurityLevel: (UserLevel){(int)Module.SecurityLevel});");
        if (Module.Group != null)
        {
            Source.AppendLine($"            Module.Group = {Literal(Module.Group)};");
        }
        if (Module.CodeProvider != null)
        {
            Source.AppendLine($"            Module.CodeProvider = {Literal(Module.CodeProvider)};");
        }

        if (Module.RequireRowVersionOnDelete == true)
        {
            if (Module.RowVersionFieldName == null)
            {
                throw new FormatException($"RequireRowVersionOnDelete requires RowVersionFieldName for module '{Module.Name}'.");
            }
            Source.AppendLine("            Module.RequireRowVersionOnDelete = true;");
        }
        if (Module.RowVersionFieldName != null)
        {
            SchemaColumn Column = Table.Columns.FirstOrDefault(Column => Same(Column.Name, Module.RowVersionFieldName))
                ?? throw new FormatException($"Row version field '{Module.RowVersionFieldName}' was not found on top table '{Table.Name}' for module '{Module.Name}'.");
            Source.AppendLine($"            Module.RowVersionFieldName = {Literal(Column.Name)};");
        }

        Source.AppendLine("            TableDef Table = Module.Table;");
        int Index = 0;
        AppendTable(Source, Table, Tables, "Table", ref Index);
        foreach ((string Name, SchemaColumn Column) in ListFields)
        {
            if (ListFieldType(Column) == DataFieldType.Boolean)
            {
                Source.AppendLine($"            Module.SelectList[0].ColumnTypes[{Literal(Name)}] = DataColumnType.Boolean;");
            }
        }

        foreach (var Join in Joins)
        {
            string RoleTitle = MetadataValue(Join.Field, "TitleKey");
            if (string.IsNullOrWhiteSpace(RoleTitle))
            {
                continue;
            }

            foreach (SchemaColumn Column in Join.Display.Where(Column => !Same(Column.Name, Join.Key)))
            {
                string Name = Join.Alias + "__" + Column.Name;
                string FieldTitle = MetadataValue(Column, "TitleKey") ?? string.Join(" ", Column.Name.SplitToWordList());
                Source.AppendLine($"            Module.SelectList[0].DisplayLabels[{Literal(Name)}] = {Literal($"{RoleTitle} {FieldTitle}")};");
            }
        }
        foreach (string Filter in Module.FilterFields)
        {
            if (!ListFields.TryGetValue(Filter, out SchemaColumn Column))
            {
                throw new FormatException($"Unknown FilterFields name '{Filter}' on module '{Module.Name}'.");
            }

            Source.AppendLine($"            Module.SelectList[0].AddFilter({Literal(Filter)}, FilterDataType: DataFieldType.{ListFieldType(Column)});");
        }

        Source.AppendLine("        }");
        Source.AppendLine();
    }

    /// <summary>
    /// Recursively writes the item tree, including join descriptors for lookup and snapshot fields.
    /// </summary>
    static void AppendTable(StringBuilder Source, SchemaTable Table, IReadOnlyList<SchemaTable> Tables, string Variable, ref int Index)
    {
        SchemaColumn Key = Table.Columns.SingleOrDefault(Column => Column.IsPrimaryKey)
            ?? throw new FormatException($"Table '{Table.Name}' must declare an inline primary key for module generation.");
        Source.AppendLine($"            {Variable}.Name = {Literal(Table.Name)};");
        Source.AppendLine($"            {Variable}.KeyField = {Literal(Key.Name)};");
        if (Table.IsOneToOne)
        {
            Source.AppendLine($"            {Variable}.IsOneToOne = true;");
        }

        if (!string.IsNullOrEmpty(Table.FieldGroups))
        {
            string Groups = string.Join(", ", Table.FieldGroups.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(Literal));
            Source.AppendLine($"            {Variable}.FieldGroups.AddRange([{Groups}]);");
        }

        foreach (SchemaColumn Column in Table.Columns)
        {
            AppendField(Source, Variable, Column);
        }

        foreach (var Join in GetJoins(Table, Tables))
        {
            string JoinVariable = $"tblJoin{++Index}";
            Source.AppendLine($"            TableDef {JoinVariable} = {Variable}.AddJoin({Literal(Join.Field.Name)}, {Literal(Join.Target.Name)}, {Literal(Join.Alias)}, {Literal(Join.Key)});");
            foreach (SchemaColumn Column in Join.Display)
            {
                var (Type, Length, Decimals) = FieldType(Column);
                Source.AppendLine($"            {JoinVariable}.AddField({Literal(Column.Name)}, DataFieldType.{Type}, MaxLength: {Length}, Decimals: {Decimals});");
            }
        }

        foreach (SchemaTable Detail in Tables.Where(Child => !Child.IsReference && Same(Child.MasterTableName, Table.Name)))
        {
            string DetailVariable = $"tblDetail{++Index}";
            SchemaColumn MasterField = Detail.Columns.Single(Column => Same(Column.Name, Detail.MasterFieldName));
            Source.AppendLine($"            TableDef {DetailVariable} = {Variable}.AddDetail({Literal(Detail.Name)}, {Literal(MasterField.ForeignKey.Value.Key)}, {Literal(MasterField.Name)});");
            AppendTable(Source, Detail, Tables, DetailVariable, ref Index);
        }
    }

    /// <summary>
    /// Resolves integer columns marked Boolean for list display and filtering.
    /// </summary>
    static DataFieldType ListFieldType(SchemaColumn Column)
    {
        DataFieldType Type = FieldType(Column).Type;
        if (Type is DataFieldType.Integer or DataFieldType.Int64
            && (GetFieldFlags(Column, Type) & FieldFlags.Boolean) != 0)
        {
            return DataFieldType.Boolean;
        }
        return Type;
    }

    /// <summary>
    /// Combines the column metadata and flags implied by the SQL declaration.
    /// </summary>
    static FieldFlags GetFieldFlags(SchemaColumn Column, DataFieldType Type)
    {
        FieldFlags Flags = Column.IsNullable ? FieldFlags.None : FieldFlags.Required;
        if (Type == DataFieldType.Boolean)
        {
            Flags |= FieldFlags.Boolean;
        }
        foreach (string Metadata in Column.Metadata)
        {
            if (Same(Metadata, "Memo"))
            {
                Flags |= FieldFlags.Memo;
            }
            else if (Same(Metadata, "LargeMemo"))
            {
                Flags |= FieldFlags.LargeMemo;
            }
            else if (Metadata.StartsWith('[') && Metadata.EndsWith(']'))
            {
                foreach (string Name in Metadata[1..^1].Split(',', StringSplitOptions.TrimEntries))
                {
                    if (!Enum.TryParse(Name, ignoreCase: true, out FieldFlags Flag) || !Enum.IsDefined(Flag))
                    {
                        throw new FormatException($"Unknown field flag '{Name}' on '{Column.Name}'.");
                    }
                    Flags |= Flag;
                }
            }
        }

        return Flags;
    }

    /// <summary>
    /// Writes field type and flags together with the lookup, locator and snapshot metadata.
    /// </summary>
    static void AppendField(StringBuilder Source, string Variable, SchemaColumn Column)
    {
        var (Type, Length, Decimals) = FieldType(Column);
        if (Column.IsPrimaryKey)
        {
            Source.AppendLine($"            {Variable}.AddId({Literal(Column.Name)}, DataFieldType.{Type}, MaxLength: {Length}).SetNullable(false);");
            return;
        }

        FieldFlags Flags = GetFieldFlags(Column, Type);
        string Lookup = MetadataValue(Column, "Enum") != null ? EnumName(Column) : ReferenceName(Column, "Lookup");
        string Locator = ReferenceName(Column, "Locator");
        string FlagSource = "FieldFlags." + Flags.ToString().Replace(", ", " | FieldFlags.", StringComparison.Ordinal);
        Source.Append($"            {Variable}.AddField({Literal(Column.Name)}, DataFieldType.{Type}, MaxLength: {Length}, Flags: {FlagSource}, ");
        Source.Append($"Group: {Literal(MetadataValue(Column, "Group"))}, TitleKey: {Literal(MetadataValue(Column, "TitleKey"))}, Decimals: {Decimals}, ");
        Source.Append($"LookupSource: {Literal(Lookup)}, Locator: {Literal(Locator)}).SetNullable({(Column.IsNullable ? "true" : "false")})");
        if (Column.DefaultValue != null)
        {
            string Default = Column.DefaultValue;
            if (Type == DataFieldType.Boolean)
            {
                Default = Sys.ToBoolean(Default) ? "true" : "false";
            }
            else if ((Flags & FieldFlags.Boolean) != 0 && Type is DataFieldType.Integer or DataFieldType.Int64)
            {
                Default = Sys.ToBoolean(Default) ? "1" : "0";
            }
            Source.Append($".SetDefaultValue({Literal(Default)})");
        }
        if (Column.SnapshotOf != null)
        {
            Source.Append($".SetSnapshotOf({Literal(Column.SnapshotOf)})");
        }
        Source.AppendLine(";");
    }

    /// <summary>
    /// Builds the join descriptions and selects the display fields needed for snapshots and locators.
    /// </summary>
    static List<(string Alias, SchemaColumn Field, SchemaTable Target, string Key, SchemaColumn[] Display)> GetJoins(
        SchemaTable Table, IReadOnlyList<SchemaTable> Tables)
    {
        List<(string Alias, SchemaColumn Field, SchemaTable Target, string Key, SchemaColumn[] Display)> Joins = [];
        SchemaColumn[] ForeignFields = Table.Columns.Where(Column => Column.ForeignKey != null
            && !Same(Column.Name, Table.MasterFieldName)).ToArray();
        foreach (SchemaColumn Field in ForeignFields)
        {
            var (TargetName, Key) = Field.ForeignKey.Value;
            SchemaTable Target = Tables.Single(Item => Same(Item.Name, TargetName));
            string Alias = Same(TargetName, Table.Name) || ForeignFields.Count(Column => Same(Column.ForeignKey.Value.Table, TargetName)) > 1
                ? WithoutId(Field.Name) : Target.Name;
            SchemaColumn[] Display = Target.Columns.Where(Column =>
                Same(Column.Name, Key) || Column.Name is "Code" or "Name" or "UserName" or "FullName"
                || Table.Columns.Any(Item => Same(Item.SnapshotOf, $"{Target.Name}.{Column.Name}"))).ToArray();
            Joins.Add((Alias, Field, Target, Key, Display));
        }
        return Joins;
    }

    /// <summary>
    /// Maps the SQL types supported by module generation to the corresponding Seven field types.
    /// </summary>
    static (DataFieldType Type, int Length, int Decimals) FieldType(SchemaColumn Column)
    {
        string Type = Column.TypeSql.TrimStart('@').ToUpperInvariant();
        Match Match = Regex.Match(Type, @"\A([A-Z0-9_]+)(?:\(([0-9]+)(?:,([0-9]+))?\))?\z");
        int Size = Match.Groups[2].Success ? int.Parse(Match.Groups[2].Value, CultureInfo.InvariantCulture) : -1;
        int Scale = Match.Groups[3].Success ? int.Parse(Match.Groups[3].Value, CultureInfo.InvariantCulture) : -1;
        return Match.Groups[1].Value switch
        {
            "NVARCHAR" or "VARCHAR" or "CHAR" or "NCHAR" => (DataFieldType.String, Size, -1),
            "INT" or "INTEGER" or "SMALLINT" => (DataFieldType.Integer, -1, -1),
            "BIGINT" or "INT64" => (DataFieldType.Int64, -1, -1),
            "BOOL" or "BOOLEAN" => (DataFieldType.Boolean, -1, -1),
            "DATE" => (DataFieldType.Date, -1, -1),
            "DATE_TIME" or "DATETIME" or "TIMESTAMP" => (DataFieldType.DateTime, -1, -1),
            "DECIMAL" or "DECIMAL_" or "NUMERIC" => (DataFieldType.Decimal, -1, Scale),
            "FLOAT" or "DOUBLE" or "REAL" => (DataFieldType.Double, -1, Scale),
            "BLOB" => (DataFieldType.Blob, -1, -1),
            "BLOB_TEXT" or "NBLOB_TEXT" or "TEXT" => (DataFieldType.TextBlob, -1, -1),
            _ => throw new FormatException($"Unsupported SQL type '{Column.TypeSql}' on '{Column.Name}'.")
        };
    }

    /// <summary>Gets the metadata keyword's value, including an empty value for a bare keyword.</summary>
    static string MetadataValue(SchemaColumn Column, string Keyword)
    {
        string Entry = Column.Metadata.FirstOrDefault(Item => Same(Item, Keyword)
            || Item.StartsWith(Keyword + " ", StringComparison.OrdinalIgnoreCase));
        return Entry?[Keyword.Length..].Trim();
    }

    /// <summary>Resolves a lookup or locator name from its explicit name or foreign table.</summary>
    static string ReferenceName(SchemaColumn Column, string Keyword)
    {
        string Value = MetadataValue(Column, Keyword);
        if (Value == null)
        {
            return null;
        }
        return Value.Length > 0 ? SplitOptions(Value)[0] : Column.ForeignKey?.Table ?? WithoutId(Column.Name);
    }

    /// <summary>Resolves an enum name from its explicit name or column name.</summary>
    static string EnumName(SchemaColumn Column)
    {
        string Name = MetadataValue(Column, "Enum");
        return string.IsNullOrEmpty(Name) ? WithoutId(Column.Name) : Name;
    }

    /// <summary>Removes the conventional Id suffix from a field name.</summary>
    static string WithoutId(string Name)
    {
        return Name.Length > 2 && Name.EndsWith("Id", StringComparison.OrdinalIgnoreCase) ? Name[..^2] : Name;
    }

    /// <summary>Validates an identifier before emitting it into a generated SELECT.</summary>
    static string SqlName(string Name)
    {
        DataTableDef.ValidateIdentifier(Name);
        return Name;
    }

    /// <summary>Quotes text in a generated C# verbatim string literal.</summary>
    static string Literal(string Value)
    {
        return Value == null ? "null" : "@\"" + Value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }

    /// <summary>Compares schema identifiers without regard to case.</summary>
    static bool Same(string Left, string Right)
    {
        return string.Equals(Left, Right, StringComparison.OrdinalIgnoreCase);
    }
}
