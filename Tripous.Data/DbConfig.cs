/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Provides application-configurable conventions for the database layer.
/// </summary>
static public class DbConfig
{
    // ● properties
    /// <summary>
    /// Gets or sets the default transaction isolation level for database connections.
    /// Unspecified uses the provider's default.
    /// </summary>
    static public IsolationLevel DefaultTransactionIsolationLevel { get; set; } = IsolationLevel.Unspecified;
    /// <summary>
    /// Updates the item table field definitions from database table metadata during module initialization.
    /// When enabled, missing columns are added and can participate in generated writes. This allows
    /// tests and simple modules to specify just the table name when the default key name applies.
    /// Defaults to false. Reading SELECT result metadata is independent of this setting.
    /// </summary>
    static public bool AllowUpdatingTableSchema { get; set; }
    /// <summary>
    /// Gets or sets the default type of a primary key when no type is specified.
    /// </summary>
    static public DataFieldType DefaultPrimaryKeyType { get; set; } = DataFieldType.String;
    /// <summary>
    /// Gets whether the default primary key type is a GUID-like string.
    /// </summary>
    static public bool GuidOids => DefaultPrimaryKeyType == DataFieldType.String;
    /// <summary>
    /// Gets or sets the name used to find the default database connection.
    /// </summary>
    static public string DefaultConnectionName { get; set; } = "DEFAULT";
    /// <summary>
    /// Gets or sets the file name used to persist database connections.
    /// </summary>
    static public string ConnectionsFileName { get; set; } = "DbConnections.json";
    /// <summary>
    /// Gets or sets the system application user table name.
    /// </summary>
    static public string SysAppUserTableName { get; set; } = "SYS_APP_USER";
    /// <summary>
    /// Gets or sets the system company table name.
    /// </summary>
    static public string SysCompanyTableName { get; set; } = "SYS_COMPANY";
    /// <summary>
    /// Gets or sets the system scoped configuration table name.
    /// </summary>
    static public string SysConfigTableName { get; set; } = "SYS_CONFIG";
    /// <summary>
    /// Gets or sets the system log table name.
    /// </summary>
    static public string SysLogTableName { get; set; } = "SYS_LOG";
    /// <summary>
    /// Gets or sets the name of the system database settings table.
    /// </summary>
    static public string SysDbIniTableName { get; set; } = "SYS_INI";
    /// <summary>
    /// Gets or sets the system number series table name. Configure it before registering the system schema.
    /// </summary>
    static public string SysNumberSeriesTableName { get; set; } = "SYS_NUMBER_SERIES";
    /// <summary>
    /// Gets or sets the system language table name.
    /// </summary>
    static public string SysLangTableName { get; set; } = "SYS_LANG";
    /// <summary>
    /// Gets or sets the system string resource table name.
    /// </summary>
    static public string SysStrResTableName { get; set; } = "SYS_STR_RES";
    /// <summary>
    /// Gets or sets the key field name of the system settings table.
    /// </summary>
    static public string SysDbIniEntryField { get; set; } = "EntryKey";
    /// <summary>
    /// Gets or sets the value field name of the system settings table.
    /// </summary>
    static public string SysDbIniValueField { get; set; } = "EntryValue";
    /// <summary>
    /// Gets or sets the binary value field name of the system settings table.
    /// </summary>
    static public string SysDbIniBlobField { get; set; } = "EntryData";

    /// <summary>
    /// Gets or sets the maximum length of automatically generated ASCII identifiers.
    /// </summary>
    static public int GeneratedIdentifierMaxLength { get; set; } = 63;
    /// <summary>
    /// Gets or sets the target identifier limit in bytes for PostgreSQL.
    /// The standard server limit is 63 bytes and may vary by server build.
    /// </summary>
    static public int PostgreSqlIdentifierMaxBytes { get; set; } = 63;
    /// <summary>
    /// Gets or sets the target identifier limit in characters for MySQL tables,
    /// columns, indexes and constraints.
    /// </summary>
    static public int MySqlIdentifierMaxCharacters { get; set; } = 64;
    /// <summary>
    /// Gets or sets the target identifier limit in bytes for most Oracle schema objects.
    /// This assumes COMPATIBLE is set to 12.2 or later.
    /// </summary>
    static public int OracleIdentifierMaxBytes { get; set; } = 128;
    /// <summary>
    /// Gets or sets the target identifier limit in characters for Firebird 4 or later.
    /// The server can also impose a separate byte limit or a lower configured limit.
    /// </summary>
    static public int FirebirdIdentifierMaxCharacters { get; set; } = 63;
    /// <summary>
    /// Gets or sets the target identifier limit in characters for SQL Server schema objects.
    /// </summary>
    static public int MsSqlIdentifierMaxCharacters { get; set; } = 128;
}
