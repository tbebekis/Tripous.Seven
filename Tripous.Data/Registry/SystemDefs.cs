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
    static ModuleDef CreateSingleTableModule(DataTableDef Schema, string Name, string Title, Type ModuleType, string ConnectionName)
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
    static ModuleDef RegisterSingleTableModule(DataTableDef Schema, string Name, string Title, string OrderBy, string ConnectionName)
    {
        ModuleDef Definition = CreateSingleTableModule(Schema, Name, Title, typeof(DataModule), ConnectionName);
        string Fields = string.Join(", ", Schema.Fields.Where(Column => Column.DataType != DataFieldType.TextBlob).Select(Column => Column.Name));
        SelectDef Select = Definition.SelectList.Add("Default", $"select {Fields} from {Schema.Name} order by {OrderBy}");
        foreach (DataFieldDef Column in Schema.Fields.Where(Column => Column.DataType == DataFieldType.Boolean))
            Select.ColumnTypes[Column.Name] = DataColumnType.Boolean;
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }

    // ● internal
    /// <summary>
    /// Creates the system log module definition.
    /// </summary>
    static internal ModuleDef CreateSysLogModule(string ConnectionName)
    {
        DataTableDef Schema = SystemSchemaVersion1.CreateLogTable();
        ModuleDef Definition = CreateSingleTableModule(Schema, "SysLog", "System log", typeof(SysLogDataModule), ConnectionName);
        Definition.Table.Fields.Get("Message").SetLargeMemo();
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
    /// Registers the system log module with timestamp and source filters.
    /// </summary>
    static public ModuleDef RegisterSysLogModule(string ConnectionName = null)
    {
        ModuleDef Definition = CreateSysLogModule(ConnectionName);
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }
    /// <summary>
    /// Registers the application users module without credential fields.
    /// </summary>
    static public ModuleDef RegisterAppUsersModule(string ConnectionName = null)
    {
        DataTableDef Schema = SystemSchemaVersion1.CreateAppUserTable();
        Schema.Fields.RemoveAll(Column => Column.Name is "Password" or "Salt");
        ModuleDef Definition = CreateSingleTableModule(Schema, "SysAppUsers", "Application users", typeof(SysAppUserDataModule), ConnectionName);
        LookupDef UserLevels = DataRegistry.Lookups.Find(nameof(UserLevel));
        if (UserLevels == null)
        {
            UserLevels = DataRegistry.AddLookup(nameof(UserLevel));
            UserLevels.EnumTypeName = typeof(UserLevel).FullName;
        }
        FieldDef UserLevelField = Definition.Table.Fields.Get("UserLevelId");
        UserLevelField.TitleKey = "User Level";
        UserLevelField.LookupSource = UserLevels.Name;
        foreach (FieldDef Field in Definition.Table.Fields)
            if (!SysAppUserDataModule.IsEditableProfileField(Field.Name))
                Field.Flags |= FieldFlags.ReadOnlyUI;
        Definition.Table.Fields.Get("Remarks").SetLargeMemo();
        SelectDef Select = Definition.SelectList.Add("Default",
            $"select Id, UserName, FullName, UserLevelId as UserLevel, IsActive from {Schema.Name} order by UserName");
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.AddFilter("UserName");
        Select.AddFilter("FullName");
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }
    /// <summary>
    /// Registers the system language module.
    /// </summary>
    static public ModuleDef RegisterLanguagesModule(string ConnectionName = null)
        => RegisterSingleTableModule(SystemSchemaVersion1.CreateLanguageTable(), "SysLang", "Languages", "Code", ConnectionName);
    /// <summary>
    /// Registers the system company module.
    /// </summary>
    static public ModuleDef RegisterCompanyModule(string ConnectionName = null)
        => RegisterSingleTableModule(SystemSchemaVersion1.CreateCompanyTable(), "SysCompany", "Company", "Code", ConnectionName);
    /// <summary>
    /// Registers the system config module for inspecting stored configuration values.
    /// </summary>
    static public ModuleDef RegisterConfigModule(string ConnectionName = null)
        => RegisterSingleTableModule(SystemSchemaVersion1.CreateConfigTable(DbConfig.SysAppUserTableName), "SysConfig", "SYS_CONFIG", "ScopeId, OwnerKey, Name", ConnectionName);
    /// <summary>
    /// Registers the system number series module.
    /// </summary>
    static public ModuleDef RegisterNumberSeriesModule(string ConnectionName = null)
        => RegisterSingleTableModule(SystemSchemaVersion1.CreateNumberSeriesTable(), "SysNumberSeries", "Number Series", "Code", ConnectionName);
}
