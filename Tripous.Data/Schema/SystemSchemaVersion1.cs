/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Defines version 1 of the Tripous system schema.
/// </summary>
public class SystemSchemaVersion1 : SchemaVersionDef
{
    // ● private
    /// <summary>
    /// Creates the system table that stores named business code number series.
    /// <para>Id: the primary key of the series record.</para>
    /// <para>Code: the unique name used to find the code provider's series.</para>
    /// <para>Name: the unique descriptive name of the series.</para>
    /// <para>Pattern: the token pattern used to format generated codes.</para>
    /// <para>ResetPeriodId: the numeric ResetPeriod determining when the series restarts.</para>
    /// <para>NextNumber: the next sequence number available for a generated code.</para>
    /// <para>LastResetValue: the marker of the period in which the series was last used.</para>
    /// <para>IsActive: an integer-backed Boolean; inactive series cannot issue codes.</para>
    /// </summary>
    static internal DataTableDef CreateNumberSeriesTable()
    {
        DataTableDef Table = new() { Name = DbConfig.SysNumberSeriesTableName };
        Table.AddId().DataType = DataFieldType.String;
        Table.AddString("Code", 40, Required: true).SetUnique();
        Table.AddString("Name", 96, Required: true).SetUnique();
        Table.AddString("Pattern", 64, Required: true);
        Table.AddInteger("ResetPeriodId", Required: true, DefaultExpression: "0");
        Table.AddInteger("NextNumber", Required: true, DefaultExpression: "1");
        Table.AddString("LastResetValue", 16);
        Table.AddField("IsActive", DataFieldType.Boolean, Required: true, DefaultExpression: "1");
        return Table;
    }

    /// <summary>
    /// Defines language IDs, codes, display names, culture mapping and availability.
    /// </summary>
    static internal DataTableDef CreateLanguageTable()
    {
        DataTableDef Table = new() { Name = DbConfig.SysLangTableName };
        Table.AddId().DataType = DataFieldType.String;
        Table.AddString("Code", 16, Required: true).SetUnique();
        Table.AddString("Name", 96, Required: true).SetUnique();
        Table.AddString("CultureName", 32);
        Table.AddBoolean("IsDefault", Required: true, DefaultExpression: "0");
        Table.AddBoolean("IsActive", Required: true, DefaultExpression: "1");
        return Table;
    }
    /// <summary>
    /// Defines the resource ID, owning language, lookup key and translated text.
    /// </summary>
    static DataTableDef CreateResourcesTable(string LanguageTableName)
    {
        DataTableDef Table = new() { Name = DbConfig.SysStrResTableName };
        Table.AddId().DataType = DataFieldType.String;
        Table.AddString("LanguageId", 40, Required: true).SetForeignKey(LanguageTableName + ".Id");
        Table.AddString("ResKey", 96, Required: true);
        Table.AddTextBlob("ResValue", Required: true);
        Table.AddUniqueConstraint("LanguageId, ResKey");
        return Table;
    }

    /// <summary>
    /// Defines the company table with a user-assigned unique business code.
    /// </summary>
    static internal DataTableDef CreateCompanyTable()
    {
        DataTableDef Table = new() { Name = DbConfig.SysCompanyTableName };
        Table.AddId().DataType = DataFieldType.String;
        Table.AddString("Code", 40, Required: true).SetUnique();
        Table.AddString("Name", 96, Required: true);
        return Table;
    }
    /// <summary>
    /// Defines scoped configuration values and their optional application user audit reference.
    /// </summary>
    static internal DataTableDef CreateConfigTable(string AppUserTableName)
    {
        DataTableDef Table = new() { Name = DbConfig.SysConfigTableName };
        Table.AddId().DataType = DataFieldType.String;
        Table.AddInteger("ScopeId", Required: true);
        Table.AddString("OwnerKey", 96, Required: true);
        Table.AddString("Name", 128, Required: true);
        Table.AddString("ConfigValue", 512);
        Table.AddTextBlob("TextValue");
        Table.AddDateTime("ModifiedAt");
        Table.AddString("ModifiedBy", 40).SetForeignKey(AppUserTableName + ".Id");
        Table.AddUniqueConstraint("ScopeId, OwnerKey, Name");
        return Table;
    }

