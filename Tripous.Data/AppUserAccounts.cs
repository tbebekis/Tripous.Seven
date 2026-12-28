/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Handles application account provisioning and credential checks on the database host.
/// Returned user profiles contain no authentication material.
/// </summary>
public class AppUserAccounts
{
    // ● private fields
    const int fPasswordIterations = 600_000;
    const string fFirstAdministratorId = "4878EC77-9C62-4958-990D-DE29FB1E5B63";
    readonly SqlStore fStore;
    readonly string fTableName;
    readonly int fCommandTimeout;

    // ● private
    /// <summary>
    /// Creates a provider command in the supplied transaction without using SqlStore diagnostics.
    /// </summary>
    DbCommand CreateCommand(SqlTransactionContext Context, string Sql, SqlParams Params = null)
    {
        return CreateCommand(Context.Transaction, Sql, Params);
    }
    /// <summary>
    /// Creates a private account command for a caller-owned transaction.
    /// </summary>
    DbCommand CreateCommand(DbTransaction Transaction, string Sql, SqlParams Params = null)
    {
        // Credential parameters must stay out of SqlStore diagnostic logs and exception metadata.
        return fStore.Provider.CreateCommand(Transaction, Sql, Params ?? new(), fCommandTimeout);
    }
    /// <summary>
    /// Reads the active account, verifies the password when requested, and records a successful sign-in.
    /// Returns null when the account cannot be signed in.
    /// </summary>
    AppUser ReadActiveUser(string UserName, string Password, string CultureCode, bool VerifyPassword,
        Action<DbTransaction, AppUser> BeforeCommit = null)
    {
        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            AppUser User;
            string OldHash = null;
            string OldSalt = null;
            string Columns = "Id, UserName, FullName, UserLevelId, CultureCode";
            if (VerifyPassword)
                Columns += ", Password, Salt";

            using (DbCommand Command = CreateCommand(Context, $@"
select {Columns}
from {fTableName}
where UserName = :UserName
    and (IsActive is not null and IsActive <> 0)",
                new SqlParams().Add("UserName", UserName)))
            using (DbDataReader Reader = Command.ExecuteReader())
            {
                if (!Reader.Read())
                    return null;

                if (VerifyPassword)
                {
                    OldHash = Reader.GetString(5);
                    OldSalt = Reader.GetString(6);
                    if (!Sec.VerifyPassword(Password, OldHash, OldSalt, fPasswordIterations))
                    {
                        return null;
                    }
                }

                User = new()
                {
                    Id = Reader.GetString(0),
                    UserName = Reader.GetString(1),
                    FullName = Reader.GetString(2),
                    UserLevel = UserLevels.FromId(Reader.GetValue(3)),
                    CultureCode = string.IsNullOrWhiteSpace(CultureCode) ? (Reader.IsDBNull(4) ? null : Reader.GetString(4)) : CultureCode,
                    IsActive = true,
                    LastLoginAt = DateTime.UtcNow,
                };
            }

            SqlParams Params = new SqlParams().Add("LastLoginAt", User.LastLoginAt).Add("Id", User.Id)
                .Add("LevelId", (int)User.UserLevel);
            string UpdateSql = $@"
update {fTableName}
set LastLoginAt = :LastLoginAt
where Id = :Id and UserLevelId = :LevelId
    and (IsActive is not null and IsActive <> 0)";
            if (VerifyPassword)
            {
                // A password change or reset may have committed since verification.
                UpdateSql += @"
    and Password = :OldHash
    and Salt = :OldSalt";
                Params.Add("OldHash", OldHash).Add("OldSalt", OldSalt);
            }

            using (DbCommand Command = CreateCommand(Context, UpdateSql, Params))
            {
                if (Command.ExecuteNonQuery() != 1)
                    return null;
            }

            BeforeCommit?.Invoke(Context.Transaction, User);
            Context.Commit();
            return User;
        }
    }

    // ● constructor
    /// <summary>
    /// Uses the supplied connection to manage application accounts.
    /// </summary>
    public AppUserAccounts(DbConnectionInfo Connection)
    {
        ArgumentNullException.ThrowIfNull(Connection);
        fTableName = DbConfig.SysAppUserTableName;
        DataTableDef.ValidateIdentifier(fTableName);
        fStore = new(Connection);
        fCommandTimeout = Connection.CommandTimeoutSeconds;
    }

    // ● public
    /// <summary>
    /// Returns whether an account has already been provisioned.
    /// </summary>
    public bool HasUsers() => Convert.ToInt64(fStore.SelectResult($"select count(*) from {fTableName}", 0)) > 0;
    /// <summary>
    /// Loads the active profile for an authenticated account ID without recording a login.
    /// </summary>
    public AppUser FindActiveProfile(string Id)
    {
        return FindActiveProfile(Id, null);
    }
    /// <summary>
    /// Reloads the active account with the culture captured at sign-in.
    /// Null reads the profile preference. An empty value preserves a session without a culture.
    /// </summary>
    public AppUser FindActiveProfile(string Id, string SessionCultureCode)
    {
        if (string.IsNullOrWhiteSpace(Id))
        {
            return null;
        }

        string SqlText = $@"
            select Id, UserName, FullName, UserLevelId, CultureCode
            from {fTableName}
            where Id = :Id and (IsActive is not null and IsActive <> 0)";
        using (DataTable tblUsers = fStore.Select(SqlText, new SqlParams().Add("Id", Id)))
        {
            if (tblUsers.Rows.Count != 1)
            {
                return null;
            }

            DataRow Row = tblUsers.Rows[0];
            return new AppUser
            {
                Id = Row.Field<string>("Id"),
                UserName = Row.Field<string>("UserName"),
                FullName = Row.Field<string>("FullName"),
                UserLevel = UserLevels.FromId(Row["UserLevelId"]),
                CultureCode = SessionCultureCode == null
                    ? Row.Field<string>("CultureCode")
                    : (SessionCultureCode.Length == 0 ? null : SessionCultureCode),
                IsActive = true,
            };
        }
    }
    /// <summary>
    /// Creates and signs in the first account with God privileges. The account table must be empty.
    /// A stable bootstrap ID prevents two concurrent first runs from creating separate accounts.
    /// </summary>
    public AppUser CreateFirstAdministrator(string UserName, string FullName, string Password)
    {
        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            AppUser User = CreateFirstAdministrator(Context.Transaction, UserName, FullName, Password);
            Context.Commit();
            return User;
        }
    }
    /// <summary>
    /// Creates the first administrator without committing the caller's transaction.
    /// </summary>
    public AppUser CreateFirstAdministrator(DbTransaction Transaction, string UserName, string FullName, string Password)
    {
        ArgumentNullException.ThrowIfNull(Transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(UserName);
        ArgumentException.ThrowIfNullOrWhiteSpace(FullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(Password);
        UserName = UserName.Trim();
        FullName = FullName.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(UserName.Length, 64);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(FullName.Length, 96);

        string Salt = Sec.CreateSalt();
        string Hash = Sec.HashPassword(Password, Salt, fPasswordIterations);
        AppUser User = new()
        {
            Id = fFirstAdministratorId,
            UserName = UserName,
            FullName = FullName,
            UserLevel = UserLevel.God,
            CultureCode = "en-US",
            IsActive = true,
            LastLoginAt = DateTime.UtcNow,
        };

        using (DbCommand Check = CreateCommand(Transaction, $"select count(*) from {fTableName}"))
        {
            if (Convert.ToInt64(Check.ExecuteScalar()) != 0)
            {
                throw new InvalidOperationException("The first administrator can only be created in an empty account table.");
            }
        }

        SqlParams Params = new SqlParams().Add("Id", User.Id).Add("UserName", User.UserName).Add("FullName", User.FullName)
            .Add("Password", Hash).Add("Salt", Salt).Add("UserLevelId", (int)User.UserLevel)
            .Add("CultureCode", User.CultureCode).Add("LastLoginAt", User.LastLoginAt)
            .Add("PasswordChangedAt", User.LastLoginAt);
        using (DbCommand Insert = CreateCommand(Transaction,
            $@"
insert into {fTableName} (Id, UserName, FullName, Password, Salt, UserLevelId, CultureCode,
    LastLoginAt, PasswordChangedAt, IsActive)
values (:Id, :UserName, :FullName, :Password, :Salt, :UserLevelId, :CultureCode,
    :LastLoginAt, :PasswordChangedAt, 1)", Params))
        {
            Insert.ExecuteNonQuery();
        }
        return User;
    }
    /// <summary>
    /// Creates an active standard account on behalf of an administrator.
    /// </summary>
    public void CreateUser(UserContext Context, string UserName, string FullName, string Password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(UserName);
        ArgumentException.ThrowIfNullOrWhiteSpace(FullName);
        ArgumentException.ThrowIfNullOrWhiteSpace(Password);
        UserName = UserName.Trim();
        FullName = FullName.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(UserName.Length, 64);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(FullName.Length, 96);

        AppUser Actor = Context?.CurrentUser;
        if (Actor?.IsActive != true || !(Actor.IsAdmin || Actor.IsGod))
        {
            throw new UnauthorizedAccessException("Only an active administrator or God user can create an account.");
        }

        string Salt = Sec.CreateSalt();
        string Hash = Sec.HashPassword(Password, Salt, fPasswordIterations);
        using (SqlTransactionContext Transaction = fStore.BeginTransactionContext())
        {
            using (DbCommand Check = CreateCommand(Transaction,
                $@"
select UserLevelId
from {fTableName}
where Id = :Id
    and (IsActive is not null and IsActive <> 0)",
                new SqlParams().Add("Id", Actor.Id)))
            {
                UserLevel Level = UserLevels.FromId(Check.ExecuteScalar() ?? 0);
                if (!UserLevels.CanAccess(Level, UserLevel.Admin))
                {
                    throw new UnauthorizedAccessException("Only an active administrator or God user can create an account.");
                }
            }

            string SqlText = $@"
                insert into {fTableName} (Id, UserName, FullName, Password, Salt, UserLevelId, CultureCode, PasswordChangedAt, IsActive)
                values (:Id, :UserName, :FullName, :Password, :Salt, :UserLevelId, :CultureCode, :PasswordChangedAt, 1)";
            SqlParams Params = new SqlParams().Add("Id", Guid.NewGuid().ToString("D"))
                .Add("UserName", UserName).Add("FullName", FullName).Add("Password", Hash)
                .Add("Salt", Salt).Add("UserLevelId", (int)UserLevel.User).Add("CultureCode", Actor.CultureCode ?? "en-US")
                .Add("PasswordChangedAt", DateTime.UtcNow);
            using (DbCommand Insert = CreateCommand(Transaction, SqlText, Params))
            {
                Insert.ExecuteNonQuery();
            }
            Transaction.Commit();
        }
    }

    /// <summary>
    /// Returns the active profile after a successful password check and records the login.
    /// The optional culture overrides the stored preference for this session only.
    /// </summary>
    public AppUser Authenticate(string UserName, string Password, string CultureCode = null)
    {
        return Authenticate(UserName, Password, CultureCode, null);
    }
    /// <summary>
    /// Runs BeforeCommit after the guarded login update, in the same transaction.
    /// Throw to roll back the login. Publish session tokens only after this method returns successfully.
    /// </summary>
    public AppUser Authenticate(string UserName, string Password, string CultureCode,
        Action<DbTransaction, AppUser> BeforeCommit)
    {
        if (string.IsNullOrWhiteSpace(UserName) || string.IsNullOrEmpty(Password))
        {
            return null;
        }

        return ReadActiveUser(UserName.Trim(), Password, CultureCode, VerifyPassword: true, BeforeCommit: BeforeCommit);
    }
    /// <summary>
    /// Changes the signed-in account password after verifying its current password.
    /// </summary>
    public void ChangePassword(UserContext UserContext, string CurrentPassword, string NewPassword)
    {
        ChangePassword(UserContext, CurrentPassword, NewPassword, null);
    }
    /// <summary>
    /// Changes credentials and runs the supplied application action before committing the transaction.
    /// </summary>
    public void ChangePassword(UserContext UserContext, string CurrentPassword, string NewPassword, Action<DbTransaction, string> BeforeCommit)
    {
        ArgumentException.ThrowIfNullOrEmpty(CurrentPassword);
        ArgumentException.ThrowIfNullOrWhiteSpace(NewPassword);
        string UserId = UserContext?.CurrentUser?.Id;
        if (string.IsNullOrWhiteSpace(UserId))
        {
            throw new UnauthorizedAccessException("An active account is required.");
        }

        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            string OldHash;
            string OldSalt;
            string SelectSql = $@"
select Password, Salt, UserLevelId
from {fTableName}
where Id = :Id
    and (IsActive is not null and IsActive <> 0)
";
            using (DbCommand Command = CreateCommand(Context, SelectSql, new SqlParams().Add("Id", UserId)))
            using (DbDataReader Reader = Command.ExecuteReader())
            {
                if (!Reader.Read())
                {
                    throw new UnauthorizedAccessException("An active account is required.");
                }

                UserLevels.FromId(Reader.GetValue(2));
                OldHash = Reader.GetString(0);
                OldSalt = Reader.GetString(1);
            }

            if (!Sec.VerifyPassword(CurrentPassword, OldHash, OldSalt, fPasswordIterations))
            {
                throw new UnauthorizedAccessException("The current password is incorrect.");
            }

            string Salt = Sec.CreateSalt();
            string Hash = Sec.HashPassword(NewPassword, Salt, fPasswordIterations);
            SqlParams Params = new SqlParams()
                .Add("Id", UserId)
                .Add("Hash", Hash)
                .Add("Salt", Salt)
                .Add("PasswordChangedAt", DateTime.UtcNow)
                .Add("OldHash", OldHash)
                .Add("OldSalt", OldSalt);
            string UpdateSql = $@"
update {fTableName}
set Password = :Hash,
    Salt = :Salt,
    PasswordChangedAt = :PasswordChangedAt
where Id = :Id
    and (IsActive is not null and IsActive <> 0)
    and Password = :OldHash
    and Salt = :OldSalt
";
            using (DbCommand Command = CreateCommand(Context, UpdateSql, Params))
            {
                if (Command.ExecuteNonQuery() != 1)
                {
                    throw new UnauthorizedAccessException("The account or its password has changed. Sign in again.");
                }
            }

            BeforeCommit?.Invoke(Context.Transaction, UserId);
            Context.Commit();
        }
    }
    /// <summary>
    /// Sets an account password on behalf of an active administrator or God user.
    /// The acting account's privileges are read from the database.
    /// </summary>
    public void ResetPassword(UserContext UserContext, string UserId, string NewPassword)
    {
        ResetPassword(UserContext, UserId, NewPassword, null);
    }
    /// <summary>
    /// Changes credentials and runs the supplied application action before committing the transaction.
    /// </summary>
    public void ResetPassword(UserContext UserContext, string UserId, string NewPassword, Action<DbTransaction, string> BeforeCommit)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(UserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(NewPassword);
        AppUser Actor = UserContext?.CurrentUser;
        if (Actor == null || string.IsNullOrWhiteSpace(Actor.Id) || !(Actor.IsAdmin || Actor.IsGod))
            throw new UnauthorizedAccessException("Only an administrator or God user can change another account's password.");

        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            UserLevel ActorLevel;
            using (DbCommand Check = CreateCommand(Context,
                $@"
select UserLevelId
from {fTableName}
where Id = :Id
    and (IsActive is not null and IsActive <> 0)",
                new SqlParams().Add("Id", Actor.Id)))
            {
                ActorLevel = UserLevels.FromId(Check.ExecuteScalar() ?? 0);
                if (!UserLevels.CanAccess(ActorLevel, UserLevel.Admin))
                    throw new UnauthorizedAccessException("Only an active administrator or God user can change another account's password.");
            }

            using (DbCommand Check = CreateCommand(Context,
                $"select UserLevelId from {fTableName} where Id = :Id",
                new SqlParams().Add("Id", UserId)))
            {
                UserLevel Level = UserLevels.FromId(Check.ExecuteScalar() ?? 0);
                if (Level == UserLevel.God && ActorLevel != UserLevel.God)
                {
                    throw new UnauthorizedAccessException("Only a God user can reset a God account's password.");
                }
            }

            string Salt = Sec.CreateSalt();
            string Hash = Sec.HashPassword(NewPassword, Salt, fPasswordIterations);
            SqlParams Params = new SqlParams().Add("Id", UserId).Add("Password", Hash).Add("Salt", Salt)
                .Add("PasswordChangedAt", DateTime.UtcNow);
            using (DbCommand Update = CreateCommand(Context,
                $@"
update {fTableName}
set Password = :Password, Salt = :Salt, PasswordChangedAt = :PasswordChangedAt
where Id = :Id", Params))
            {
                if (Update.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("The selected application user no longer exists.");
            }
            BeforeCommit?.Invoke(Context.Transaction, UserId);
            Context.Commit();
        }
    }

#if DEBUG
    /// <summary>
    /// Signs in the named active development user, or the sole active user when no name is supplied.
    /// </summary>
    public AppUser SignInForDevelopment(string UserName)
    {
        if (string.IsNullOrWhiteSpace(UserName))
        {
            using (DataTable Users = fStore.Select(fStore.ApplyRowLimit($@"
select UserName
from {fTableName}
where (IsActive is not null and IsActive <> 0)", 2)))
            {
                if (Users.Rows.Count != 1)
                    return null;
                UserName = Users.Rows[0].Field<string>("UserName");
            }
        }
        return ReadActiveUser(UserName.Trim(), null, null, VerifyPassword: false);
    }
#endif
}
