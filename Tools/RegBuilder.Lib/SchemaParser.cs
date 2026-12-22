using System.Text.RegularExpressions;

namespace RegBuilder.Lib;

/// <summary>
/// Reads CREATE TABLE statements and resolves RegBuilder table identities and master links.
/// </summary>
static public class SchemaParser
{
    static readonly Regex TokenPattern = new(
        @"(?<block>/\*.*?\*/)|(?<line>--[^\r\n]*)|(?<quoted>'(?:''|[^'])*'|""(?:""""|[^""])*""|\[(?:\]\]|[^\]])*\]|`(?:``|[^`])*`)|(?<name>\{TableName\}|[A-Za-z_][A-Za-z0-9_]*)|(?<number>[+-]?(?:[0-9]+(?:\.[0-9]+)?|\.[0-9]+))|(?<space>[\s\uFEFF]+)|.",
        RegexOptions.Singleline | RegexOptions.IgnoreCase);

    /// <summary>
    /// Parses table declarations in source order and validates reference and master relationships.
    /// </summary>
    static public IReadOnlyList<SchemaTable> Parse(string Sql)
    {
        return Parse(Sql, []);
    }

    /// <summary>Resolves tables across the primary schema and external reference schemas.</summary>
    static internal IReadOnlyList<SchemaTable> Parse(string Sql, IEnumerable<string> ReferenceSchemas)
    {
        List<SchemaTable> Tables = [];
        ReadTables(Sql, false, Tables);
        int PrimaryTableCount = Tables.Count;
        foreach (string ReferenceSql in ReferenceSchemas)
        {
            ReadTables(ReferenceSql, true, Tables);
        }

        ValidateTables(Tables, PrimaryTableCount);
        return Tables.AsReadOnly();
    }

    /// <summary>Reads declarations from one schema before resolving cross-file references.</summary>
    static void ReadTables(string Sql, bool External, List<SchemaTable> Tables)
    {
        ArgumentNullException.ThrowIfNull(Sql);
        Match[] Tokens = TokenPattern.Matches(Sql).Cast<Match>()
            .Where(Token => !Token.Groups["space"].Success).ToArray();
        string Header = null;
        int Index = 0;
        while (Index < Tokens.Length)
        {
            Match Token = Tokens[Index];
            if (Token.Groups["block"].Success)
            {
                Header = Token.Value[2..^2];
                Index++;
                continue;
            }

            if (Token.Groups["line"].Success || Token.Value == ";")
            {
                Index++;
                continue;
            }

            Tables.Add(ParseTable(Sql, Tokens, ref Index, Header, External));
            Header = null;
        }

    }

    /// <summary>
    /// Reads one CREATE TABLE statement and its adjacent metadata.
    /// </summary>
    static SchemaTable ParseTable(string Sql, Match[] Tokens, ref int Index, string Header, bool External)
    {
        int Start = Tokens[Index].Index;
        if (Index + 3 >= Tokens.Length || !Is(Tokens[Index].Value, "CREATE")
            || !Is(Tokens[Index + 1].Value, "TABLE") || Tokens[Index + 3].Value != "(")
        {
            throw new FormatException($"Expected CREATE TABLE at line {GetLine(Sql, Start)}.");
        }

        string SqlName = ReadIdentifier(Tokens[Index + 2]);
        string HeaderName = null;
        bool IsReference = false;
        bool IsReadOnly = false;
        bool? IsLookup = null;
        List<string> Modules = [];
        List<SchemaModule> ModuleDefinitions = [];
        string FieldGroups = null;
        foreach (string Text in (Header ?? string.Empty).Split('\n'))
        {
            string Line = Text.Trim();
            if (Line.StartsWith("Table:", StringComparison.OrdinalIgnoreCase))
            {
                if (HeaderName != null)
                {
                    throw new FormatException($"Duplicate Table metadata at line {GetLine(Sql, Start)}.");
                }

                HeaderName = Line["Table:".Length..].Trim();
            }
            else if (Line.StartsWith("Module:", StringComparison.OrdinalIgnoreCase))
            {
                string Value = Line["Module:".Length..].Trim();
                string[] Parts = Value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                if (Parts.Length is 0 or > 2)
                {
                    throw new FormatException($"Invalid Module metadata at line {GetLine(Sql, Start)}.");
                }

                Modules.Add(Parts[0]);
                ModuleDefinitions.Add(new SchemaModule(Parts.Length == 2 ? Parts[1] : null));
            }
            else if (Line.StartsWith("Code:", StringComparison.OrdinalIgnoreCase))
            {
                if (ModuleDefinitions.Count == 0 || ModuleDefinitions[^1].Code != null)
                {
                    throw new FormatException($"Code metadata requires a module without a previous Code declaration at line {GetLine(Sql, Start)}.");
                }

                ModuleDefinitions[^1].Code = Line["Code:".Length..].Trim();
            }
            else if (Line.StartsWith("FieldGroups:", StringComparison.OrdinalIgnoreCase))
            {
                FieldGroups = Line["FieldGroups:".Length..].Trim();
            }
            else if (Is(Line, "IsLookup") || Line.StartsWith("IsLookup:", StringComparison.OrdinalIgnoreCase))
            {
                if (IsLookup.HasValue)
                {
                    throw new FormatException($"Duplicate IsLookup metadata at line {GetLine(Sql, Start)}.");
                }

                if (Is(Line, "IsLookup"))
                {
                    IsLookup = true;
                }
                else if (bool.TryParse(Line["IsLookup:".Length..].Trim(), out bool Value))
                {
                    IsLookup = Value;
                }
                else
                {
                    throw new FormatException($"IsLookup requires true or false at line {GetLine(Sql, Start)}.");
                }
            }
            else if (ModuleDefinitions.Count == 0 && (Line.StartsWith("WebForm:", StringComparison.OrdinalIgnoreCase)
                || Line.StartsWith("WebItemPage:", StringComparison.OrdinalIgnoreCase)))
            {
                throw new FormatException($"Web form metadata requires a preceding Module declaration at line {GetLine(Sql, Start)}.");
            }
            else if (ModuleDefinitions.Count == 0 && Line.StartsWith("RequireRowVersionOnDelete:", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException($"RequireRowVersionOnDelete requires a preceding Module declaration at line {GetLine(Sql, Start)}.");
            }
            else if (ModuleDefinitions.Count == 0 && Line.StartsWith("RowVersionFieldName:", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException($"RowVersionFieldName requires a preceding Module declaration at line {GetLine(Sql, Start)}.");
            }
            else if (ModuleDefinitions.Count > 0)
            {
                ModuleDefinitions[^1].ReadOption(Line);
            }

            if (Is(Line, "Reference"))
            {
                IsReference = true;
            }
            else if (Is(Line, "IsReadOnly"))
            {
                IsReadOnly = true;
            }
        }

        bool IsPlaceholder = Is(SqlName, "{TableName}");
        string Name = IsPlaceholder ? HeaderName : SqlName;
        if (string.IsNullOrWhiteSpace(Name) || (HeaderName != null && !Is(Name, HeaderName)))
        {
            throw new FormatException($"Missing or inconsistent table name at line {GetLine(Sql, Start)}.");
        }

        List<NumberSeries> Series = [];
        for (int ModuleIndex = 0; ModuleIndex < Modules.Count; ModuleIndex++)
        {
            if (Is(Modules[ModuleIndex], "Default"))
            {
                Modules[ModuleIndex] = Name;
            }

            SchemaModule Module = ModuleDefinitions[ModuleIndex];
            Module.Name = Modules[ModuleIndex];
            if (Module.Code != null)
            {
                NumberSeries.Add(Series, Module.Name, Module.Code);
                Module.CodeProvider = Series[^1].Name;
            }
        }

        Index += 4;
        List<string> FieldCodes = [];
        List<SchemaColumn> Columns = [];
        (string Master, string MasterField, bool IsOneToOne, IReadOnlyList<string> References) =
            ParseBody(Name, Tokens, ref Index, FieldCodes, Columns);
        if (!IsReference && (Modules.Count == 0 || ModuleDefinitions.Any(Module => Module.Code == null)))
        {
            foreach (string Code in FieldCodes)
            {
                NumberSeries.Add(Series, Name, Code);
            }

            if (FieldCodes.Count > 0)
            {
                foreach (SchemaModule Module in ModuleDefinitions.Where(Module => Module.Code == null))
                {
                    Module.CodeProvider = Series[^1].Name;
                }
            }
        }
        int End = Tokens[Index - 1].Index + Tokens[Index - 1].Length;
        if (Index < Tokens.Length && Tokens[Index].Value == ";")
        {
            End = Tokens[Index].Index + Tokens[Index].Length;
            Index++;
        }

        if (IsReference && (Modules.Count != 0 || Master != null))
        {
            throw new FormatException($"Reference table '{Name}' cannot declare a module or master.");
        }

        return new SchemaTable(Name, Sql[Start..End], IsReference || External, Modules.AsReadOnly(), Master, References, Series.AsReadOnly(), Columns.AsReadOnly(),
            ModuleDefinitions.AsReadOnly(), FieldGroups, MasterField, IsOneToOne, IsLookup, IsReadOnly);
    }

    /// <summary>
    /// Walks the table body, preserving comments next to their owning column.
    /// </summary>
    static (string Master, string MasterField, bool IsOneToOne, IReadOnlyList<string> References) ParseBody(string TableName, Match[] Tokens, ref int Index,
        List<string> FieldCodes, List<SchemaColumn> Columns)
    {
        List<Match> Entry = [];
        Dictionary<string, (string Table, string Key)> ForeignKeys = new(StringComparer.OrdinalIgnoreCase);
        List<string> References = [];
        int Depth = 1;
        SchemaColumn PreviousField = null;
        string MasterField = null;
        bool IsOneToOne = false;
        while (Index < Tokens.Length)
        {
            Match Token = Tokens[Index++];
            if (Token.Groups["line"].Success || Token.Groups["block"].Success)
            {
                if (Depth == 1 && Token.Groups["line"].Success)
                {
                    SchemaColumn Field = Entry.Count > 0 ? GetOrAddColumn(Entry, Columns) : PreviousField;
                    string Metadata = Token.Value[2..].Split("--", 2, StringSplitOptions.None)[0];
                    foreach (string Text in Metadata.Split(';'))
                    {
                        string Item = Text.Trim();
                        if (Item.Length > 0)
                        {
                            Field?.Metadata.Add(Item);
                        }
                        if (Is(Item, "Master") || Is(Item, "Master OneToOne"))
                        {
                            if (Field == null || MasterField != null)
                            {
                                throw new FormatException($"Invalid Master metadata in '{TableName}'.");
                            }

                            MasterField = Field.Name;
                            IsOneToOne = Is(Item, "Master OneToOne");
                        }
                        else if (Field != null && (Is(Item, "Code") || Item.StartsWith("Code ", StringComparison.OrdinalIgnoreCase)))
                        {
                            FieldCodes.Add(Item["Code".Length..].Trim());
                        }
                        else if (Is(Item, "Snapshot") || Item.StartsWith("Snapshot ", StringComparison.OrdinalIgnoreCase))
                        {
                            string Snapshot = Item["Snapshot".Length..].Trim();
                            string[] Parts = Snapshot.Split('.');
                            if (Field == null || Field.SnapshotOf != null || Parts.Length != 2
                                || Parts.Any(string.IsNullOrWhiteSpace))
                            {
                                throw new FormatException($"Invalid Snapshot metadata in '{TableName}'. Expected Snapshot Table.Field.");
                            }

                            Field.SnapshotOf = Snapshot;
                        }
                    }
                }

                continue;
            }

            if (Token.Value == "(")
            {
                Depth++;
            }
            else if (Token.Value == ")")
            {
                Depth--;
            }

            if (Depth == 0 || (Depth == 1 && Token.Value == ","))
            {
                PreviousField = GetOrAddColumn(Entry, Columns);
                if (PreviousField != null)
                {
                    ReadColumnDefinition(Entry, PreviousField);
                }

                ReadForeignKey(Entry, PreviousField?.Name, TableName, ForeignKeys, References);
                Entry.Clear();
                if (Depth == 0)
                {
                    foreach (SchemaColumn Column in Columns)
                    {
                        if (ForeignKeys.TryGetValue(Column.Name, out var ForeignKey))
                        {
                            Column.ForeignKey = ForeignKey;
                        }
                    }

                    if (MasterField == null)
                    {
                        return (null, null, false, References.AsReadOnly());
                    }

                    if (!ForeignKeys.TryGetValue(MasterField, out var Master))
                    {
                        throw new FormatException($"Master field '{TableName}.{MasterField}' must declare a single-column foreign key.");
                    }

                    return (Master.Table, MasterField, IsOneToOne, References.AsReadOnly());
                }
            }
            else
            {
                Entry.Add(Token);
            }
        }

        throw new FormatException($"Unterminated CREATE TABLE for '{TableName}'.");
    }

    /// <summary>
    /// Returns the column declared by an entry, ignoring table constraints.
    /// </summary>
    static string GetColumn(List<Match> Entry)
    {
        if (Entry.Count == 0 || new[] { "CONSTRAINT", "FOREIGN", "PRIMARY", "CHECK", "UNIQUE" }
            .Any(Keyword => Is(Keyword, Entry[0].Value)))
        {
            return null;
        }

        return ReadIdentifier(Entry[0]);
    }

    /// <summary>
    /// Finds or adds the column of a table-body entry so its inline metadata can be retained.
    /// </summary>
    static SchemaColumn GetOrAddColumn(List<Match> Entry, List<SchemaColumn> Columns)
    {
        string Name = GetColumn(Entry);
        if (Name == null)
        {
            return null;
        }

        SchemaColumn Column = Columns.FirstOrDefault(Item => Is(Item.Name, Name));
        if (Column == null)
        {
            Column = new SchemaColumn(Name);
            Columns.Add(Column);
        }

        return Column;
    }

    /// <summary>
    /// Recognizes the literal constraint or an exact placeholder outside quoted values.
    /// </summary>
    static bool HasInlinePrimaryKey(List<Match> Entry, int TypeEnd)
    {
        for (int Index = TypeEnd; Index + 1 < Entry.Count; Index++)
        {
            Match First = Entry[Index];
            Match Second = Entry[Index + 1];
            if (Is(First.Value, "PRIMARY") && Is(Second.Value, "KEY"))
            {
                return true;
            }
            if (First.Value == "@" && First.Index + 1 == Second.Index
                && "@" + Second.Value == Tripous.Data.SqlTypeTokens.CPRIMARY_KEY)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Reads the type, nullability and simple default for a completed column declaration.
    /// </summary>
    static void ReadColumnDefinition(List<Match> Entry, SchemaColumn Column)
    {
        if (Column.TypeSql != null)
        {
            throw new FormatException($"Duplicate column '{Column.Name}'.");
        }

        int TypeEnd = Entry.Count > 1 && Entry[1].Value == "@" ? 3 : 2;
        if (Entry.Count >= TypeEnd && Entry.Count > TypeEnd && Entry[TypeEnd].Value == "(")
        {
            int Close = Entry.FindIndex(TypeEnd + 1, Token => Token.Value == ")");
            TypeEnd = Close < 0 ? Entry.Count : Close + 1;
        }

        Column.TypeSql = string.Concat(Entry.Skip(1).Take(TypeEnd - 1).Select(Token => Token.Value));
        string[] Tail = Entry.Skip(TypeEnd).Select(Token => Token.Value.ToUpperInvariant()).ToArray();
        Column.IsPrimaryKey = HasInlinePrimaryKey(Entry, TypeEnd);
        string Constraints = string.Join(" ", Tail);
        Column.IsNullable = !Column.IsPrimaryKey && !Constraints.Contains("NOT NULL", StringComparison.Ordinal)
            && !Tail.Contains("NOT_NULL", StringComparer.Ordinal);
        int Default = Array.IndexOf(Tail, "DEFAULT");
        if (Default >= 0 && TypeEnd + Default + 1 < Entry.Count)
        {
            string Value = Entry[TypeEnd + Default + 1].Value;
            if (Value.StartsWith('\'') && Value.EndsWith('\''))
            {
                Column.DefaultValue = Value[1..^1].Replace("''", "'", StringComparison.Ordinal);
            }
            else if (decimal.TryParse(Value, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out _))
            {
                Column.DefaultValue = Value;
            }
        }
    }

    /// <summary>
    /// Records the targets of single-column table and inline foreign-key declarations.
    /// </summary>
    static void ReadForeignKey(List<Match> Entry, string Column, string TableName,
        Dictionary<string, (string Table, string Key)> ForeignKeys, List<string> References)
    {
        int Reference = Entry.FindIndex(Token => Is(Token.Value, "REFERENCES"));
        if (Reference < 0 || Reference + 1 >= Entry.Count)
        {
            return;
        }

        string Target = ReadIdentifier(Entry[Reference + 1]);
        if (Is(Target, "{TableName}"))
        {
            Target = TableName;
        }

        if (!References.Contains(Target, StringComparer.OrdinalIgnoreCase))
        {
            References.Add(Target);
        }

        if (Column == null)
        {
            int Foreign = Entry.FindIndex(Token => Is(Token.Value, "FOREIGN"));
            if (Foreign < 0 || Reference != Foreign + 5 || !Is(Entry[Foreign + 1].Value, "KEY")
                || Entry[Foreign + 2].Value != "(" || Entry[Foreign + 4].Value != ")")
            {
                return;
            }

            Column = ReadIdentifier(Entry[Foreign + 3]);
        }

        if (Reference + 4 < Entry.Count && Entry[Reference + 2].Value == "(" && Entry[Reference + 4].Value == ")")
        {
            ForeignKeys[Column] = (Target, ReadIdentifier(Entry[Reference + 3]));
        }
    }

    /// <summary>
    /// Checks table name uniqueness and that declared master chains are resolvable.
    /// </summary>
    static void ValidateTables(List<SchemaTable> Tables, int PrimaryTableCount)
    {
        Dictionary<string, SchemaTable> ByName = new(StringComparer.OrdinalIgnoreCase);
        foreach (SchemaTable Table in Tables)
        {
            if (!ByName.TryAdd(Table.Name, Table))
            {
                throw new FormatException($"Duplicate table '{Table.Name}'.");
            }
        }

        foreach (SchemaTable Table in Tables.Take(PrimaryTableCount))
        {
            foreach (string Target in Table.ReferencedTables)
            {
                if (!ByName.ContainsKey(Target))
                {
                    throw new FormatException($"Unknown foreign-key target '{Target}' in table '{Table.Name}'.");
                }
            }

            foreach (SchemaColumn Column in Table.Columns.Where(Column => Column.SnapshotOf != null))
            {
                string[] Source = Column.SnapshotOf.Split('.');
                if (!Table.ReferencedTables.Contains(Source[0], StringComparer.OrdinalIgnoreCase)
                    || !ByName[Source[0]].Columns.Any(Field => Is(Field.Name, Source[1])))
                {
                    throw new FormatException($"Snapshot '{Table.Name}.{Column.Name}' must point to a field on a referenced table: '{Column.SnapshotOf}'.");
                }
            }

            HashSet<string> Chain = new(StringComparer.OrdinalIgnoreCase);
            SchemaTable Current = Table;
            while (Current.MasterTableName != null)
            {
                if (!Chain.Add(Current.Name))
                {
                    throw new FormatException($"A master cycle includes table '{Current.Name}'.");
                }

                string Master = Current.MasterTableName;
                if (!ByName.TryGetValue(Master, out Current) || Current.IsReference)
                {
                    throw new FormatException($"Master '{Master}' for '{Table.Name}' must be an application table.");
                }
            }
        }
    }

    /// <summary>
    /// Reads a plain or SQL-quoted identifier.
    /// </summary>
    static string ReadIdentifier(Match Token)
    {
        if (Token.Groups["name"].Success)
        {
            return Token.Value;
        }

        if (Token.Groups["quoted"].Success && Token.Value[0] != '\'')
        {
            char End = Token.Value[^1];
            return Token.Value[1..^1].Replace(new string(End, 2), End.ToString(), StringComparison.Ordinal);
        }

        throw new FormatException($"Expected an identifier, found '{Token.Value}'.");
    }

    /// <summary>
    /// Compares schema keywords and names without regard to case.
    /// </summary>
    static bool Is(string Left, string Right)
    {
        return string.Equals(Left, Right, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Returns the one-based source line for a character offset.
    /// </summary>
    static int GetLine(string Sql, int Offset)
    {
        return Sql.Take(Offset).Count(Character => Character == '\n') + 1;
    }
}
