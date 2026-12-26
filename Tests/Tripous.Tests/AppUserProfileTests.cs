/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Exercises the boundary between profile edits and account operations on SQLite.
/// </summary>
[Collection("Database registry")]
public sealed class AppUserProfileTests : IDisposable
{
    const string Password = "Initial test password";
    readonly string fPath = Path.Combine(Path.GetTempPath(), $"profile-{Guid.NewGuid():N}.db");
    readonly DbConnectionInfo fConnection;
    readonly AppUserAccounts fAccounts;
    readonly SqlStore fStore;
    readonly Schema fSchema;
    readonly ModuleDef fUsers;
    readonly UserContext fAdmin;

    /// <summary>
    /// Creates an isolated account store without connection pooling.
    /// </summary>
    public AppUserProfileTests()
    {
        fConnection = new DbConnectionInfo
        {
            Name = Guid.NewGuid().ToString(),
            ConnectionString = $"Data Source={fPath};Pooling=False"
        };
        Db.Connections.Add(fConnection);
        fSchema = SystemSchema.Register(fConnection.Name);
        fSchema.Execute();
        fAccounts = new AppUserAccounts(fConnection);
        fStore = new SqlStore(fConnection);
        fAdmin = new UserContext(fAccounts.CreateFirstAdministrator("admin", "Administrator", Password));
        fUsers = SystemDefs.RegisterAppUsersModule(fConnection.Name);
    }

    /// <summary>
    /// Removes test registrations and the temporary database.
    /// </summary>
    public void Dispose()
    {
        DataRegistry.Modules.Remove(fUsers);
        Schemas.List.Remove(fSchema);
        Db.Connections.Remove(fConnection.Name);
        File.Delete(fPath);
    }

    /// <summary>
    /// Old combinations cannot authenticate or authorize privileged writes through a cached session.
    /// </summary>
    [Theory]
    [InlineData(4100)]
    [InlineData(6)]
    [InlineData(16)]
    public void InvalidStoredLevelRejectsAccountOperations(int Id)
    {
        fStore.ExecSql("update SYS_APP_USER set UserLevelId = :LevelId", new SqlParams().Add("LevelId", Id));
        Assert.Throws<InvalidOperationException>(() => fAccounts.Authenticate("admin", Password));
        Assert.Throws<InvalidOperationException>(() => fAccounts.FindActiveProfile(fAdmin.CurrentUser.Id));
        Assert.Throws<InvalidOperationException>(() => fAccounts.CreateUser(fAdmin, "staff", "Staff", Password));
        Assert.Throws<InvalidOperationException>(() => fAccounts.ChangePassword(fAdmin, Password, "replacement"));
        Assert.Throws<InvalidOperationException>(() => fAccounts.ResetPassword(fAdmin, fAdmin.CurrentUser.Id, "replacement"));
        Assert.Equal(Id, fStore.Int64Result("select UserLevelId from SYS_APP_USER", -1));
    }

    /// <summary>
    /// Reads the persisted timestamp independently of the profile being edited.
    /// </summary>
    object PasswordTime()
    {
        return fStore.SelectResult("select PasswordChangedAt from SYS_APP_USER where UserName = 'admin'");
    }