    // ● internal
    /// <summary>
    /// Defines the application user table, including credentials and profile fields.
    /// </summary>
    static internal DataTableDef CreateAppUserTable()
    {
        DataTableDef Table = new() { Name = DbConfig.SysAppUserTableName };
        Table.AddId().DataType = DataFieldType.String;
        Table.AddString("UserName", 64, Required: true).SetUnique();
        Table.AddString("Password", 512, Required: true);
        Table.AddString("Salt", 256, Required: true);
        Table.AddString("FullName", 96, Required: true);
        Table.AddInteger("UserLevelId", Required: true);
        Table.AddString("CultureCode", 16);
        Table.AddString("Email", 96);
        Table.AddString("Phone", 40);
        Table.AddDateTime("LastLoginAt");
        Table.AddDateTime("PasswordChangedAt");
        Table.AddBoolean("IsActive", Required: true, DefaultExpression: "1");
        Table.AddTextBlob("Remarks");
        return Table;
    }
    /// <summary>
    /// Defines the log record columns. LogTime stores a fixed-width UTC timestamp.
    /// Optional source and identity values may be absent.
    /// </summary>
    static internal DataTableDef CreateLogTable()
    {
        DataTableDef Table = new() { Name = DbConfig.SysLogTableName };
        Table.AddId().DataType = DataFieldType.String;
        Table.AddInteger("LogYear", Required: true);
        Table.AddInteger("LogMonth", Required: true);
        Table.AddInteger("LogDayOfMonth", Required: true);
        Table.AddString("LogTime", 23, Required: true);
        Table.AddString("LogUser", 96);
        Table.AddString("LogHost", 96);
        Table.AddString("LogLevel", 96, Required: true);
        Table.AddString("LogSource", 512);
        Table.AddString("LogScope", 512);
        Table.AddString("LogEventId", 96);
        Table.AddTextBlob("LogMessage");
        return Table;
    }

    // ● protected
    /// <summary>
    /// Registers the initial system tables.
    /// </summary>
    protected override void RegisterInternal(SchemaVersion Version)
    {
        DataTableDef Table = CreateNumberSeriesTable();
        Version.Tables.Add(new SchemaItem { Name = Table.Name, SqlText = Table.GetDefText() });
        DataTableDef Languages = CreateLanguageTable();
        DataTableDef Resources = CreateResourcesTable(Languages.Name);
        Version.Tables.Add(new SchemaItem { Name = Languages.Name, SqlText = Languages.GetDefText() });
        Version.Tables.Add(new SchemaItem { Name = Resources.Name, SqlText = Resources.GetDefText() });
        DataTableDef AppUsers = CreateAppUserTable();
        DataTableDef Companies = CreateCompanyTable();
        DataTableDef Configuration = CreateConfigTable(AppUsers.Name);
        Version.Tables.Add(new SchemaItem { Name = AppUsers.Name, SqlText = AppUsers.GetDefText() });
        Version.Tables.Add(new SchemaItem { Name = Companies.Name, SqlText = Companies.GetDefText() });
        Version.Tables.Add(new SchemaItem { Name = Configuration.Name, SqlText = Configuration.GetDefText() });
        DataTableDef Log = CreateLogTable();
        Version.Tables.Add(new SchemaItem { Name = Log.Name, SqlText = Log.GetDefText() });
        Version.StatementsAfter.Add($@"INSERT INTO {Companies.Name} (Id, Code, Name)
SELECT '{SystemSchema.DefaultCompanyId}', '001', 'DEFAULT'
FROM (SELECT COUNT(*) AS ExistingCount
      FROM {Companies.Name}
      WHERE Id = '{SystemSchema.DefaultCompanyId}') CompanySeed
WHERE CompanySeed.ExistingCount = 0");
    }

    // ● properties
    /// <summary>
    /// Gets the version number.
    /// </summary>
    public override int VersionNumber => 1;
}
