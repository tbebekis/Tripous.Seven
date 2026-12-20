/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Data;

/// <summary>
/// Connection string adapter for Microsoft SQL Server databases.
/// </summary>
public class MsSqlConAdapter : DbConAdapter
{
    /// <summary>
    /// Defines the native keywords and additional input aliases for this driver.
    /// </summary>
    public MsSqlConAdapter() : base([
        new DbConPropDef { PropType = DbConPropType.Server, NativeKey = "Data Source", Label = "Server", IsRequired = true, Aliases = ["DataSource", "Address", "Addr", "Network Address"] },
        new DbConPropDef { PropType = DbConPropType.Port, Label = "Port", DefaultValue = "1433" },
        new DbConPropDef { PropType = DbConPropType.Database, NativeKey = "Initial Catalog", Label = "Database", IsRequired = true },
        new DbConPropDef { PropType = DbConPropType.UserId, NativeKey = "User Id", Label = "User Id", Aliases = ["UID", "User", "Username"] },
        new DbConPropDef { PropType = DbConPropType.Password, NativeKey = "Password", Label = "Password", Aliases = ["Pwd"] },
        new DbConPropDef { PropType = DbConPropType.IntegratedSecurity, NativeKey = "Integrated Security", Label = "Integrated Security", ValidValues = ["True", "False"], Aliases = ["Trusted_Connection"] },
        new DbConPropDef { PropType = DbConPropType.TrustServerCertificate, NativeKey = "TrustServerCertificate", Label = "Trust Server Certificate", ValidValues = ["True", "False"], Aliases = ["Trust Server Certificate"] }
    ])
    {
    }

    /// <summary>
    /// Reads the port from a SQL Server Data Source or Server value.
    /// </summary>
    protected override void ReadOption(List<DbConProp> Props, DbConPropType Type, string Key, string Value)
    {
        int Comma = Value.LastIndexOf(',');
        if (Type == DbConPropType.Server && Comma > 0 && Comma < Value.Length - 1
            && Value[(Comma + 1)..].All(char.IsAsciiDigit))
        {
            Merge(Props, DbConPropType.Port, Key, Value[(Comma + 1)..]);
            Value = Value[..Comma];
        }
        base.ReadOption(Props, Type, Key, Value);
    }

    /// <summary>
    /// Writes a single SQL Server endpoint, rejecting ambiguous port combinations.
    /// </summary>
    protected override string NativeValue(List<DbConProp> Props, DbConPropType Type)
    {
        string Value = base.NativeValue(Props, Type);
        if (Type == DbConPropType.Server && Props.Find(DbConPropType.Port) is DbConProp Port)
        {
            if (string.IsNullOrWhiteSpace(Value) || Value.Contains(',') || Value.StartsWith("np:", StringComparison.OrdinalIgnoreCase))
            {
                throw new FormatException("Cannot combine Port with a missing or opaque SQL Server Data Source.");
            }
            return Value + "," + Port.Value;
        }
        return Value;
    }

    /// <summary>
    /// Gets the database server type handled by this adapter.
    /// </summary>
    public override DbServerType ServerType
    {
        get
        {
            return DbServerType.MsSql;
        }
    }
}
