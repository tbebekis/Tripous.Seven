/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Data;

/// <summary>
/// Connection string adapter for Oracle databases.
/// </summary>
public class OracleConAdapter : DbConAdapter
{
    private static readonly System.Text.RegularExpressions.Regex EasyConnect = new(
        @"^(?://)?(?<host>\[[^\]]+\]|[\w.-]+)(?::(?<port>[0-9]+))?/(?<service>[\w.$-]+)\z");

    /// <summary>
    /// Defines the native keywords and additional input aliases for this driver.
    /// </summary>
    public OracleConAdapter() : base([
        new DbConPropDef { PropType = DbConPropType.Server, Label = "Server", Aliases = ["Host"] },
        new DbConPropDef { PropType = DbConPropType.Port, Label = "Port", DefaultValue = "1521" },
        new DbConPropDef { PropType = DbConPropType.Database, NativeKey = "Data Source", Label = "Service Name / Data Source", IsRequired = true, Aliases = ["DataSource"] },
        new DbConPropDef { PropType = DbConPropType.UserId, NativeKey = "User Id", Label = "User Id", IsRequired = true, Aliases = ["UID", "User", "Username"] },
        new DbConPropDef { PropType = DbConPropType.Password, NativeKey = "Password", Label = "Password", Aliases = ["Pwd"] },
        new DbConPropDef { PropType = DbConPropType.IntegratedSecurity, NativeKey = "Integrated Security", Label = "Integrated Security", ValidValues = ["True", "False"], Aliases = ["Trusted_Connection"] }
    ])
    {
    }

    /// <summary>
    /// Splits simple Easy Connect endpoints. Retains aliases and complex descriptors unchanged.
    /// </summary>
    protected override void ReadOption(List<DbConProp> Props, DbConPropType Type, string Key, string Value)
    {
        if (Type != DbConPropType.Database)
        {
            base.ReadOption(Props, Type, Key, Value);
            return;
        }
        bool Opaque = !Key.Equals("Database", StringComparison.OrdinalIgnoreCase);
        if (Opaque)
        {
            var Match = EasyConnect.Match(Value);
            if (Match.Success)
            {
                Merge(Props, DbConPropType.Server, Key, Match.Groups["host"].Value);
                if (Match.Groups["port"].Success)
                {
                    Merge(Props, DbConPropType.Port, Key, Match.Groups["port"].Value);
                }
                Value = Match.Groups["service"].Value;
                Key = "Database";
                Opaque = false;
            }
        }
        if (Props.Find(Type) is DbConProp Existing && IsOpaque(Existing) != Opaque)
        {
            throw new FormatException("Cannot verify Database against an opaque Oracle Data Source.");
        }
        base.ReadOption(Props, Type, Key, Value);
    }

    /// <summary>
    /// Identifies a native source which could not be decomposed.
    /// </summary>
    private static bool IsOpaque(DbConProp Prop)
    {
        return Prop?.Keyword != null && !Prop.Keyword.Equals("Database", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Combines the server, port and service name into one Oracle Data Source.
    /// </summary>
    protected override string NativeValue(List<DbConProp> Props, DbConPropType Type)
    {
        if (Type != DbConPropType.Database)
        {
            return base.NativeValue(Props, Type);
        }
        DbConProp Service = Props.Find(Type);
        string Server = Props.Find(DbConPropType.Server)?.Value;
        string Port = Props.Find(DbConPropType.Port)?.Value;
        if (Server == null && Port == null)
        {
            return Service?.Value;
        }
        if (IsOpaque(Service) || Service?.Value.StartsWith('(') == true)
        {
            throw new FormatException("Cannot verify Server or Port against an opaque Oracle Data Source.");
        }
        if (string.IsNullOrWhiteSpace(Server) || string.IsNullOrWhiteSpace(Service?.Value))
        {
            throw new FormatException("Oracle needs both Server and Database to compose a Data Source.");
        }
        string Endpoint = Port == null ? Server : Server + ":" + Port;
        return "//" + Endpoint + "/" + Service.Value;
    }

    /// <summary>
    /// Accepts a host and service or a complete Oracle Data Source in Server.
    /// </summary>
    protected override List<DbConProp> CreateProperties(string Server, string Database, string UserName, string Password)
    {
        if (string.IsNullOrWhiteSpace(Server))
        {
            return base.CreateProperties(null, Database, UserName, Password);
        }

        string Source = Server;
        if (!string.IsNullOrWhiteSpace(Database))
        {
            Source = Server + "/" + Database;
            if (!EasyConnect.IsMatch(Source))
            {
                return base.CreateProperties(Server, Database, UserName, Password);
            }
        }
        List<DbConProp> Props = base.CreateProperties(null, Source, UserName, Password);
        Props.Get(DbConPropType.Database).Keyword = "Data Source";
        return Props;
    }

    /// <summary>
    /// Keeps opaque aliases and descriptors distinct from service names on the next parse.
    /// </summary>
    protected override string OutputKey(DbConProp Prop)
    {
        if (Prop.PropType == DbConPropType.Database && IsOpaque(Prop))
        {
            return "Data Source";
        }
        return base.OutputKey(Prop);
    }

    /// <summary>
    /// Gets the database server type handled by this adapter.
    /// </summary>
    public override DbServerType ServerType
    {
        get
        {
            return DbServerType.Oracle;
        }
    }
}
