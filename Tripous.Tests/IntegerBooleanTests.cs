/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Tests integer Boolean semantics in isolation. Set TRIPOUS_BOOLEAN_PROVIDER and
/// TRIPOUS_BOOLEAN_CONNECTION to use a disposable server database instead of SQLite.
/// </summary>
[Collection("System schema keys")]
public class IntegerBooleanTests
{
    /// <summary>
    /// Checks nulls, numeric widths and text used by filter controls.
    /// </summary>
    [Fact]
    public void ReadsIntegerValuesWithoutNarrowing()
    {
        Assert.False(Sys.ToBoolean(null));
        Assert.False(Sys.ToBoolean(DBNull.Value));
        Assert.False(Sys.ToBoolean(0));
        Assert.False(Sys.ToBoolean("false"));
        Assert.True(Sys.ToBoolean("-1"));
        Assert.True(Sys.ToBoolean(2m));
        Assert.True(Sys.ToBoolean(long.MinValue));
        Assert.True(Sys.ToBoolean(ulong.MaxValue));
        Assert.Throws<FormatException>(() => Sys.ToBoolean("invalid"));
    }

    /// <summary>
    /// The Boolean predicate must be grouped, including when negated.
    /// An ordinary integer still compares its original bound parameter.
    /// </summary>
    [Fact]
    public void OnlyBooleanFiltersUseLogicalEquality()
    {
        SqlFilterDefs Filters = new();
        Filters.Add("Enabled", FilterDataType: DataFieldType.Boolean).Value = 0;
        Filters.Add("Other", FilterDataType: DataFieldType.Boolean, BoolOp: BoolOp.AndNot).Value = -1;
        Filters.Add("Number", FilterDataType: DataFieldType.Integer).Value = 2;
        SqlParams Params = new();
        string Sql = SqlWhereFilterFormatter.FormatParameterized(Filters, Params, "");
        Assert.Equal($"(Enabled is null or Enabled = 0) and not (Other is not null and Other <> 0) and (Number = {SqlProvider.GlobalPrefix}Filter1)", Sql);
        Assert.Equal(2, Assert.Single(Params.Items).Value);
    }

    /// <summary>
    /// Uses uniquely named tables and restores shared names even on failure.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void CheckProvider()
    {
        string Name = "TB" + Guid.NewGuid().ToString("N")[..10];
        string FileName = Path.Combine(Path.GetTempPath(), Name + ".db");
        string Provider = Environment.GetEnvironmentVariable("TRIPOUS_BOOLEAN_PROVIDER");
        DbServerType Server = string.IsNullOrEmpty(Provider) ? DbServerType.Sqlite : Enum.Parse<DbServerType>(Provider);
        DbConnectionInfo Info = new()
        {
            Name = Name,
            DbServerType = Server,
            ConnectionString = Server == DbServerType.Sqlite ? $"Data Source={FileName};Pooling=False"
                : Environment.GetEnvironmentVariable("TRIPOUS_BOOLEAN_CONNECTION") ?? throw new InvalidOperationException("Missing test connection.")
        };
        string Users = DbConfig.SysAppUserTableName;
        string Languages = DbConfig.SysLangTableName;
        string Resources = DbConfig.SysStrResTableName;
        Stack<string> Created = new();
        SqlStore Store = new(Info);
        try
        {
            Db.Connections.Add(Info);
            DbConfig.SysAppUserTableName = Name + "U";
            DbConfig.SysLangTableName = Name + "L";
            DbConfig.SysStrResTableName = Name + "R";
            Schema Schema = SystemSchema.Register(Name);
            foreach (SchemaItem Item in Schema.Versions.Single().Tables.Where(Item => Item.Name.StartsWith(Name, StringComparison.Ordinal)))
            {
                Store.CreateTable(Item.SqlText);
                Created.Push(Item.Name);
            }
            CheckFilters(Store, Name);
            CheckProfiles(Store, Info);
        }
        finally
        {
            DbConfig.SysAppUserTableName = Users;
            DbConfig.SysLangTableName = Languages;
            DbConfig.SysStrResTableName = Resources;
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
            else
            {
                foreach (string Table in Created)
                {
                    Store.ExecSql($"drop table {Table}");
                }
            }
        }
    }

