/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;


/// <summary>
/// Connection string adapter for SQLite databases.
/// </summary>
public class SqliteConAdapter : DbConAdapter
{
    /// <summary>
    /// Defines the native keywords and additional input aliases for this driver.
    /// </summary>
    public SqliteConAdapter() : base([
        new DbConPropDef { PropType = DbConPropType.Database, NativeKey = "Data Source", Label = "File Path", IsRequired = true, Aliases = ["DataSource", "Filename"] },
        new DbConPropDef { PropType = DbConPropType.Password, NativeKey = "Password", Label = "Password", Aliases = ["Pwd"] }
    ])
    {
    }

    /// <summary>
    /// Uses only the required database path and optional password.
    /// </summary>
    protected override List<DbConProp> CreateProperties(string Server, string Database, string UserName, string Password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Database);
        return base.CreateProperties(null, Database, null, Password);
    }

    /// <summary>
    /// Gets the database server type handled by this adapter.
    /// </summary>
    public override DbServerType ServerType
    {
        get
        {
            return DbServerType.Sqlite;
        }
    }
}
