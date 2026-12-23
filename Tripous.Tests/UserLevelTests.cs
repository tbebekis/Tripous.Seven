/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Checks the application user list, lookup and profile edits against the same set of individual levels.
/// </summary>
[Collection("System schema keys")]
public class UserLevelTests
{
    /// <summary>
    /// Checks every account and requirement pair across the registry types.
    /// </summary>
    [Fact]
    public void AccessUsesOneHierarchy()
    {
        Assert.Equal(new[] { 0, 1, 2, 4, 8, 256, 4096 }, Enum.GetValues<UserLevel>().Select(Level => (int)Level));
        foreach (UserLevel Level in Enum.GetValues<UserLevel>())
        {
            AppUser User = new() { UserLevel = Level };
            UserContext Context = new(User);
            UserLevel[] Allowed = Level switch
            {
                UserLevel.God => Enum.GetValues<UserLevel>(),
                UserLevel.Admin => [UserLevel.None, UserLevel.Guest, UserLevel.User, UserLevel.Admin],
                UserLevel.User => [UserLevel.None, UserLevel.Guest, UserLevel.User],
                _ => [UserLevel.None, Level]
            };
            foreach (UserLevel Required in Enum.GetValues<UserLevel>())
            {
                bool Expected = Allowed.Contains(Required);
                Assert.Equal(Expected, new ModuleDef { SecurityLevel = Required }.CanAccess(User));
                Assert.Equal(Expected, new SelectViewDef { SecurityLevel = Required }.CanAccess(User));
                Assert.Equal(Expected, new ConfigPropertyDef { SecurityLevel = Required }.CanAccess(Context));
                Assert.Equal(Expected, new Command(new CommandDef { SecurityLevel = Required }).CanAccess(Context));
            }
        }
        Assert.True(new ModuleDef().CanAccess(null));
        Assert.False(new ModuleDef { SecurityLevel = UserLevel.Guest }.CanAccess(null));
    }

    /// <summary>
    /// Invalid requirements must not leave new or partially updated registrations.
    /// </summary>
    [Theory]
    [InlineData(6)]
    [InlineData(4100)]
    [InlineData(16)]
    [InlineData(-1)]
    public void RejectsInvalidLevels(int Id)
    {
        UserLevel Level = (UserLevel)Id;
        Assert.Throws<InvalidOperationException>(() => new AppUser { UserLevel = Level });
        Assert.Throws<InvalidOperationException>(() => new CommandDef { SecurityLevel = Level });
        Assert.Throws<InvalidOperationException>(() => new ConfigPropertyDef { SecurityLevel = Level });
        Assert.Throws<InvalidOperationException>(() => UserLevels.CanAccess(UserLevel.God, Level));
        Assert.Throws<InvalidOperationException>(() => UserLevels.CanAccess(Level, UserLevel.None));
        string Name = Guid.NewGuid().ToString("N");
        Assert.Throws<InvalidOperationException>(() => DataRegistry.AddModule(Name, SecurityLevel: Level));
        Assert.Null(DataRegistry.Modules.Find(Name));
        Assert.Throws<InvalidOperationException>(() => DataRegistry.AddSelectView(Name, "select 1", SecurityLevel: Level));
        Assert.Null(DataRegistry.SelectViews.Find(Name));
        ModuleDef Module = DataRegistry.AddModule(Name, "Original");
        try
        {
            Assert.Throws<InvalidOperationException>(() => DataRegistry.AddOrUpdateModule(Name, "Changed", SecurityLevel: Level));
            Assert.Equal("Original", Module.TitleKey);
        }
        finally
        {
            DataRegistry.Modules.Remove(Module);
        }
    }

    /// <summary>
    /// Repeated names and None combined with another name can parse to a defined enum value.
    /// </summary>
    [Fact]
    public void RejectsLevelListsAndUnknownIdsInJson()
    {
        foreach (string Text in new[] { "Admin, God", "Admin, Admin", "None, God", "6", "16", "4100" })
        {
            Assert.False(UserLevels.TryParse(Text, out _));
            Assert.Throws<System.Text.Json.JsonException>(() => Json.Deserialize<UserLevel>(Json.Serialize(Text)));
        }
        Assert.Throws<System.Text.Json.JsonException>(() => Json.Deserialize<CommandDef>(@"{""SecurityLevel"":6}"));
        Assert.Throws<System.Text.Json.JsonException>(() => Json.Deserialize<AppUser>(@"{""UserLevel"":""None, God""}"));
        Assert.Equal(UserLevel.Service, Json.Deserialize<UserLevel>("256"));
        Assert.Equal(UserLevel.Admin, UserLevels.Parse("admin"));
        foreach (string Levels in new[] { "null", @"[""User"",""Service""]", @"[""Admin, Admin""]", @"[""4""]" })
        {
            Assert.Throws<System.Text.Json.JsonException>(() => Json.Deserialize<JsonDataModule>(@"{""SecurityLevel"":" + Levels + "}"));
        }
    }