    /// <summary>
    /// Checks login, account creation, failed updates, successful updates and transactional rollback.
    /// </summary>
    [Fact]
    public void PasswordTimeTracksOnlySuccessfulAssignments()
    {
        object Created = PasswordTime();
        Assert.NotEqual(DBNull.Value, Created);
        Assert.Equal("el-GR", fAccounts.Authenticate("admin", Password, "el-GR").CultureCode);
        Assert.Equal("en-US", fAccounts.Authenticate("admin", Password).CultureCode);
        Assert.Equal(Created, PasswordTime());
        fAccounts.CreateUser(fAdmin, "staff", "Staff", Password);
        Assert.Equal(1L, fStore.SelectResult(@"
select count(*) from SYS_APP_USER where UserName = 'staff' and PasswordChangedAt is not null"));
        fStore.ExecSql("update SYS_APP_USER set PasswordChangedAt = null where UserName = 'admin'");
        Assert.NotNull(fAccounts.Authenticate("admin", Password));
        Assert.Throws<UnauthorizedAccessException>(() => fAccounts.ChangePassword(fAdmin, "wrong", "replacement"));
        Assert.Throws<InvalidOperationException>(() => fAccounts.ChangePassword(fAdmin, Password, "replacement", (Transaction, Id) =>
        {
            throw new InvalidOperationException("Rollback change");
        }));
        Assert.Equal(DBNull.Value, PasswordTime());
        fAccounts.ChangePassword(fAdmin, Password, "replacement");
        Assert.NotEqual(DBNull.Value, PasswordTime());
        fStore.ExecSql("update SYS_APP_USER set PasswordChangedAt = '2000-01-01' where UserName = 'admin'");
        object Before = PasswordTime();
        Assert.Throws<InvalidOperationException>(() => fAccounts.ResetPassword(fAdmin, fAdmin.CurrentUser.Id, Password, (Transaction, Id) =>
        {
            throw new InvalidOperationException("Rollback reset");
        }));
        Assert.Equal(Before, PasswordTime());
        Assert.NotNull(fAccounts.Authenticate("admin", "replacement"));
        fAccounts.ResetPassword(fAdmin, fAdmin.CurrentUser.Id, Password);
        Assert.NotEqual(Before, PasswordTime());
        Assert.NotEqual(DBNull.Value, PasswordTime());
    }

    /// <summary>
    /// Uses other connections between Edit and Commit and verifies the session snapshot.
    /// </summary>
    [Fact]
    public void ProfileCommitPreservesConcurrentAccountWrites()
    {
        string Id = fAdmin.CurrentUser.Id;
        fStore.ExecSql("update SYS_APP_USER set LastLoginAt = null, PasswordChangedAt = null");
        DataModule Module = fUsers.Create(fAdmin);
        Assert.True(Module.Edit(Id));
        AppUser Session = fAccounts.Authenticate("admin", Password, "el-GR");
        fAccounts.ResetPassword(fAdmin, Id, "replacement");
        object Login = fStore.SelectResult("select LastLoginAt from SYS_APP_USER");
        object Changed = PasswordTime();
        Assert.NotEqual(DBNull.Value, Login);
        Assert.NotEqual(DBNull.Value, Changed);
        Module.CurrentRow["Phone"] = "123";
        Module.CurrentRow["CultureCode"] = "fr-FR";
        Module.Commit(true);
        Assert.Equal(Login, fStore.SelectResult("select LastLoginAt from SYS_APP_USER"));
        Assert.Equal(Changed, PasswordTime());
        Assert.Equal("el-GR", fAccounts.FindActiveProfile(Id, Session.CultureCode).CultureCode);
        Assert.Null(fAccounts.FindActiveProfile(Id, string.Empty).CultureCode);
        Assert.Equal("fr-FR", fAccounts.Authenticate("admin", "replacement").CultureCode);
    }

    /// <summary>
    /// Rejects local edits even if the caller bypasses the user interface.
    /// </summary>
    [Fact]
    public void AccountFieldsRejectLocalChanges()
    {
        foreach (string Name in new[] { "UserName", "PasswordChangedAt", "LastLoginAt" })
        {
            FieldDef Field = fUsers.Table.Fields.Get(Name);
            Assert.True(Field.IsReadOnlyUI && Field.IsNoInsertOrUpdate);
            DataModule Module = fUsers.Create(fAdmin);
            Assert.True(Module.Edit(fAdmin.CurrentUser.Id));
            Module.CurrentRow[Name] = Name == "UserName" ? "another" : DBNull.Value;
            Assert.Throws<InvalidOperationException>(() => Module.Commit(true));
        }
    }

    /// <summary>
    /// Validates column positions before applying only the seven editable profile values.
    /// </summary>
    [Fact]
    public void ProfilePacketRequiresServerShapeAndIgnoresAccountFields()
    {
        fAccounts.CreateUser(fAdmin, "staff", "Staff", Password);
        string Id = fAccounts.Authenticate("staff", Password).Id;
        DataModule Client = fUsers.Create(fAdmin);
        Assert.True(Client.Edit(Id));
        DataRow Row = Client.CurrentRow;
        Row["FullName"] = "Updated";
        Row["UserLevelId"] = (int)UserLevel.Admin;
        Row["CultureCode"] = "el-GR";
        Row["Email"] = "staff@example.com";
        Row["Phone"] = "123";
        Row["IsActive"] = 0;
        Row["Remarks"] = "Notes";
        JsonDataModule Packet = new(Client);
        JsonDataTable Table = Packet.Tables.Single();
        Packet.Name = "Other";
        Assert.Throws<ArgumentException>(() => fUsers.Create(fAdmin).JsonCommit(Packet));
        Packet.Name = Client.Name.ToLowerInvariant();
        Table.Name = Table.Name.ToLowerInvariant();
        Table.Columns.Reverse();
        Assert.Throws<ArgumentException>(() => fUsers.Create(fAdmin).JsonCommit(Packet));
        Table.Columns.Reverse();
        JsonDataColumn Last = Table.Columns.Last();
        Table.Columns.Remove(Last);
        Assert.Throws<ArgumentException>(() => fUsers.Create(fAdmin).JsonCommit(Packet));
        Table.Columns.Add(Last);
        object[] Data = Table.Rows.Single().Data;
        Data[Row.Table.Columns["UserName"].Ordinal] = "changed";
        Data[Row.Table.Columns["LastLoginAt"].Ordinal] = null;
        Data[Row.Table.Columns["PasswordChangedAt"].Ordinal] = null;
        fUsers.Create(fAdmin).JsonCommit(Packet);
        Client = fUsers.Create(fAdmin);
        Assert.True(Client.Edit(Id));
        Assert.Equal("staff", Client.CurrentRow["UserName"]);
        foreach (string Name in new[] { "FullName", "UserLevelId", "CultureCode", "Email", "Phone",
            "IsActive", "Remarks", "LastLoginAt", "PasswordChangedAt" })
        {
            Assert.Equal(Row[Name], Client.CurrentRow[Name]);
        }
    }
}
