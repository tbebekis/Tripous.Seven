/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

using Tripous.Data.Logging;
using Tripous.Logging;

namespace Tripous.Tests;

/// <summary>
/// Runs against temporary SQLite files by default. For a live server set TRIPOUS_SCHEMA_PROVIDER
/// to a DbServerType name and TRIPOUS_SCHEMA_STRING, TRIPOUS_SCHEMA_INTEGER and
/// TRIPOUS_SCHEMA_INT64 to three separate, empty, disposable database or schema connections.
/// The caller provisions and discards the server targets. These tests never drop server objects.
/// </summary>
[Collection("System schema keys")]
[Trait("Category", "Integration")]
public class SystemSchemaIntegrationTests
{
    /// <summary>
    /// Registers once per key policy, checks the initial installation and replays after writes.
    /// </summary>
    [Theory]
    [InlineData(DataFieldType.String)]
    [InlineData(DataFieldType.Integer)]
    [InlineData(DataFieldType.Int64)]
    public void InstallAndReplay(DataFieldType KeyType)
    {
        string Name = $"tp{Guid.NewGuid():N}";
        string FileName = Path.Combine(Path.GetTempPath(), Name + ".db");
        string Provider = Environment.GetEnvironmentVariable("TRIPOUS_SCHEMA_PROVIDER");
        DbServerType Server = string.IsNullOrWhiteSpace(Provider)
            ? DbServerType.Sqlite : Enum.Parse<DbServerType>(Provider, true);
        string Variable = $"TRIPOUS_SCHEMA_{KeyType.ToString().ToUpperInvariant()}";
        DbConnectionInfo Info = new()
        {
            Name = Name,
            DbServerType = Server,
            ConnectionString = Server == DbServerType.Sqlite
                ? $"Data Source={FileName};Pooling=False;Foreign Keys=True"
                : Environment.GetEnvironmentVariable(Variable) ?? throw new InvalidOperationException($"Set {Variable}.")
        };
        DataFieldType Original = DbConfig.DefaultPrimaryKeyType;
        try
        {
            DbConfig.DefaultPrimaryKeyType = KeyType;
            Db.Connections.Add(Info);
            Schema Schema = SystemSchema.Register(Name);
            SqlStore Store = new(Info);
            DbSchema Before = new(Info);
            Before.Load();
            Assert.Empty(Before.Tables);
            Assert.Equal(KeyType, new DataTableDef { Name = "Customer" }.AddId().DataType);

            Schema.Execute();
            CheckVersion(Info);
            Schema.Execute();
            CheckStructure(Info);
            CheckDefaults(Store);
            CheckListLabels(Store, Name);
            CheckTranslation(Store);
            CheckConfigAndLog(Store, Name);
            Schema.Execute();
            CheckVersion(Info);
            Assert.Equal(1L, Store.Int64Result("SELECT COUNT(*) FROM SYS_COMPANY", -1));
            Assert.Equal(1L, Store.Int64Result(@"
                SELECT COUNT(*) FROM SYS_COMPANY
                WHERE Id = :Id AND Code = '001' AND Name = 'DEFAULT'", -1,
                new SqlParams().Add("Id", SystemSchema.DefaultCompanyId)));
            Assert.Equal(1L, Store.Int64Result("SELECT COUNT(*) FROM SYS_STR_RES", -1));
            Assert.Equal(1L, Store.Int64Result("SELECT COUNT(*) FROM SYS_LOG", -1));
        }
        finally
        {
            DbConfig.DefaultPrimaryKeyType = Original;
            Schema Registered = Schemas.Find("System", Name);
            if (Registered != null)
            {
                Schemas.List.Remove(Registered);
            }
            Db.Connections.Remove(Name);
            if (Server == DbServerType.Sqlite)
            {
                File.Delete(FileName);
            }
        }
    }

    /// <summary>
    /// Reads the persisted version using the same key as Schema.Execute.
    /// </summary>
    static void CheckVersion(DbConnectionInfo Info)
    {
        Assert.Equal(1, new DbIni(Info).ReadInteger($"Database.Version.{Info.Name}.System", -1));
    }

