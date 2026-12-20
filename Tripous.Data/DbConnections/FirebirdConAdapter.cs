/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Data;

/// <summary>
/// Connection string adapter for Firebird databases.
/// </summary>
public class FirebirdConAdapter : DbConAdapter
{
    /// <summary>
    /// Defines the native keywords and additional input aliases for this driver.
    /// </summary>
    public FirebirdConAdapter() : base([
        new DbConPropDef { PropType = DbConPropType.Server, NativeKey = "DataSource", Label = "Server", IsRequired = true, Aliases = ["Data Source", "Host"] },
        new DbConPropDef { PropType = DbConPropType.Port, NativeKey = "Port", Label = "Port", DefaultValue = "3050" },
        new DbConPropDef { PropType = DbConPropType.Database, NativeKey = "Database", Label = "Database", IsRequired = true, Aliases = ["Initial Catalog"] },
        new DbConPropDef { PropType = DbConPropType.UserId, NativeKey = "User", Label = "User", IsRequired = true, Aliases = ["User Id", "UID", "Username"] },
        new DbConPropDef { PropType = DbConPropType.Password, NativeKey = "Password", Label = "Password", Aliases = ["Pwd"] },
        new DbConPropDef { PropType = DbConPropType.Charset, NativeKey = "Charset", Label = "Charset", DefaultValue = "UTF8", Aliases = ["Character Set"] }
    ])
    {
    }

    /// <summary>
    /// Gets the database server type handled by this adapter.
    /// </summary>
    public override DbServerType ServerType
    {
        get
        {
            return DbServerType.Firebird;
        }
    }
}
