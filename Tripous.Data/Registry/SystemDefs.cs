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
    /// <summary>
    /// Builds the branches of a list projection from the same enum used by its lookup.
    /// </summary>
    static string BuildEnumCases<T>() where T : struct, Enum
    {
        return string.Join("\n", Enum.GetValues<T>()
            .Select(Value => $"        when {Convert.ToInt64(Value)} then '{Value}'"));
    }

    /// <summary>
    /// Builds the user list labels for every known combination, including existing God masks.
    /// </summary>
    static string BuildUserLevelCases()
    {
        return string.Join("\n", UserLevelLookupSource.Levels
            .Select(Item => $"        when {(int)Item.Value} then '{Item.Text}'"));
    }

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
                        ? (Sys.ToBoolean(Column.DefaultExpression) ? "true" : "false")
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

    // ● static public
    /// <summary>
    /// Creates an independent system log module definition without registering it.
    /// </summary>
    static public ModuleDef CreateSysLogModule(string ConnectionName)
    {
        DataTableDef Schema = SystemSchemaVersion1.CreateLogTable();
        ModuleDef Definition = CreateSingleTableModule(Schema, "SysLog", "System log", typeof(SysLogDataModule), ConnectionName);
        Definition.Table.Fields.Get("LogMessage").SetLargeMemo();
        SelectDef Select = Definition.SelectList.Add("Default",
            $@"select Id, LogTime, LogUser, LogHost, LogLevel, LogSource, LogScope, LogEventId,
       LogYear, LogMonth, LogDayOfMonth
from {Schema.Name}
order by LogTime desc, Id");
        Select.AddFilter("LogTime", ConditionOp: ConditionOp.Between, TitleKey: "UTC timestamp");
        Select.AddFilter("Level", FieldName: "LogLevel");
        Select.AddFilter("LogUser", TitleKey: "User");
        Select.AddFilter("Source", FieldName: "LogSource");
        Select.AddFilter("Host", FieldName: "LogHost");
        Select.AddFilter("Scope", FieldName: "LogScope");
        Select.AddFilter("Year", FieldName: "LogYear", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("Month", FieldName: "LogMonth", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("DayOfMonth", FieldName: "LogDayOfMonth", FilterDataType: DataFieldType.Integer, TitleKey: "Day of Month");
        return Definition;
    }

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
        TypeStore.Register(typeof(UserLevel));
        TypeStore.Register(typeof(UserLevelLookupSource));
        LookupDef UserLevels = DataRegistry.Lookups.Find(nameof(UserLevel));
        if (UserLevels == null)
        {
            UserLevels = DataRegistry.AddLookup(nameof(UserLevel));
            UserLevels.ClassName = typeof(UserLevelLookupSource).FullName;
        }
        FieldDef UserLevelField = Definition.Table.Fields.Get("UserLevelId");
        UserLevelField.TitleKey = "User Level";
        UserLevelField.LookupSource = UserLevels.Name;
        const string CultureLookupName = "AppUserCulture";
        LookupDef Cultures = DataRegistry.Lookups.Find(CultureLookupName) ?? DataRegistry.AddLookup(CultureLookupName);
        Cultures.ConnectionName = ConnectionName;
        Cultures.ValueField = "CultureName";
        Cultures.DisplayField = "Name";
        Cultures.UseNullItem = true;
        Cultures.SqlText = $@"
select CultureName, Name
from {DbConfig.SysLangTableName}
where (IsActive is not null and IsActive <> 0) and trim(CultureName) like '_%'
order by case when IsDefault is not null and IsDefault <> 0 then 1 else 0 end desc, Name";
        FieldDef CultureField = Definition.Table.Fields.Get("CultureCode");
        CultureField.TitleKey = "Language";
        CultureField.LookupSource = Cultures.Name;
        foreach (FieldDef Field in Definition.Table.Fields)
        {
            if (!SysAppUserDataModule.IsEditableProfileField(Field.Name))
            {
                Field.Flags |= FieldFlags.ReadOnlyUI;
                if (Field.Name != Definition.Table.KeyField)
                {
                    Field.Flags |= FieldFlags.NoInsertUpdate;
                }
            }
        }
        Definition.Table.Fields.Get("Remarks").SetLargeMemo();
        SelectDef Select = Definition.SelectList.Add("Default", $@"
select Id, UserName, FullName,
    trim(case UserLevelId
{BuildUserLevelCases()}
        else ''
    end) as UserLevel,
    CultureCode, Email, Phone, LastLoginAt, PasswordChangedAt, IsActive
from {Schema.Name}
order by UserName");
        Select.ColumnTypes["UserLevel"] = DataColumnType.Text;
        Select.ColumnTypes["LastLoginAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["PasswordChangedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.AddFilter("UserName");
        Select.AddFilter("FullName");
        Select.AddFilter("UserLevel", ConditionOp: ConditionOp.Contains, TitleKey: "User Level");
        Select.AddFilter("CultureCode");
        Select.AddFilter("Email");
        Select.AddFilter("Phone");
        Select.AddFilter("LastLoginAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("PasswordChangedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("IsActive", FilterDataType: DataFieldType.Boolean);
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }
    /// <summary>
    /// Registers the system language module with an insert-only code and profile filters.
    /// </summary>
    static public ModuleDef RegisterLanguagesModule(string ConnectionName = null)
    {
        DataTableDef Schema = SystemSchemaVersion1.CreateLanguageTable();
        ModuleDef Definition = CreateSingleTableModule(Schema, "SysLang", "Languages", typeof(DataModule), ConnectionName);
        Definition.Table.Fields.Get("Code").Flags |= FieldFlags.ReadOnlyEdit;
        SelectDef Select = Definition.SelectList.Add("Default", $@"
select Id, Code, Name, CultureName, IsDefault, IsActive
from {Schema.Name}
order by Code");
        Select.ColumnTypes["IsDefault"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.AddFilter("Name");
        Select.AddFilter("Code");
        Select.AddFilter("CultureName");
        Select.AddFilter("IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsDefault", FilterDataType: DataFieldType.Boolean);
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }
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
    /// Registers number series with a named reset-period lookup and list filter.
    /// </summary>
    static public ModuleDef RegisterNumberSeriesModule(string ConnectionName = null)
    {
        DataTableDef Schema = SystemSchemaVersion1.CreateNumberSeriesTable();
        ModuleDef Definition = CreateSingleTableModule(Schema, "SysNumberSeries", "Number Series", typeof(DataModule), ConnectionName);
        TypeStore.Register(typeof(ResetPeriod));
        LookupDef Periods = DataRegistry.Lookups.Find(nameof(ResetPeriod));
        if (Periods == null)
        {
            Periods = DataRegistry.AddLookup(nameof(ResetPeriod));
            Periods.EnumTypeName = typeof(ResetPeriod).FullName;
        }

        FieldDef PeriodField = Definition.Table.Fields.Get("ResetPeriodId");
        PeriodField.TitleKey = "Reset Period";
        PeriodField.LookupSource = Periods.Name;

        SelectDef Select = Definition.SelectList.Add("Default", $@"
select Id, Code, Name, Pattern,
    trim(case ResetPeriodId
{BuildEnumCases<ResetPeriod>()}
        else ''
    end) as ResetPeriod,
    NextNumber, LastResetValue, IsActive
from {Schema.Name}
order by Code");
        Select.ColumnTypes["ResetPeriod"] = DataColumnType.Text;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.AddFilter("Name");
        Select.AddFilter("Code");
        Select.AddFilter("IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("LastResetValue");
        Select.AddFilter("NextNumber", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("Pattern");
        Select.AddFilter("ResetPeriod", TitleKey: "Reset Period");
        DataRegistry.Modules.Add(Definition);
        return Definition;
    }
}
