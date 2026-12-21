/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Isolates tests that change the application key default during schema registration.
/// </summary>
[CollectionDefinition("System schema keys", DisableParallelization = true)]
public class SystemSchemaKeyCollection
{
}

/// <summary>
/// Verifies the system schema independently of the application's primary key policy.
/// </summary>
[Collection("System schema keys")]
public class SystemSchemaKeyTests
{
    /// <summary>
    /// Registers fresh DDL for each default and checks the physical keys and translation path.
    /// </summary>
    [Theory]
    [InlineData(DataFieldType.String)]
    [InlineData(DataFieldType.Integer)]
    [InlineData(DataFieldType.Int64)]
    public void SystemKeysRemainStrings(DataFieldType DefaultType)
    {
        DataFieldType Original = DbConfig.DefaultPrimaryKeyType;
        string Name = $"system-keys-{Guid.NewGuid():N}";
        string FilePath = Path.Combine(Path.GetTempPath(), Name + ".db");
        DbConnectionInfo Info = new()
        {
            Name = Name,
            ConnectionString = $"Data Source={FilePath};Pooling=False;Foreign Keys=True"
        };
        try
        {
            DbConfig.DefaultPrimaryKeyType = DefaultType;
            Db.Connections.Add(Info);
            Schema Schema = SystemSchema.Register(Name);
            SchemaVersion Version = Assert.Single(Schema.Versions);
            Assert.Equal(7, Version.Tables.Count);
            foreach (SchemaItem Table in Version.Tables)
            {
                Assert.Contains("Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY", Table.SqlText);
            }

            Schema.Execute();
            SqlStore Store = new(Info);
            foreach (SchemaItem Table in Version.Tables)
            {
                Assert.Equal("nvarchar(40)", Store.SelectResult(
                    "SELECT type FROM pragma_table_info(:Name) WHERE name = 'Id' AND pk = 1",
                    null, new SqlParams().Add("Name", Table.Name)));
            }
            Assert.Equal("varchar(512)", Store.SelectResult(
                "SELECT type FROM pragma_table_info('SYS_INI') WHERE name = 'EntryKey' AND pk = 1"));
            Assert.Equal(0L, Store.Int64Result("SELECT COUNT(*) FROM pragma_table_info('SYS_INI') WHERE name = 'Id'", -1));
            CheckTranslation(Store);
            CheckSystemModules(Name);

            DataTableDef Application = new() { Name = "Customer" };
            Assert.Equal(DefaultType, Application.AddId().DataType);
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
            File.Delete(FilePath);
        }
    }

    /// <summary>
    /// Verifies the language reference and the GUID generated when a translation is inserted.
    /// </summary>
    private static void CheckTranslation(SqlStore Store)
    {
        Assert.Equal("nvarchar(40)", Store.SelectResult(
            "SELECT type FROM pragma_table_info('SYS_STR_RES') WHERE name = 'LanguageId'"));
        Assert.Equal(1L, Store.Int64Result(@"
            SELECT COUNT(*) FROM pragma_foreign_key_list('SYS_STR_RES')
            WHERE [from] = 'LanguageId' AND [table] = 'SYS_LANG' AND [to] = 'Id'", -1));

        string LanguageId = Guid.NewGuid().ToString("D");
        SqlParams Params = new SqlParams().Add("LanguageId", LanguageId);
        Store.ExecSql("INSERT INTO SYS_LANG (Id, Code, Name) VALUES (:LanguageId, 'EL', 'Greek')", Params);
        ResourceTranslationService.Save(Store, LanguageId, "Customer", "Πελάτης");
        string Id = Assert.IsType<string>(Store.SelectResult(@"
            SELECT R.Id FROM SYS_STR_RES R
            JOIN SYS_LANG L ON L.Id = R.LanguageId
            WHERE L.Id = :LanguageId AND R.ResKey = 'Customer' AND R.ResValue = 'Πελάτης'", null, Params));
        Assert.True(Guid.TryParseExact(Id, "D", out Guid ResourceId));
        Assert.NotEqual(Guid.Empty, ResourceId);
    }

    /// <summary>
    /// Checks the two affected module definitions and removes only registrations made here.
    /// </summary>
    private static void CheckSystemModules(string Name)
    {
        LookupDef Previous = DataRegistry.Lookups.Find(nameof(ResetPeriod));
        List<ModuleDef> Modules = [];
        try
        {
            Modules.Add(SystemDefs.RegisterLanguagesModule(Name));
            Modules.Add(SystemDefs.RegisterNumberSeriesModule(Name));
            foreach (ModuleDef Module in Modules)
            {
                FieldDef Id = Module.Table.Fields.Get("Id");
                Assert.Equal(DataFieldType.String, Id.DataType);
                Assert.Equal(40, Id.MaxLength);
            }
        }
        finally
        {
            foreach (ModuleDef Module in Modules)
            {
                DataRegistry.Modules.Remove(Module);
            }
            if (Previous == null && DataRegistry.Lookups.Find(nameof(ResetPeriod)) is LookupDef Periods)
            {
                DataRegistry.Lookups.Remove(Periods);
            }
        }
    }
}
