/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Registers optional system modules when the application explicitly requests them.
/// </summary>
static public class SystemDefs
{
    // ● private
    static ModuleDef CreateModule(DataTableDef Schema, string Name, string Title, Type ModuleType, string ConnectionName)
    {
        ModuleDef Definition = new()
        {
            Name = Name,
            TitleKey = Title,
            ConnectionName = ConnectionName ?? DbConfig.DefaultConnectionName,
            ClassName = ModuleType.FullName,
            SecurityLevel = UserLevel.Admin,
            IsSingleSelect = true,
        };
        Definition.Table.Name = Schema.Name;
        foreach (DataFieldDef Column in Schema.Fields)
        {
            if (Column.IsPrimaryKey)
                Definition.Table.AddId(Column.Name, Column.DataType, MaxLength: Column.Length).IsNullable = false;
            else
            {
                FieldDef Field = Definition.Table.AddField(Column.Name, Column.DataType, Column.Length,
                    Column.Required ? FieldFlags.Required : FieldFlags.None);
                Field.IsNullable = !Column.Required;
                if (!string.IsNullOrWhiteSpace(Column.DefaultExpression))
                    Field.DefaultValue = Column.DataType == DataFieldType.Boolean
                        ? (Column.DefaultExpression == "1" ? "true" : "false")
                        : Column.DefaultExpression;
            }
        }

        return Definition;
    }

    static ModuleDef RegisterTable(DataTableDef Schema, string Name, string Title, string OrderBy, string ConnectionName)
    {
        ModuleDef Definition = CreateModule(Schema, Name, Title, typeof(DataModule), ConnectionName);
        string Fields = string.Join(", ", Schema.Fields.Where(Column => Column.DataType != DataFieldType.TextBlob).Select(Column => Column.Name));
        Definition.SelectList.Add("Default", $"select {Fields} from {Schema.Name} order by {OrderBy}");
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }

    // ● internal
    /// <summary>
    /// Creates the log definition for registration or independent listener writes.
    /// </summary>
    static internal ModuleDef CreateLogDefinition(string ConnectionName)
    {
        DataTableDef Schema = SystemSchemaVersion1.CreateLogTable();
        ModuleDef Definition = CreateModule(Schema, "SysLog", "System log", typeof(SysLogDataModule), ConnectionName);
        SelectDef Select = Definition.SelectList.Add("Default",
            $"select Id, LogTime, LogUser, Host, LogLevel, Source, Scope, EventId from {Schema.Name} order by LogTime desc, Id");
        Select.AddFilter("LogTime", ConditionOp: ConditionOp.Between, TitleKey: "UTC timestamp");
        Select.AddFilter("Level", FieldName: "LogLevel");
        Select.AddFilter("LogUser", TitleKey: "User");
        Select.AddFilter("Source");
        return Definition;
    }

    // ● static public
    /// <summary>
    /// Registers the administrator log module with timestamp and source filters.
    /// </summary>
    static public ModuleDef RegisterLogModule(string ConnectionName = null)
    {
        ModuleDef Definition = CreateLogDefinition(ConnectionName);
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }
    /// <summary>
    /// Registers an administrator view of application user profiles without credential fields.
    /// </summary>
    static public ModuleDef RegisterAppUsersModule(string ConnectionName = null)
    {
        DataTableDef Schema = SystemSchemaVersion1.CreateAppUserTable();
        Schema.Fields.RemoveAll(Column => Column.Name is "Password" or "Salt");
        ModuleDef Definition = CreateModule(Schema, "SysAppUsers", "Application users", typeof(SysAppUserDataModule), ConnectionName);
        SelectDef Select = Definition.SelectList.Add("Default",
            $"select Id, UserName, FullName, UserLevelId, IsActive from {Schema.Name} order by UserName");
        Select.AddFilter("UserName");
        Select.AddFilter("FullName");
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }
    /// <summary>
    /// Registers the system language definitions.
    /// </summary>
    static public ModuleDef RegisterLanguagesModule(string ConnectionName = null)
        => RegisterTable(SystemSchemaVersion1.CreateLanguageTable(), "SysLang", "Languages", "Code", ConnectionName);
    /// <summary>
    /// Registers the system company definitions.
    /// </summary>
    static public ModuleDef RegisterCompanyModule(string ConnectionName = null)
        => RegisterTable(SystemSchemaVersion1.CreateCompanyTable(), "SysCompany", "Company", "Code", ConnectionName);
    /// <summary>
    /// Registers a module for inspecting stored configuration values.
    /// </summary>
    static public ModuleDef RegisterConfigModule(string ConnectionName = null)
        => RegisterTable(SystemSchemaVersion1.CreateConfigTable(DbConfig.SysAppUserTableName), "SysConfig", "SYS_CONFIG", "ScopeId, OwnerKey, Name", ConnectionName);
    /// <summary>
    /// Registers the system number series definitions.
    /// </summary>
    static public ModuleDef RegisterNumberSeriesModule(string ConnectionName = null)
        => RegisterTable(SystemSchemaVersion1.CreateNumberSeriesTable(), "SysNumberSeries", "SYS_NUMBER_SERIES", "Code", ConnectionName);
}