    /// <summary>
    /// Checks the physical keys, including the independent SYS_INI key and both references.
    /// </summary>
    static void CheckStructure(DbConnectionInfo Info)
    {
        DbSchema Metadata = new(Info);
        Metadata.Load();
        Dictionary<string, DbMetaTable> Tables = Metadata.Tables.ToDictionary(T => T.Name, StringComparer.OrdinalIgnoreCase);
        string[] Names = ["SYS_INI", "SYS_APP_USER", "SYS_COMPANY", "SYS_CONFIG", "SYS_LOG",
            "SYS_LANG", "SYS_STR_RES", "SYS_NUMBER_SERIES"];
        foreach (string Name in Names)
        {
            DbMetaTable Table = Tables[Name];
            DbMetaConstraint Key = Assert.Single(Table.Constraints, C => C.ConstraintType == ConstraintType.PrimaryKey);
            string Field = Name == "SYS_INI" ? "EntryKey" : "Id";
            Assert.Equal(Field, Key.Columns, ignoreCase: true);
            CheckColumn(Table, Field, Name == "SYS_INI" ? 512 : 40);
        }
        Assert.All(Tables["SYS_LOG"].Columns, Column =>
        {
            if (!Column.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
            {
                Assert.StartsWith("Log", Column.Name, StringComparison.OrdinalIgnoreCase);
            }
        });
        CheckReference(Tables["SYS_STR_RES"], "LanguageId", "SYS_LANG");
        CheckReference(Tables["SYS_CONFIG"], "ModifiedBy", "SYS_APP_USER");
        CheckUnique(Tables["SYS_LANG"], "Code", "Name");
        CheckUnique(Tables["SYS_NUMBER_SERIES"], "Code", "Name");
        CheckUnique(Tables["SYS_COMPANY"], "Code");
        CheckUnique(Tables["SYS_APP_USER"], "UserName");
        CheckUnique(Tables["SYS_STR_RES"], "LanguageId;ResKey");
        CheckUnique(Tables["SYS_CONFIG"], "ScopeId;OwnerKey;Name");
    }

    /// <summary>
    /// Verifies character type and length independently of provider spelling.
    /// </summary>
    static void CheckColumn(DbMetaTable Table, string Field, int Length)
    {
        DbMetaColumn Column = Assert.Single(Table.Columns, C => C.Name.Equals(Field, StringComparison.OrdinalIgnoreCase));
        Assert.Contains("char", Column.DataType, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Length, Column.SizeInChars);
    }

    /// <summary>
    /// Checks the referenced table and column in the server catalog.
    /// </summary>
    static void CheckReference(DbMetaTable Table, string Field, string Target)
    {
        CheckColumn(Table, Field, 40);
        var Reference = Assert.Single(Table.ForeignKeys);
        Assert.Equal(Field, Reference.Columns, ignoreCase: true);
        Assert.Equal(Target, Reference.ForeignTable, ignoreCase: true);
        Assert.Equal("Id", Reference.ForeignFields, ignoreCase: true);
    }

    /// <summary>
    /// Checks each unique key separately, retaining the order within composite keys.
    /// </summary>
    static void CheckUnique(DbMetaTable Table, params string[] Keys)
    {
        foreach (string Key in Keys)
        {
            Assert.Contains(Table.Constraints, C => C.ConstraintType == ConstraintType.Unique
                && C.Columns.Equals(Key, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Inserts minimal rows so that the server supplies all default values.
    /// </summary>
    static void CheckDefaults(SqlStore Store)
    {
        Store.ExecSql(@"INSERT INTO SYS_NUMBER_SERIES (Id, Code, Name, Pattern)
                        VALUES ('S', 'S', 'Series', 'N')");
        Store.ExecSql(@"INSERT INTO SYS_APP_USER (Id, UserName, Password, Salt, FullName, UserLevelId)
                        VALUES ('U', 'Test', 'unused', 'unused', 'Test', 1)");
        Assert.Equal(1L, Store.Int64Result(@"SELECT COUNT(*) FROM SYS_NUMBER_SERIES
            WHERE ResetPeriodId = 0 AND NextNumber = 1 AND IsActive = 1", -1));
        Assert.Equal(1L, Store.Int64Result("SELECT COUNT(*) FROM SYS_APP_USER WHERE IsActive = 1", -1));
    }

    /// <summary>
    /// Checks the actual list projections for padding returned by fixed-width CASE expressions.
    /// </summary>
    static void CheckListLabels(SqlStore Store, string Name)
    {
        ModuleDef Users = SystemDefs.RegisterAppUsersModule(Name);
        try
        {
            using (DataTable tblUsers = Store.Select(Users.SelectList[0].SqlText))
            {
                Assert.Equal(nameof(UserLevel.Guest), Assert.Single(tblUsers.Rows.Cast<DataRow>())["UserLevel"]);
            }
        }
        finally
        {
            DataRegistry.Modules.Remove(Users);
        }

        ModuleDef Series = SystemDefs.RegisterNumberSeriesModule(Name);
        try
        {
            Store.ExecSql("update SYS_NUMBER_SERIES set ResetPeriodId = 4 where Id = 'S'");
            using (DataTable tblSeries = Store.Select(Series.SelectList[0].SqlText))
            {
                Assert.Equal(nameof(ResetPeriod.Month), Assert.Single(tblSeries.Rows.Cast<DataRow>())["ResetPeriod"]);
            }
        }
        finally
        {
            DataRegistry.Modules.Remove(Series);
        }
    }

    /// <summary>
    /// Verifies a GUID language and the generated translation key without comparing LOBs in SQL.
    /// </summary>
    static void CheckTranslation(SqlStore Store)
    {
        string Language = Guid.NewGuid().ToString("D");
        SqlParams Params = new SqlParams().Add("Language", Language);
        Store.ExecSql("INSERT INTO SYS_LANG (Id, Code, Name) VALUES (:Language, 'EL', 'Greek')", Params);
        ResourceTranslationService.Save(Store, Language, "Customer", "Πελάτης");
        using (DataTable tblRows = Store.Select(@"
            SELECT R.Id, R.ResValue FROM SYS_STR_RES R
            JOIN SYS_LANG L ON R.LanguageId = L.Id
            WHERE L.Id = :Language AND L.IsDefault = 0 AND L.IsActive = 1 AND R.ResKey = 'Customer'", Params))
        {
            DataRow Row = Assert.Single(tblRows.Rows.Cast<DataRow>());
            Assert.True(Guid.TryParseExact(Row[0].ToString(), "D", out Guid Id));
            Assert.NotEqual(Guid.Empty, Id);
            Assert.Equal("Πελάτης", Row[1]);
        }
    }

    /// <summary>
    /// Exercises hand-written configuration SQL and generated log statements.
    /// </summary>
    static void CheckConfigAndLog(SqlStore Store, string Name)
    {
        ConfigPropertyDef Property = DataRegistry.AddConfigProperty(Name);
        try
        {
            Config.SetApplicationValue(Name, "first", Store);
            Config.SetApplicationValue(Name, "second", Store);
            Assert.Equal("second", Config.GetValue(Name, Store: Store));
        }
        finally
        {
            DataRegistry.ConfigProperties.Remove(Property);
        }
        DbLogListener Listener = new(Name);
        LogEntry Entry = new("Test", "Schema", "Event", LogLevel.Info, null, "Schema test");
        Listener.ProcessLog(Entry);
        ModuleDef Log = SystemDefs.RegisterSysLogModule(Name);
        try
        {
            UserContext Admin = new(new AppUser { UserLevel = UserLevel.Admin });
            DataModule Module = Log.Create(Admin);
            JsonSelectFilters Filters =
            [
                new() { Name = "Year", Value = Entry.TimeStamp.Year },
                new() { Name = "Month", Value = Entry.TimeStamp.Month }
            ];
            JsonSelectFilters LogFilters =
            [
                .. Filters,
                new() { Name = "DayOfMonth", Value = Entry.TimeStamp.Day },
                new() { Name = "Source", Value = Entry.Source },
                new() { Name = "Host", Value = Entry.Host },
                new() { Name = "Scope", Value = Entry.ScopeId }
            ];
            JsonDataTable Result = Module.JsonSelectList("Default", LogFilters, out _);
            Assert.Equal(Entry.Id, Assert.Single(Result.Rows).Data[0]);

            SelectDef Select = new()
            {
                Name = "Events",
                SqlText = @"SELECT L.Id, L.LogYear AS EventYear, L.LogMonth,
                                   ROW_NUMBER() OVER (ORDER BY L.LogTime) AS EventNumber
                            FROM SYS_LOG L
                            ORDER /* outer sort */ BY L.LogYear DESC, L.LogMonth, L.Id; -- end"
            };
            Select.AddFilter("Year", "EventYear", DataFieldType.Integer);
            Select.AddFilter("Month", "LogMonth", DataFieldType.Integer);
            SelectViewDef View = new() { Name = "LogEvents", ConnectionName = Name, Select = Select };
            using (DataTable tblEvents = View.Create().ExecuteFiltered(Filters))
            {
                Assert.Equal(Entry.Id, Assert.Single(tblEvents.Rows.Cast<DataRow>())[0]);
            }
        }
        finally
        {
            DataRegistry.Modules.Remove(Log);
        }
    }
}
