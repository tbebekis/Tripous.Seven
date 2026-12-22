/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

using System.Runtime.CompilerServices;

namespace Tripous.Tests;

/// <summary>
/// Checks the application user list, lookup and profile edits against the same set of masks.
/// </summary>
[Collection("System schema keys")]
public class UserLevelTests
{
    /// <summary>
    /// Exercises the size guard without extending the production enum.
    /// </summary>
    [UnsafeAccessor(UnsafeAccessorKind.StaticMethod, Name = "BuildLevels")]
    static extern IReadOnlyList<(UserLevel Value, string Text)> BuildLevels(UserLevelLookupSource Source, UserLevel[] Values);

    /// <summary>
    /// Only distinct single bits count toward the limit.
    /// </summary>
    [Fact]
    public void LimitsIndividualFlags()
    {
        UserLevel[] Bits = Enumerable.Range(0, 10).Select(Index => (UserLevel)(1 << Index)).ToArray();
        Assert.Equal(1024, BuildLevels(null, [.. Bits, UserLevel.None, UserLevel.Admin, UserLevel.Admin | UserLevel.User]).Count);
        Assert.Throws<InvalidOperationException>(() => BuildLevels(null, [.. Bits, UserLevel.God]));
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
    /// Compares the SQL projection with the standard flags display and the editable subset.
    /// </summary>
    static void CheckLabels(SqlStore Store, ModuleDef Users, UserContext Actor)
    {
        Dictionary<string, string> Expected = new();
        List<int> Editable = new();
        LookupSource Lookup = DataRegistry.Lookups.Get(Users.Table.Fields.Get("UserLevelId").LookupSource).Create();
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            for (int Index = 0; Index < 64; Index++)
            {
                // The first four flags are contiguous. Service and God occupy bits 8 and 12.
                int Mask = (Index & 15) | ((Index & 16) << 4) | ((Index & 32) << 7);
                string Id = $"U{Mask}";
                string Label = ((UserLevel)Mask).ToString();
                Expected.Add(Id, Label);
                if (Mask <= (int)UserLevel.God)
                {
                    Editable.Add(Mask);
                    Assert.Equal(Label, Lookup.FindItem(Mask)?.DisplayText);
                }
                else
                {
                    Assert.Null(Lookup.FindItem(Mask));
                }
                Store.ExecSql(Context.Transaction, $@"
insert into {DbConfig.SysAppUserTableName} (Id, UserName, Password, Salt, FullName, UserLevelId)
values (:Id, :UserName, 'unused', 'unused', 'Test user', :UserLevelId)",
                    new SqlParams().Add("Id", Id).Add("UserName", Id).Add("UserLevelId", Mask));
            }
            Context.Commit();
        }
        Assert.Equal(33, Editable.Count);
        Assert.Equal(Editable, Lookup.GetList().Select(Item => (int)Item.Value));
        CheckRemoteLookup(Users, Actor, Lookup.GetList());
        SelectDef Select = Users.SelectList.Get("Default");
        DataModule Module = Users.Create(Actor);
        Module.ListSelect(Select);
        Assert.Equal(64, Module.ListTable.Rows.Count);
        foreach (DataRow Row in Module.ListTable.Rows)
        {
            Assert.Equal(Expected[(string)Row["Id"]], Row["UserLevel"]);
        }
        Assert.Equal(ConditionOp.Contains, Select.FilterDefs.Get("UserLevel").ConditionOp);
        JsonSelectFilters Filters = [new() { Name = "UserLevel", Value = "Admin" }];
        Assert.Equal(32, Module.JsonSelectList("Default", Filters, out _).Rows.Count);
        Filters[0].Value = "Adm";
        Assert.Equal(32, Module.JsonSelectList("Default", Filters, out _).Rows.Count);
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
    /// A phone edit must preserve a stored mask even when it is absent from the lookup.
    /// </summary>
    static void CheckEdits(ModuleDef Users, UserContext Actor)
    {
        foreach (int Mask in new[] { 6, 4096, 4100 })
        {
            DataModule Module = Users.Create(Actor);
            string Id = $"U{Mask}";
            Assert.True(Module.Edit(Id));
            Module.CurrentRow["Phone"] = "123";
            Module.Commit(true);
            Assert.Equal(Mask, Convert.ToInt32(Module.CurrentRow["UserLevelId"]));
            Assert.True(Module.Edit(Id));
            Module.CurrentRow["Phone"] = "456";
            Users.Create(Actor).JsonCommit(new JsonDataModule(Module));
            DataModule Reloaded = Users.Create(Actor);
            Assert.True(Reloaded.Edit(Id));
            Assert.Equal("456", Reloaded.CurrentRow["Phone"]);
            Assert.Equal(Mask, Convert.ToInt32(Reloaded.CurrentRow["UserLevelId"]));
            Reloaded.CurrentRow["UserLevelId"] = Mask == 6 ? 4100 : 6;
            Assert.Throws<UnauthorizedAccessException>(() => Reloaded.Commit(true));
        }
    }
}
