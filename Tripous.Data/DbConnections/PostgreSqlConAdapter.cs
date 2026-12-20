/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Data;

/// <summary>
/// Connection string adapter for PostgreSQL databases.
/// </summary>
public class PostgreSqlConAdapter : DbConAdapter
{
    /// <summary>
    /// Defines the native keywords and additional input aliases for this driver.
    /// </summary>
    public PostgreSqlConAdapter() : base([
        new DbConPropDef { PropType = DbConPropType.Server, NativeKey = "Host", Label = "Host", IsRequired = true, Aliases = ["DataSource", "Data Source"] },
        new DbConPropDef { PropType = DbConPropType.Port, NativeKey = "Port", Label = "Port", DefaultValue = "5432" },
        new DbConPropDef { PropType = DbConPropType.Database, NativeKey = "Database", Label = "Database", IsRequired = true, Aliases = ["Initial Catalog"] },
        new DbConPropDef { PropType = DbConPropType.UserId, NativeKey = "Username", Label = "Username", IsRequired = true, Aliases = ["User Id", "UID", "User"] },
        new DbConPropDef { PropType = DbConPropType.Password, NativeKey = "Password", Label = "Password", Aliases = ["Pwd"] },
        new DbConPropDef { PropType = DbConPropType.SslMode, NativeKey = "SSL Mode", Label = "SSL Mode", ValidValues = ["Disable", "Prefer", "Require", "VerifyCA", "VerifyFull"] },
        new DbConPropDef { PropType = DbConPropType.TrustServerCertificate, NativeKey = "Trust Server Certificate", Label = "Trust Server Certificate", ValidValues = ["True", "False"] }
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
            return DbServerType.PostgreSql;
        }
    }
}
