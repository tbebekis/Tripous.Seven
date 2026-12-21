/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Data;

/// <summary>
/// Connection string adapter for MySQL databases.
/// </summary>
public class MySqlConAdapter : DbConAdapter
{
    /// <summary>
    /// Defines the native keywords and additional input aliases for this driver.
    /// </summary>
    public MySqlConAdapter() : base([
        new DbConPropDef { PropType = DbConPropType.Server, NativeKey = "Server", Label = "Server", IsRequired = true, Aliases = ["DataSource", "Data Source", "Host", "Address", "Addr", "Network Address"] },
        new DbConPropDef { PropType = DbConPropType.Port, NativeKey = "Port", Label = "Port", DefaultValue = "3306" },
        new DbConPropDef { PropType = DbConPropType.Database, NativeKey = "Database", Label = "Database", IsRequired = true, Aliases = ["Initial Catalog"] },
        new DbConPropDef { PropType = DbConPropType.UserId, NativeKey = "Uid", Label = "User Id", IsRequired = true, Aliases = ["User Id", "User", "Username"] },
        new DbConPropDef { PropType = DbConPropType.Password, NativeKey = "Password", Label = "Password", Aliases = ["Pwd"] },
        new DbConPropDef { PropType = DbConPropType.SslMode, NativeKey = "SslMode", Label = "SSL Mode", ValidValues = ["None", "Preferred", "Required", "VerifyCA", "VerifyFull"], Aliases = ["SSL Mode"] },
        new DbConPropDef { PropType = DbConPropType.Charset, NativeKey = "Charset", Label = "Charset", Aliases = ["Character Set"] }
    ])
    {
    }

    /// <summary>
    /// Includes the application character set only when creating a new connection.
    /// </summary>
    protected override List<DbConProp> CreateProperties(string Server, string Database, string UserName, string Password)
    {
        List<DbConProp> Props = base.CreateProperties(Server, Database, UserName, Password);
        Props.Add(new DbConProp { PropType = DbConPropType.Charset, Value = "utf8mb4" });
        return Props;
    }

    /// <summary>
    /// Gets the database server type handled by this adapter.
    /// </summary>
    public override DbServerType ServerType
    {
        get
        {
            return DbServerType.MySql;
        }
    }
}