    /// <summary>
    /// Adds a nullable projection to the five rows so NULL can be tested on required schema fields.
    /// </summary>
    static void CheckFilters(SqlStore Store, string Name)
    {
        string Table = DbConfig.SysLangTableName;
        int[] Values = [0, 0, 1, 2, -1];
        for (int I = 0; I < Values.Length; I++)
        {
            Store.ExecSql($@"
insert into {Table} (Id, Code, Name, CultureName, IsActive, IsDefault)
values (:Id, :Code, :Name, :Culture, :Active, :Preferred)",
                new SqlParams().Add("Id", $"L{I}").Add("Code", $"C{I}").Add("Name", $"Language{I}")
                    .Add("Culture", $"lang{I}").Add("Active", Values[I]).Add("Preferred", I == 4 ? -1 : 0));
        }
        SelectDef Select = new()
        {
            Name = "Flags",
            SqlText = $@"
select Id, case when Id = 'L0' then null else IsActive end as Enabled
from {Table}
order by Id"
        };
        Select.AddFilter("Enabled", FilterDataType: DataFieldType.Boolean);
        SelectViewDef Definition = new() { Name = "Flags", Select = Select, ConnectionName = Name };
        SelectView View = Definition.Create();
        using (DataTable tblAll = View.Execute())
        {
            Assert.Equal(5, tblAll.Rows.Count);
        }
        foreach (int Input in new[] { 0, 1, 2, -1 })
        {
            using (DataTable tblFlags = View.ExecuteFiltered([new JsonSelectFilter { Name = "Enabled", Value = Input }]))
            {
                string[] Expected = Input == 0 ? ["L0", "L1"] : ["L2", "L3", "L4"];
                Assert.Equal(Expected, tblFlags.Rows.Cast<DataRow>().Select(Row => Row[0].ToString()));
            }
        }
        ResourceTranslationService.Save(Store, "L4", "Hello", "Preferred");
        SysStrResLocalizer Localizer = new(Store);
        Assert.Equal("Preferred", Localizer.GetResources("missing")["Hello"]);
        using (DataTable tblResources = ResourceTranslationService.Load(Store))
        {
            Assert.Equal(4, tblResources.Columns.Count);
            Assert.Equal("Language4", tblResources.Columns[1].Caption);
        }
    }

    /// <summary>
    /// Exercises the account, lookup, JSON list and profile write paths.
    /// </summary>
    static void CheckProfiles(SqlStore Store, DbConnectionInfo Info)
    {
        const string Password = "Profile test password";
        AppUserAccounts Accounts = new(Info);
        AppUser God = Accounts.CreateFirstAdministrator("owner", "Owner", Password);
        UserContext Actor = new(God);
        Accounts.CreateUser(Actor, "staff", "Staff", Password);
        string Id = Accounts.Authenticate("staff", Password).Id;
        LookupDef Previous = DataRegistry.Lookups.Find("AppUserCulture");
        string PreviousConnection = Previous?.ConnectionName;
        string PreviousSql = Previous?.SqlText;
        ModuleDef Users = SystemDefs.RegisterAppUsersModule(Info.Name);
        try
        {
            using (DataTable tblLookup = Store.Select(DataRegistry.Lookups.Get("AppUserCulture").SqlText))
            {
                Assert.Equal(3, tblLookup.Rows.Count);
                Assert.Equal("lang4", tblLookup.Rows[0][0]);
            }
            DataModule Module = Users.Create(Actor);
            foreach (int Active in new[] { 2, -1, 0, 1 })
            {
                Assert.True(Module.Edit(Id));
                Module.CurrentRow["IsActive"] = Active;
                Module.Commit(true);
                Assert.Equal(Active, Convert.ToInt32(Module.CurrentRow["IsActive"]));
                Assert.Equal(Active != 0, Accounts.Authenticate("staff", Password) != null);
                Assert.Equal(Active != 0, Accounts.FindActiveProfile(Id) != null);
                JsonSelectFilters Filters = [new() { Name = "IsActive", Value = true }];
                Assert.Equal(Active == 0 ? 1 : 2, Users.Create(Actor).JsonSelectList("Default", Filters, out _).Rows.Count);
            }
            Assert.True(Module.Edit(Id));
            Module.CurrentRow["UserLevelId"] = 16;
            JsonDataModule InvalidPacket = new(Module);
            Assert.Throws<InvalidOperationException>(() => Users.Create(Actor).JsonCommit(InvalidPacket));
            Module.Cancel();
            foreach (int Invalid in new[] { 16, 18, -1 })
            {
                Assert.True(Module.Edit(Id));
                Module.CurrentRow["UserLevelId"] = Invalid;
                Assert.Throws<InvalidOperationException>(() => Module.Commit(true));
                Module.Cancel();
            }
            Assert.True(Module.Edit(Id));
            UserLevel Levels = UserLevel.Admin | UserLevel.User;
            Module.CurrentRow["UserLevelId"] = (int)Levels;
            Module.Commit(true);
            Assert.Equal(Levels, Accounts.FindActiveProfile(Id).UserLevel);
        }
        finally
        {
            DataRegistry.Modules.Remove(Users);
            LookupDef Lookup = DataRegistry.Lookups.Get("AppUserCulture");
            if (Previous == null)
            {
                DataRegistry.Lookups.Remove(Lookup);
            }
            else
            {
                Lookup.ConnectionName = PreviousConnection;
                Lookup.SqlText = PreviousSql;
            }
        }
    }
}
