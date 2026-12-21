/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Data;

/// <summary>
/// Base class for connection string adapters.
/// </summary>
public abstract class DbConAdapter
{
    private readonly DbConPropDef[] fDefinitions;
    private readonly Dictionary<string, DbConPropType> fKeys = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Captures the definitions and validates the keyword map once per adapter.
    /// </summary>
    protected DbConAdapter(DbConPropDef[] Definitions)
    {
        fDefinitions = Definitions.Select(Item => Item.Copy()).ToArray();
        foreach (DbConPropDef Def in fDefinitions)
        {
            Register(Def.PropType.ToString(), Def.PropType);
            Register(Def.NativeKey, Def.PropType);
            foreach (string Alias in Def.Aliases)
            {
                Register(Alias, Def.PropType);
            }
        }
    }

    /// <summary>
    /// Allows multiple spellings only when their ownership is unambiguous.
    /// </summary>
    private void Register(string Key, DbConPropType Type)
    {
        if (string.IsNullOrWhiteSpace(Key))
        {
            return;
        }
        if (fKeys.TryGetValue(Key, out DbConPropType Existing) && Existing != Type)
        {
            throw new InvalidOperationException($"{GetType().Name} assigns '{Key}' to both {Existing} and {Type}.");
        }
        fKeys[Key] = Type;
    }

    /// <summary>
    /// Finds the end of one value, skipping delimiters inside quotes and doubled quotes.
    /// </summary>
    private static int ValueEnd(string Text, int Index)
    {
        while (Index < Text.Length && char.IsWhiteSpace(Text[Index]))
        {
            Index++;
        }
        if (Index < Text.Length && Text[Index] is '"' or '\'')
        {
            char Quote = Text[Index++];
            while (Index < Text.Length)
            {
                if (Text[Index++] != Quote)
                {
                    continue;
                }
                if (Index < Text.Length && Text[Index] == Quote)
                {
                    Index++;
                    continue;
                }
                return Index;
            }
            throw new FormatException("Unterminated quoted connection option.");
        }
        int End = Text.IndexOf(';', Index);
        return End < 0 ? Text.Length : End;
    }

    /// <summary>
    /// Decodes one option at a time so the framework builder cannot overwrite duplicates.
    /// Retains the original keyword spelling and explicit empty values.
    /// </summary>
    private static IEnumerable<KeyValuePair<string, string>> ReadPairs(string Text)
    {
        int Index = 0;
        DbConnectionStringBuilder Builder = new();
        while (Index < Text.Length)
        {
            if (Text[Index] == ';' || char.IsWhiteSpace(Text[Index]))
            {
                Index++;
                continue;
            }
            int Start = Index;
            while (Index < Text.Length && Text[Index] != ';')
            {
                if (Text[Index] == '=')
                {
                    if (Index + 1 == Text.Length || Text[Index + 1] != '=')
                    {
                        break;
                    }
                    Index++;
                }
                Index++;
            }
            if (Index == Text.Length || Text[Index] != '=' || Start == Index)
            {
                throw new FormatException("Expected a connection keyword and value.");
            }
            string Key = Text[Start..Index].TrimEnd().Replace("==", "=");
            int End = ValueEnd(Text, Index + 1);
            Index = End;
            while (Index < Text.Length && char.IsWhiteSpace(Text[Index]))
            {
                Index++;
            }
            if (Index < Text.Length && Text[Index] != ';')
            {
                throw new FormatException("Expected a delimiter after a quoted connection option.");
            }
            try
            {
                Builder.ConnectionString = Text[Start..End];
            }
            catch (ArgumentException)
            {
                throw new FormatException("Invalid connection option syntax.");
            }
            Builder.TryGetValue(Key, out object Value);
            yield return new KeyValuePair<string, string>(Key, (string)Value ?? "");
        }
    }

    /// <summary>
    /// Merges identical options without disclosing conflicting values.
    /// </summary>
    protected static void Merge(List<DbConProp> Props, DbConPropType Type, string Key, string Value)
    {
        DbConProp Existing = Props.FirstOrDefault(Item => Item.PropType == Type
            && (Type != DbConPropType.Other || string.Equals(Item.Keyword, Key, StringComparison.OrdinalIgnoreCase)));
        if (Existing == null)
        {
            Props.Add(new DbConProp { PropType = Type, Keyword = Key, Value = Value });
        }
        else if (Existing.Value != Value)
        {
            throw new FormatException($"Conflicting connection options '{Existing.Keyword}' and '{Key}' ({Type}).");
        }
    }

    /// <summary>
    /// Expands a recognized option into its logical components.
    /// </summary>
    protected virtual void ReadOption(List<DbConProp> Props, DbConPropType Type, string Key, string Value)
    {
        Merge(Props, Type, Key, Value);
    }

    /// <summary>
    /// Returns the output value for a native keyword, including composite values.
    /// </summary>
    protected virtual string NativeValue(List<DbConProp> Props, DbConPropType Type)
    {
        return Props.Find(Type)?.Value;
    }

