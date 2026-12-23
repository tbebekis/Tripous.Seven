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
/// Set TRIPOUS_AUTH_PROVIDER and TRIPOUS_AUTH_CONNECTION to exercise a server database.
/// </summary>
[Collection("System schema keys")]
public class AuthenticationConcurrencyTests
{
    /// <summary>
    /// Intercepts only the test login's commands. The real provider owns both transactions.
    /// </summary>
    sealed class LoginProvider : SqlProvider
    {
        readonly SqlProvider fInner;
        readonly Action fWrite;

        /// <summary>Schedules a competing write just after password verification.</summary>
        public LoginProvider(SqlProvider Inner, Action Write)
        {
            fInner = Inner;
            fWrite = Write;
        }

        /// <inheritdoc/>
        public override DbServerType ServerType => fInner.ServerType;
        /// <inheritdoc/>
        public override DbProviderFactory Factory => fInner.Factory;
        /// <inheritdoc/>
        public override string NativePrefix => fInner.NativePrefix;
        /// <inheritdoc/>
        public override SqlTransactionContext BeginTransactionContext(DbConnectionInfo ConnectionInfo)
        {
            return fInner.BeginTransactionContext(ConnectionInfo);
        }

        /// <inheritdoc/>
        public override DbCommand CreateCommand(DbTransaction Transaction, string SqlText, SqlParams Params, int CommandTimeout)
        {
            if (SqlText.Contains("set LastLoginAt", StringComparison.OrdinalIgnoreCase))
            {
                fWrite();
            }
            return fInner.CreateCommand(Transaction, SqlText, Params, CommandTimeout);
        }
    }

    /// <summary>Accesses the private store of one isolated login instance.</summary>
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "fStore")]
    static extern ref SqlStore GetStore(AppUserAccounts Accounts);

    /// <summary>Allows installing the interceptor without replacing any global providers.</summary>
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "fProvider")]
    static extern ref SqlProvider GetProvider(SqlStore Store);

    /// <summary>
    /// Exercises password change, administrative reset, level change and deactivation on separate accounts.
    /// </summary>
    [Fact]
    [Trait("Category", "Integration")]
    public void ConcurrentAccountUpdates()
    {
        string Name = "TA" + Guid.NewGuid().ToString("N")[..10];
        string FileName = Path.Combine(Path.GetTempPath(), Name + ".db");
        string Provider = Environment.GetEnvironmentVariable("TRIPOUS_AUTH_PROVIDER");
        DbServerType Server = string.IsNullOrEmpty(Provider) ? DbServerType.Sqlite : Enum.Parse<DbServerType>(Provider);
        DbConnectionInfo Info = new()
        {
            Name = Name,
            DbServerType = Server,
            ConnectionString = Server == DbServerType.Sqlite ? $"Data Source={FileName};Pooling=False;Default Timeout=1"
                : Environment.GetEnvironmentVariable("TRIPOUS_AUTH_CONNECTION") ?? throw new InvalidOperationException("Missing test connection.")
        };
        string Users = DbConfig.SysAppUserTableName;
        SqlStore Store = new(Info);
        bool Created = false;
        try
        {
            Db.Connections.Add(Info);
            DbConfig.SysAppUserTableName = Name;
            Schema Schema = SystemSchema.Register(Name);
            Store.CreateTable(Schema.Versions.Single().Tables.Single(Item => Item.Name == Name).SqlText);
            Created = true;
            AppUserAccounts Writer = new(Info);
            UserContext Admin = new(Writer.CreateFirstAdministrator("owner", "Owner", "Administrator password"));
            const string OldPassword = "Original password";
            const string NewPassword = "Replacement password";
            foreach (string Operation in new[] { "change", "reset", "disable", "level" })
            {
                Writer.CreateUser(Admin, Operation, "Staff", OldPassword);
                string Id = (string)Store.SelectResult($"select Id from {Name} where UserName = :Name", null, new SqlParams().Add("Name", Operation));
                UserContext Staff = new(Writer.FindActiveProfile(Id));
                Action Write = Operation switch
                {
                    "change" => () => Writer.ChangePassword(Staff, OldPassword, NewPassword),
                    "reset" => () => Writer.ResetPassword(Admin, Id, NewPassword),
                    "level" => () => Store.ExecSql($"update {Name} set UserLevelId = :LevelId where Id = :Id",
                        new SqlParams().Add("LevelId", (int)UserLevel.Guest).Add("Id", Id)),
                    _ => () => Store.ExecSql($"update {Name} set IsActive = 0 where Id = :Id", new SqlParams().Add("Id", Id))
                };
                AppUserAccounts Login = new(Info);
                bool Written = false;
                bool Busy = false;
                GetProvider(GetStore(Login)) = new LoginProvider(Info.GetSqlProvider(), () =>
                {
                    try
                    {
                        Write();
                        Written = true;
                    }
                    catch (SqliteException Ex) when (Server == DbServerType.Sqlite && Ex.SqliteErrorCode == 5)
                    {
                        // SQLite's immediate transaction already holds the writer lock.
                        Busy = true;
                    }
                });
                int Calls = 0;
                AppUser Result = Login.Authenticate(Operation, OldPassword, null, (Transaction, Profile) =>
                {
                    Assert.Equal(Id, Profile.Id);
                    Assert.NotNull(Transaction.Connection);
                    Calls++;
                });
                Assert.Equal(Busy ? 1 : 0, Calls);
                if (Busy)
                {
                    Assert.NotNull(Result);
                    Write();
                }
                else
                {
                    Assert.True(Written);
                    Assert.Null(Result);
                    Assert.Equal(0, Convert.ToInt32(Store.SelectResult($@"
select count(*) from {Name}
where Id = :Id and LastLoginAt is not null", null, new SqlParams().Add("Id", Id))));
                }
                if (Operation == "level")
                {
                    Assert.Equal(UserLevel.Guest, Writer.Authenticate(Operation, OldPassword).UserLevel);
                    continue;
                }
                Assert.Null(Writer.Authenticate(Operation, OldPassword));
                Assert.Equal(Operation != "disable", Writer.Authenticate(Operation, NewPassword) != null);
            }
        }
        finally
        {
            DbConfig.SysAppUserTableName = Users;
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
}