    /// <summary>
    /// Set TRIPOUS_LEVEL_PROVIDER and TRIPOUS_LEVEL_CONNECTION for an external database.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void CheckProvider()
    {
        string Name = "UL" + Guid.NewGuid().ToString("N")[..10];
        string FileName = Path.Combine(Path.GetTempPath(), Name + ".db");
        string Provider = Environment.GetEnvironmentVariable("TRIPOUS_LEVEL_PROVIDER");
        DbServerType Server = string.IsNullOrEmpty(Provider) ? DbServerType.Sqlite : Enum.Parse<DbServerType>(Provider);
        DbConnectionInfo Info = new()
        {
            Name = Name,
            DbServerType = Server,
            ConnectionString = Server == DbServerType.Sqlite ? $"Data Source={FileName};Pooling=False"
                : Environment.GetEnvironmentVariable("TRIPOUS_LEVEL_CONNECTION") ?? throw new InvalidOperationException("Missing test connection.")
        };
        SqlStore Store = new(Info);
        string PreviousTable = DbConfig.SysAppUserTableName;
        LookupDef PreviousCulture = DataRegistry.Lookups.Find("AppUserCulture");
        string PreviousConnection = PreviousCulture?.ConnectionName;
        string PreviousSql = PreviousCulture?.SqlText;
        LookupDef PreviousLevel = DataRegistry.Lookups.Find(nameof(UserLevel));
        ModuleDef Users = null;
        bool Created = false;
        try
        {
            Db.Connections.Add(Info);
            DbConfig.SysAppUserTableName = Name;
            Schema Schema = SystemSchema.Register(Name);
            Store.CreateTable(Schema.Versions.Single().Tables.Single(Item => Item.Name == Name).SqlText);
            Created = true;
            Users = SystemDefs.RegisterAppUsersModule(Name);
            UserContext Actor = new(new AppUser { Id = "U4096", IsActive = true, UserLevel = UserLevel.God });
            CheckLabels(Store, Users, Actor);
            CheckEdits(Users, Actor);
            Store.ExecSql($"update {Name} set UserLevelId = 4100 where Id = 'U4'");
            AppUserAccounts Accounts = new(Info);
            Assert.Throws<InvalidOperationException>(() => Accounts.FindActiveProfile("U4"));
            DataModule Invalid = Users.Create(Actor);
            Assert.True(Invalid.Edit("U4"));
            Invalid.CurrentRow["Phone"] = "789";
            Assert.Throws<InvalidOperationException>(() => Invalid.Commit(true));
            Assert.Throws<InvalidOperationException>(() => Users.Create(Actor).JsonCommit(new JsonDataModule(Invalid)));
            Assert.Equal(4100, Store.Int64Result($"select UserLevelId from {Name} where Id = 'U4'", -1));
        }
        finally
        {
            DbConfig.SysAppUserTableName = PreviousTable;
            if (Users != null)
            {
                DataRegistry.Modules.Remove(Users);
                if (PreviousLevel == null)
                {
                    DataRegistry.Lookups.Remove(DataRegistry.Lookups.Get(nameof(UserLevel)));
                }
                if (PreviousCulture == null)
                {
                    DataRegistry.Lookups.Remove(DataRegistry.Lookups.Get("AppUserCulture"));
                }
                else
                {
                    PreviousCulture.ConnectionName = PreviousConnection;
                    PreviousCulture.SqlText = PreviousSql;
                }
            }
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
            else if (Created)
            {
                Store.ExecSql($"drop table {Name}");
            }
        }
    }