    /// <summary>
    /// Reads standard and driver keywords in input order without applying editor defaults.
    /// </summary>
    public List<DbConProp> Parse(string ConnectionString)
    {
        ArgumentNullException.ThrowIfNull(ConnectionString);
        List<DbConProp> Result = [];
        foreach ((string Key, string Value) in ReadPairs(ConnectionString))
        {
            DbConPropType Type = fKeys.GetValueOrDefault(Key, DbConPropType.Other);
            ReadOption(Result, Type, Key, Value);
        }
        return Result;
    }

    /// <summary>
    /// Quotes values using the Tripous text format shared with Java.
    /// </summary>
    private static string EncodeValue(string Value)
    {
        if (Value.Contains('\0'))
        {
            throw new FormatException("Invalid connection option syntax.");
        }
        if (Value.Any(Ch => Ch is ';' or '=' or '"' or '\'' || char.IsControl(Ch) || char.IsWhiteSpace(Ch)))
        {
            return "\"" + Value.Replace("\"", "\"\"") + "\"";
        }
        return Value;
    }

    /// <summary>
    /// Builds the logical options for a new connection without applying editor defaults.
    /// </summary>
    protected virtual List<DbConProp> CreateProperties(string Server, string Database, string UserName, string Password)
    {
        return
        [
            new DbConProp { PropType = DbConPropType.Server, Value = Server },
            new DbConProp { PropType = DbConPropType.Database, Value = Database },
            new DbConProp { PropType = DbConPropType.UserId, Value = UserName },
            new DbConProp { PropType = DbConPropType.Password, Value = Password }
        ];
    }

    /// <summary>
    /// Returns the standard option name or validates the original keyword for a driver option.
    /// </summary>
    protected virtual string OutputKey(DbConProp Prop)
    {
        if (Prop.PropType != DbConPropType.Other)
        {
            return Prop.PropType.ToString();
        }

        string Key = Prop.Keyword;
        if (string.IsNullOrEmpty(Key) || char.IsWhiteSpace(Key[0]) || char.IsWhiteSpace(Key[^1])
            || Key.Contains(';') || Key.Any(char.IsControl))
        {
            throw new FormatException("Invalid additional connection keyword.");
        }
        return Key;
    }

    /// <summary>
    /// Writes ordered Tripous text without changing the source properties.
    /// Null values are omitted and explicit empty values are retained.
    /// </summary>
    public string ToConnectionString(List<DbConProp> Props)
    {
        ArgumentNullException.ThrowIfNull(Props);
        List<DbConProp> Options = [];
        foreach (DbConProp Prop in Props)
        {
            ArgumentNullException.ThrowIfNull(Prop);
            if (Prop.Value != null)
            {
                string Key = OutputKey(Prop);
                DbConPropType Type = fKeys.GetValueOrDefault(Key, DbConPropType.Other);
                ReadOption(Options, Type, Key, Prop.Value);
            }
        }

        StringBuilder Result = new();
        foreach (DbConProp Option in Options)
        {
            Result.Append(OutputKey(Option).Replace("=", "=="));
            Result.Append('=').Append(EncodeValue(Option.Value)).Append(';');
        }
        return Result.ToString();
    }

    /// <summary>
    /// Creates a Tripous connection string. SqlProvider.CreateConnectionString produces native text.
    /// </summary>
    public string CreateConnectionString(string Server, string Database, string UserName, string Password)
    {
        return ToConnectionString(CreateProperties(Server, Database, UserName, Password));
    }

    /// <summary>
    /// Emits driver keywords and quotes each value using ADO.NET syntax.
    /// </summary>
    public string Construct(List<DbConProp> Props)
    {
        ArgumentNullException.ThrowIfNull(Props);
        System.Text.StringBuilder Result = new();
        foreach (DbConPropDef Def in fDefinitions)
        {
            if (!string.IsNullOrEmpty(Def.NativeKey))
            {
                string Value = NativeValue(Props, Def.PropType);
                if (Value != null)
                {
                    DbConnectionStringBuilder.AppendKeyValuePair(Result, Def.NativeKey, Value);
                }
            }
        }
        foreach (DbConProp Prop in Props.Where(Item => Item.PropType == DbConPropType.Other))
        {
            DbConnectionStringBuilder.AppendKeyValuePair(Result, Prop.Keyword, Prop.Value);
        }
        return Result.ToString();
    }

    /// <summary>
    /// Translates stored text without opening a connection or resolving runtime paths.
    /// </summary>
    public string ToNativeConnectionString(string ConnectionString)
    {
        return Construct(Parse(ConnectionString));
    }

    /// <summary>
    /// Reports whether a logical option is defined by this adapter.
    /// </summary>
    public bool IsValid(DbConPropType Type)
    {
        return fDefinitions.Any(Item => Item.PropType == Type);
    }

    /// <summary>
    /// Gets the database server type handled by this adapter.
    /// </summary>
    public abstract DbServerType ServerType { get; }

    /// <summary>
    /// Gets an isolated copy of the definitions for editors.
    /// </summary>
    public DbConPropDef[] PropDefs
    {
        get
        {
            return fDefinitions.Select(Item => Item.Copy()).ToArray();
        }
    }
}