    /// <summary>
    /// Compares the SQL projection with the seven declared levels and the lookup.
    /// </summary>
    static void CheckLabels(SqlStore Store, ModuleDef Users, UserContext Actor)
    {
        Dictionary<string, string> Expected = new();
        List<int> Editable = new();
        LookupSource Lookup = DataRegistry.Lookups.Get(Users.Table.Fields.Get("UserLevelId").LookupSource).Create();
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            foreach (UserLevel Level in Enum.GetValues<UserLevel>())
            {
                int LevelId = (int)Level;
                string Id = $"U{LevelId}";
                Expected.Add(Id, Level.ToString());
                Editable.Add(LevelId);
                Assert.Equal(Level.ToString(), Lookup.FindItem(LevelId)?.DisplayText);
                Store.ExecSql(Context.Transaction, $@"
insert into {DbConfig.SysAppUserTableName} (Id, UserName, Password, Salt, FullName, UserLevelId)
values (:Id, :UserName, 'unused', 'unused', 'Test user', :UserLevelId)",
                    new SqlParams().Add("Id", Id).Add("UserName", Id).Add("UserLevelId", LevelId));
            }
            Context.Commit();
        }
        Assert.Equal(7, Editable.Count);
        Assert.Equal(Editable, Lookup.GetList().Select(Item => (int)Item.Value));
        CheckRemoteLookup(Users, Actor, Lookup.GetList());
        SelectDef Select = Users.SelectList.Get("Default");
        DataModule Module = Users.Create(Actor);
        Module.ListSelect(Select);
        Assert.Equal(7, Module.ListTable.Rows.Count);
        foreach (DataRow Row in Module.ListTable.Rows)
        {
            Assert.Equal(Expected[(string)Row["Id"]], Row["UserLevel"]);
        }
        Assert.Equal(ConditionOp.Contains, Select.FilterDefs.Get("UserLevel").ConditionOp);
        JsonSelectFilters Filters = [new() { Name = "UserLevel", Value = "Admin" }];
        Assert.Contains("U4", Assert.Single(Module.JsonSelectList("Default", Filters, out _).Rows).Data);
        Filters[0].Value = "Adm";
        Assert.Contains("U4", Assert.Single(Module.JsonSelectList("Default", Filters, out _).Rows).Data);
        Filters[0].ConditionOp = nameof(ConditionOp.Equal);
        Filters[0].Value = "Admin";
        Assert.Contains("U4", Assert.Single(Module.JsonSelectList("Default", Filters, out _).Rows).Data);
    }

    /// <summary>
    /// Checks the lookup packet used by remote and web clients.
    /// </summary>
    static void CheckRemoteLookup(ModuleDef Users, UserContext Actor, List<LookupItem> Items)
    {
        RemOp.Initialize();
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "Lookup.GetList" };
        Request.Params["ModuleName"] = Users.Name;
        Request.Params["ReferenceField"] = "UserLevelId";
        RemoteResponse Response = RemoteOperations.Execute(Request, Actor);
        Assert.True(Response.IsSuccess, Response.ErrorText);
        JsonDataTable Packet = Assert.IsType<JsonDataTable>(Response["Table"]);
        Assert.Equal(Items.Count, Packet.Rows.Count);
        for (int Index = 0; Index < Items.Count; Index++)
        {
            Assert.Equal(Items[Index].Value, Packet.Rows[Index].Data[0]);
            Assert.Equal(Items[Index].DisplayText, Packet.Rows[Index].Data[1]);
        }
    }

    /// <summary>
    /// A phone edit preserves the level. Only bootstrap can assign God.
    /// </summary>
    static void CheckEdits(ModuleDef Users, UserContext Actor)
    {
        foreach (int LevelId in new[] { 4, 4096 })
        {
            DataModule Module = Users.Create(Actor);
            string Id = $"U{LevelId}";
            Assert.True(Module.Edit(Id));
            Module.CurrentRow["Phone"] = "123";
            Module.Commit(true);
            Assert.Equal(LevelId, Convert.ToInt32(Module.CurrentRow["UserLevelId"]));
            Assert.True(Module.Edit(Id));
            Module.CurrentRow["Phone"] = "456";
            Users.Create(Actor).JsonCommit(new JsonDataModule(Module));
            DataModule Reloaded = Users.Create(Actor);
            Assert.True(Reloaded.Edit(Id));
            Assert.Equal("456", Reloaded.CurrentRow["Phone"]);
            Assert.Equal(LevelId, Convert.ToInt32(Reloaded.CurrentRow["UserLevelId"]));
            Reloaded.CurrentRow["UserLevelId"] = LevelId == 4 ? 4096 : 4;
            Assert.Throws<UnauthorizedAccessException>(() => Reloaded.Commit(true));
        }
    }
}
