/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

using Tripous.Data.Logging;

namespace Tripous.Tests;

/// <summary>
/// Tests schema and version registration.
/// </summary>
[Collection("Database registry")]
public class SchemaTests
{
    // ● public types
    /// <summary>
    /// A second definition that deliberately uses the system version number.
    /// </summary>
    public class ConflictingVersion : SchemaVersionDef
    {
        /// <summary>Populates the version.</summary>
        protected override void RegisterInternal(SchemaVersion Version) { }
        /// <summary>Gets the version number.</summary>
        public override int VersionNumber => 1;
    }
    /// <summary>
    /// A definition with an invalid version number.
    /// </summary>
    public class InvalidVersion : SchemaVersionDef
    {
        /// <summary>Populates the version.</summary>
        protected override void RegisterInternal(SchemaVersion Version) { }
        /// <summary>Gets the invalid version number.</summary>
        public override int VersionNumber => 0;
    }

    // ● public
    /// <summary>
    /// Schema and version definitions can be checked without registration or database access.
    /// </summary>
    [Fact]
    public void SchemaChecksItsVersionsAndItems()
    {
        Assert.Throws<InvalidOperationException>(() => new InvalidVersion().CheckDescriptor());
        Schema Schema = new() { Domain = "Application", ConnectionName = "Default" };
        SchemaVersion Version = Schema.FindOrAdd(1);
        Version.Tables.Add(new SchemaItem { Name = "Customer" });
        Assert.Throws<ArgumentException>(() => Schema.CheckDescriptor());
        Version.Tables[0].SqlText = "CREATE TABLE Customer (Id integer)";
        Schema.CheckDescriptor();
        Schema.Versions.Add(new SchemaVersion { Version = 1 });
        Assert.Throws<InvalidOperationException>(() => Schema.CheckDescriptor());
    }
    /// <summary>
    /// The initial system schema creates the number series, languages and resources.
    /// </summary>
    [Fact]
    public void ExecutesSystemSchema()
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-system-schema-{Guid.NewGuid():N}.db");
        string Name = $"system-{Guid.NewGuid():N}";
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        try
        {
            Db.Connections.Add(Info);
            Schema Schema = SystemSchema.Register(Name);
            SqlStore Store = new(Info);
            Assert.Same(Schema, SystemSchema.Register(Name.ToUpperInvariant()));
            Assert.Equal(7, Assert.Single(Schema.Versions).Tables.Count);
            Assert.Throws<InvalidOperationException>(() => new ConflictingVersion().Register(Schema));
            Schema.Execute();
            Schema.Execute();
            Assert.True(Store.TableExists("SYS_INI"));
            Assert.True(Store.TableExists("SYS_NUMBER_SERIES"));
            Assert.True(Store.TableExists("SYS_LANG"));
            Assert.True(Store.TableExists("SYS_STR_RES"));
            Assert.True(Store.TableExists("SYS_APP_USER"));
            Assert.True(Store.TableExists("SYS_CONFIG"));
            Assert.True(Store.TableExists("SYS_LOG"));
            CheckSystemDefs(Name, Store);
            CheckApplicationAccounts(Info, Store);
            using (DataTable Companies = Store.Select("SELECT Id, Code, Name FROM SYS_COMPANY"))
            {
                DataRow Company = Assert.Single(Companies.Rows.Cast<DataRow>());
                Assert.Equal(SystemSchema.DefaultCompanyId, Company["Id"]);
                Assert.Equal("001", Company["Code"]);
                Assert.Equal("DEFAULT", Company["Name"]);
            }
            Store.ExecSql("INSERT INTO SYS_CONFIG (Id, ScopeId, OwnerKey, Name) VALUES ('C1', 0, 'SYSTEM', 'Test')");
            Assert.Throws<SqliteException>(() => Store.ExecSql("INSERT INTO SYS_CONFIG (Id, ScopeId, OwnerKey, Name) VALUES ('C2', 0, 'SYSTEM', 'Test')"));
            Assert.Throws<SqliteException>(() => Store.ExecSql("INSERT INTO SYS_CONFIG (Id, ScopeId, OwnerKey, Name, ModifiedBy) VALUES ('C3', 0, 'SYSTEM', 'Other', 'Missing')"));
            Assert.Equal(1, new DbIni(Info).ReadInteger($"Database.Version.{Name}.System", -1));
            CheckLocalizedResources(Store);
            CheckLanguageDescriptor(Name);
            Store.ExecSql("INSERT INTO SYS_NUMBER_SERIES (Id, Code, Name, Pattern) VALUES ('1', 'A', 'Alpha', '{XXXX}')");
            DataRow Row = Store.Select("SELECT ResetPeriodId, NextNumber, IsActive FROM SYS_NUMBER_SERIES").Rows[0];
            Assert.Equal(0L, Convert.ToInt64(Row[0]));
            Assert.Equal(1L, Convert.ToInt64(Row[1]));
            Assert.Equal(1L, Convert.ToInt64(Row[2]));
            CheckNumberSeriesResetPeriod(Name, Store);
            Assert.Throws<SqliteException>(() => Store.ExecSql("INSERT INTO SYS_NUMBER_SERIES (Id, Code, Name, Pattern) VALUES ('2', 'A', 'Other', '{XXXX}')"));
        }
        finally
        {
            Schema Registered = Schemas.Find("System", Name);
            if (Registered != null)
                Schemas.List.Remove(Registered);
            Db.Connections.Remove(Name);
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
    }

    static void CheckApplicationAccounts(DbConnectionInfo Connection, SqlStore Store)
    {
        AppUserAccounts Accounts = new(Connection);
        const string Password = " Test account password! ";
        Assert.False(Accounts.HasUsers());
        AppUser Admin = Accounts.CreateFirstAdministrator("demo-admin", "Demo Administrator", Password);
        Assert.True(Accounts.HasUsers());
        Assert.True(Admin.IsGod);
        Assert.Empty(Admin.Properties);
        Assert.Throws<InvalidOperationException>(() => Accounts.CreateFirstAdministrator("another-admin", "Another", Password));
        Assert.Null(Accounts.Authenticate(Admin.UserName, Password.Trim()));
        Assert.Null(Accounts.Authenticate("missing", Password));

        AppUser User = Accounts.Authenticate(Admin.UserName, Password, "el-GR");
        Assert.NotNull(User);
        Assert.Equal(Admin.Id, User.Id);
        Assert.Equal("el-GR", User.CultureCode);
        Assert.Empty(User.Properties);
        Assert.NotEqual(Password, Store.SelectResult("SELECT Password FROM SYS_APP_USER", ""));
        string OriginalSalt = Assert.IsType<string>(Store.SelectResult("SELECT Salt FROM SYS_APP_USER", ""));
        Assert.NotEmpty(OriginalSalt);
#if DEBUG
        Assert.Equal(Admin.Id, Accounts.SignInForDevelopment(null).Id);
        Assert.Null(Accounts.SignInForDevelopment("missing"));
#endif
        Store.ExecSql("INSERT INTO SYS_APP_USER (Id, UserName, Password, Salt, FullName, UserLevelId) SELECT 'admin-2', 'admin-2', Password, Salt, 'Second administrator', :UserLevelId FROM SYS_APP_USER WHERE Id = :Id",
            new SqlParams().Add("UserLevelId", (int)UserLevel.Admin).Add("Id", Admin.Id));
        AppUser SecondAdmin = Accounts.Authenticate("admin-2", Password);
        const string ChangedPassword = "Replacement password";
        Assert.Throws<UnauthorizedAccessException>(() => Accounts.ResetPassword(null, Admin.Id, ChangedPassword));
        Assert.Throws<UnauthorizedAccessException>(() => Accounts.ResetPassword(new UserContext(SecondAdmin), Admin.Id, ChangedPassword));
        Accounts.ResetPassword(new UserContext(Admin), Admin.Id, ChangedPassword);
        Assert.Null(Accounts.Authenticate(Admin.UserName, Password));
        Assert.NotNull(Accounts.Authenticate(Admin.UserName, ChangedPassword));
        Assert.NotEqual(OriginalSalt, Store.SelectResult("SELECT Salt FROM SYS_APP_USER WHERE UserName = 'demo-admin'", ""));
        Accounts.ResetPassword(new UserContext(Admin), SecondAdmin.Id, ChangedPassword);
        Assert.NotNull(Accounts.Authenticate(SecondAdmin.UserName, ChangedPassword));
        CheckAccountActivation(Connection.Name, Accounts, Admin, SecondAdmin, ChangedPassword);
        Store.ExecSql("UPDATE SYS_APP_USER SET IsActive = 0");
        Assert.Throws<UnauthorizedAccessException>(() => Accounts.ResetPassword(new UserContext(SecondAdmin), Admin.Id, Password));
        Assert.Null(Accounts.Authenticate(Admin.UserName, ChangedPassword));
#if DEBUG
        Assert.Null(Accounts.SignInForDevelopment(Admin.UserName));
#endif
    }

    /// <summary>
    /// Verifies profile edits preserve the bootstrap God and allow account activation changes.
    /// </summary>
    static void CheckAccountActivation(string ConnectionName, AppUserAccounts Accounts, AppUser God, AppUser Admin, string Password)
    {
        ModuleDef Users = SystemDefs.RegisterAppUsersModule(ConnectionName);
        try
        {
            DataModule GodModule = Users.Create(new UserContext(God));
            JsonSelectFilters GodFilter = [new() { Name = "UserLevel", Value = nameof(UserLevel.God) }];
            JsonDataTable GodList = GodModule.JsonSelectList("Default", GodFilter, out _);
            Assert.Contains(nameof(UserLevel.God), Assert.Single(GodList.Rows).Data);
            Assert.False(GodModule.ListTable.Columns.Contains("UserLevelId"));
            Assert.False(GodModule.ListTable.Columns.Contains("Password"));
            Assert.False(GodModule.ListTable.Columns.Contains("Salt"));
            Assert.True(GodModule.Edit(God.Id));
            GodModule.CurrentRow["IsActive"] = 0;
            Assert.Throws<UnauthorizedAccessException>(() => GodModule.Commit(true));
            GodModule.CurrentRow["IsActive"] = 1;
            GodModule.CurrentRow["UserLevelId"] = (int)UserLevel.Admin;
            Assert.Throws<UnauthorizedAccessException>(() => GodModule.Commit(true));
            GodModule.Cancel();

            Assert.True(GodModule.Edit(Admin.Id));
            GodModule.CurrentRow["UserLevelId"] = (int)UserLevel.God;
            Assert.Throws<UnauthorizedAccessException>(() => GodModule.Commit(true));

            DataModule AdminModule = Users.Create(new UserContext(Admin));
            Assert.True(AdminModule.Edit(Admin.Id));
            AdminModule.CurrentRow["IsActive"] = 0;
            Assert.Throws<UnauthorizedAccessException>(() => AdminModule.Commit(true));

            GodModule.CurrentRow["UserLevelId"] = (int)UserLevel.Admin;
            GodModule.CurrentRow["IsActive"] = 0;
            GodModule.Commit(true);
            Assert.Null(Accounts.Authenticate(Admin.UserName, Password));
            GodModule.CurrentRow["IsActive"] = 1;
            GodModule.CurrentRow["CultureCode"] = "el-GR";
            GodModule.Commit(true);
            Assert.Equal("el-GR", Accounts.Authenticate(Admin.UserName, Password)?.CultureCode);
        }
        finally
        {
            DataRegistry.Modules.Remove(Users);
        }
    }

    static void CheckSystemDefs(string Name, SqlStore Store)
    {
        UserContext Admin = new(new AppUser { UserLevel = UserLevel.Admin });
        Assert.Null(DataRegistry.Modules.Find("SysLog"));
        Assert.Null(DataRegistry.Modules.Find("SysAppUsers"));
        ModuleDef Log = SystemDefs.RegisterSysLogModule(Name);
        ModuleDef Users = null;
        try
        {
            Users = SystemDefs.RegisterAppUsersModule(Name);
            Assert.Same(Log, DataRegistry.Modules.Get("SysLog"));
            Assert.Same(Users, DataRegistry.Modules.Get("SysAppUsers"));
            Store.ExecSql(@"
INSERT INTO SYS_LANG (Id, Code, Name, CultureName, IsActive)
VALUES ('lookup-el', 'EL', 'Greek', 'el-GR', 1),
       ('lookup-de', 'DE', 'German', 'de-DE', 0),
       ('lookup-null', 'NL', 'Null', null, 1),
       ('lookup-empty', 'EM', 'Empty', '', 1),
       ('lookup-space', 'SP', 'Spaces', '   ', 1)");
            FieldDef CultureField = Users.Table.Fields.Get("CultureCode");
            LookupSource Cultures = DataRegistry.Lookups.Get(CultureField.LookupSource).Create();
            Assert.Equal("Greek", Cultures.FindItem("el-GR").ToString());
            Assert.Null(Cultures.FindItem("de-DE"));
            Assert.True(Cultures.FindItem(null).IsNullItem);
            using (DataTable tblCultures = Store.Select(DataRegistry.Lookups.Get(CultureField.LookupSource).SqlText))
            {
                Assert.Equal("el-GR", Assert.Single(tblCultures.Rows.Cast<DataRow>())["CultureName"]);
            }
            Store.ExecSql("DELETE FROM SYS_LANG WHERE Id LIKE 'lookup-%'");
            using (DataTable Credentials = Store.Select("SELECT Password, Salt FROM SYS_APP_USER WHERE 1 = 0"))
            {
                Assert.True(Credentials.Columns.Contains("Password"));
                Assert.True(Credentials.Columns.Contains("Salt"));
            }

            Assert.Throws<UnauthorizedAccessException>(() => Log.Create());
            Assert.Throws<UnauthorizedAccessException>(() => Users.Create());
            Assert.False(Users.CanAccess(new AppUser { UserLevel = UserLevel.User }));
            Assert.True(Users.CanAccess(Admin.CurrentUser));
            Assert.True(Users.CanAccess(new AppUser { UserLevel = UserLevel.God }));

            var Entry = new Tripous.Logging.LogEntry(new string('x', 550), "test", "event", Tripous.Logging.LogLevel.Error,
                new InvalidOperationException("Test exception"), "Test log", new Dictionary<string, object> { ["Code"] = 42 });
            DbLogListener Listener = new(Name);
            Listener.ProcessLog(Entry);
            Listener.ProcessLog(new Tripous.Logging.LogEntry("other", "", "", Tripous.Logging.LogLevel.Info, null, "Another entry"));

            using (DataTable tblLog = Store.Select(@"SELECT Id, LogTime, LogUser, LogHost, LogSource,
                LogScope, LogEventId, LogDayOfMonth, LogMessage FROM SYS_LOG ORDER BY LogTime"))
            {
                DataRow Row = Assert.Single(tblLog.Rows.Cast<DataRow>(), Item => Equals(Item["Id"], Entry.Id));
                Assert.Equal(Entry.TimeStampText, Row["LogTime"]);
                Assert.Equal(Entry.User, Row["LogUser"]);
                Assert.Equal(Entry.Host, Row["LogHost"]);
                Assert.Equal(Entry.ScopeId, Row["LogScope"]);
                Assert.Equal(Entry.EventId, Row["LogEventId"]);
                Assert.Equal(Entry.TimeStamp.Day, Convert.ToInt32(Row["LogDayOfMonth"]));
                Assert.Equal(new string('x', 512), Row["LogSource"]);
                string Message = Assert.IsType<string>(Row["LogMessage"]);
                Assert.Contains("Test log", Message);
                Assert.Contains("42", Message);
                Assert.Contains("Test exception", Message);
            }

            SysLogDataModule LogModule = Assert.IsType<SysLogDataModule>(Log.Create(Admin));
            JsonSelectFilters Filters = [new() { Name = "LogTime", Value = Entry.TimeStampText, Value2 = Entry.TimeStampText },
                new() { Name = "Level", Value = "Error" }, new() { Name = "Scope", Value = Entry.ScopeId },
                new() { Name = "Year", Value = Entry.TimeStamp.Year }, new() { Name = "Month", Value = Entry.TimeStamp.Month },
                new() { Name = "DayOfMonth", Value = Entry.TimeStamp.Day },
                new() { Name = "Host", Value = Entry.Host },
                new() { Name = "Source", Value = new string('x', 512) }];
            JsonDataTable Result = LogModule.JsonSelectList("Default", Filters, out _);
            Assert.Equal(Entry.Id, Assert.Single(Result.Rows).Data[0]);
            Assert.True(LogModule.Edit(Entry.Id));
            Assert.Contains("Test log", Assert.IsType<string>(LogModule.CurrentRow["LogMessage"]));

            SysAppUserDataModule UserModule = Assert.IsType<SysAppUserDataModule>(Users.Create(Admin));
            Assert.False(UserModule.ItemTable.Columns.Contains("Password"));
            Assert.False(UserModule.ItemTable.Columns.Contains("Salt"));
            Assert.Throws<NotSupportedException>(() => UserModule.Insert());
        }
        finally
        {
            if (Users != null)
                DataRegistry.Modules.Remove(Users);
            DataRegistry.Modules.Remove(Log);
        }
    }

    /// <summary>
    /// Checks the named editor and the local and remote reset-period filters.
    /// </summary>
    static void CheckNumberSeriesResetPeriod(string Name, SqlStore Store)
    {
        Store.ExecSql(@"
INSERT INTO SYS_NUMBER_SERIES (Id, Code, Name, Pattern, ResetPeriodId)
VALUES ('2', 'M', 'Monthly', '{YYYY}-{MM}-{XXXX}', 4)");
        ModuleDef Definition = SystemDefs.RegisterNumberSeriesModule(Name);
        try
        {
            FieldDef Field = Definition.Table.Fields.Get("ResetPeriodId");
            LookupSource Lookup = DataRegistry.Lookups.Get(Field.LookupSource).Create();
            Assert.Equal(nameof(ResetPeriod.Month), Lookup.FindItem((int)ResetPeriod.Month).ToString());

            UserContext Admin = new(new AppUser { UserLevel = UserLevel.Admin });
            DataModule Series = Definition.Create(Admin);
            SelectDef Select = Definition.SelectList[0];
            SqlFilterDefs Filters = new();
            SqlFilterDef Period = Filters.Add("ResetPeriod", FilterDataType: DataFieldType.String);
            Period.Value = nameof(ResetPeriod.Week);
            Assert.Equal(0, Series.ListSelect(Select, Filters));
            Period.Value = nameof(ResetPeriod.Month);
            Assert.Equal(1, Series.ListSelect(Select, Filters));
            Assert.Equal("Month", Series.ListTable.Rows[0]["ResetPeriod"]);
            Assert.False(Series.ListTable.Columns.Contains("ResetPeriodId"));

            JsonSelectFilters RemoteFilters = [new() { Name = "ResetPeriod", Value = nameof(ResetPeriod.Month) }];
            JsonDataTable Result = Series.JsonSelectList("Default", RemoteFilters, out _);
            Assert.Contains("Month", Assert.Single(Result.Rows).Data);
        }
        finally
        {
            DataRegistry.Modules.Remove(Definition);
        }
    }

    /// <summary>
    /// Verifies the shared language editor flags and list filters sent to clients.
    /// </summary>
    static void CheckLanguageDescriptor(string Name)
    {
        ModuleDef Definition = SystemDefs.RegisterLanguagesModule(Name);
        try
        {
            DataModule Languages = Definition.Create(new UserContext(new AppUser { UserLevel = UserLevel.Admin }));
            Languages.Insert();
            Languages.CurrentRow["Code"] = "FR";
            Languages.CurrentRow["Name"] = "French";
            Languages.CurrentRow["CultureName"] = "fr-FR";
            Languages.Commit(true);

            JsonDataModule Item = Languages.JsonEdit(Convert.ToString(Languages.Id));
            JsonDataColumn Code = Assert.Single(Assert.Single(Item.Tables).Columns, Column => Column.Name == "Code");
            Assert.True(((FieldFlags)Code.Flags).HasFlag(FieldFlags.ReadOnlyEdit));
            Assert.False(((FieldFlags)Code.Flags).HasFlag(FieldFlags.ReadOnlyUI));
            Assert.Equal(new[] { "Name", "Code", "CultureName", "IsActive", "IsDefault" },
                Definition.SelectList[0].FilterDefs.Select(Filter => Filter.Name));

            JsonSelectFilters Filters = [new() { Name = "CultureName", Value = "fr-FR" },
                new() { Name = "IsActive", Value = true }];
            JsonDataTable Result = Languages.JsonSelectList("Default", Filters, out _);
            Assert.Contains("FR", Assert.Single(Result.Rows).Data);
        }
        finally
        {
            DataRegistry.Modules.Remove(Definition);
        }
    }

    static void CheckLocalizedResources(SqlStore Store)
    {
        Store.ExecSql("INSERT INTO SYS_LANG (Id, Code, Name) VALUES ('E', 'EN', 'English'), ('G', 'EL', 'Greek')");
        SysStrResLocalizer Localizer = new(Store);
        SysStrResLocalizer Other = new(Store) { AutoInsertMissingKeys = false };
        Assert.Equal("No write", Other.GetText("G", "NoWrite", "No write"));
        Other.AutoInsertMissingKeys = true;
        Assert.Equal("Customer Name", Localizer.GetText("G", "Customer__Name", "Customer Name"));
        Assert.Equal("Customer Name", Other.GetText("G", "Customer__Name", "Ignored"));
        Assert.Equal(1L, Store.Select("SELECT COUNT(*) FROM SYS_STR_RES WHERE LanguageId = 'E' AND ResKey = 'Customer__Name'").Rows[0][0]);
        Store.ExecSql("INSERT INTO SYS_STR_RES (Id, LanguageId, ResKey, ResValue) VALUES ('R', 'G', 'Customer__Name', 'Όνομα πελάτη')");
        Localizer.MarkDirty();
        Assert.Equal("Όνομα πελάτη", Localizer.GetText("G", "customer__name", "Fallback"));
        Localizer.AutoInsertMissingKeys = false;
        Assert.Equal("Default", Localizer.GetText("G", "Disabled", "Default"));
        Assert.Empty(Store.Select("SELECT Id FROM SYS_STR_RES WHERE ResKey = 'Disabled'").Rows);
        using (DataTable Translations = ResourceTranslationService.Load(Store))
        {
            DataRow Entry = Assert.Single(Translations.Rows.Cast<DataRow>());
            DataColumn English = Assert.Single(Translations.Columns.Cast<DataColumn>(), Column => Column.Caption == "English");
            DataColumn Greek = Assert.Single(Translations.Columns.Cast<DataColumn>(), Column => Column.Caption == "Greek");
            Assert.True(English.ReadOnly);
            Assert.False(Greek.ReadOnly);
            Assert.Equal("Όνομα πελάτη", Entry[Greek]);
        }
        ResourceTranslationService.Save(Store, "G", "Customer__Name", "Νέα μετάφραση");
        Localizer.MarkDirty();
        Assert.Equal("Νέα μετάφραση", Localizer.GetText("G", "Customer__Name", "Fallback"));
        ResourceTranslationService.Save(Store, "G", "NewKey", "New translation");
        Assert.Equal("New translation", Store.SelectResult("SELECT ResValue FROM SYS_STR_RES WHERE ResKey = 'NewKey'", ""));
        ResourceTranslationService.Save(Store, "G", "NewKey", "");
        Assert.Equal(0L, Convert.ToInt64(Store.SelectResult("SELECT COUNT(*) FROM SYS_STR_RES WHERE ResKey = 'NewKey'", -1)));
        ResourceTranslationService.DeleteResourceKey(Store, "Customer__Name");
        Assert.Equal(0L, Convert.ToInt64(Store.SelectResult("SELECT COUNT(*) FROM SYS_STR_RES WHERE ResKey = 'Customer__Name'", -1)));
    }
    /// <summary>
    /// Schemas are matched by domain and connection without case distinction.
    /// </summary>
    [Fact]
    public void FindsRegisteredSchemaAndVersion()
    {
        string Domain = $"test-{Guid.NewGuid():N}";
        Schema Schema = Schemas.FindOrAdd(Domain, "Default");
        try
        {
            Assert.Same(Schema, Schemas.FindOrAdd(Domain.ToUpperInvariant(), "DEFAULT"));
            Assert.Null(Schemas.Find(Domain, "missing"));
            SchemaVersion Version = Schema.FindOrAdd(1);
            Assert.Same(Version, Schema.FindOrAdd(1));
            Assert.Null(Schema.Find(2));
            Assert.Single(Schema.Versions);
        }
        finally
        {
            Schemas.List.Remove(Schema);
        }
    }
    /// <summary>
    /// All three statement lists expand portable types and preserve quoted data.
    /// </summary>
    [Fact]
    public void ExpandsTypePlaceholdersInAllStatementLists()
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-schema-{Guid.NewGuid():N}.db");
        string Name = $"test-{Guid.NewGuid():N}";
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        try
        {
            Db.Connections.Add(Info);
            Schema Schema = new() { Domain = "Application", ConnectionName = Name };
            SchemaVersion Version = Schema.FindOrAdd(1);
            Version.StatementsBefore.Add("CREATE TABLE Customer (Id @INT64 @NOT_NULL PRIMARY KEY)");
            Version.Statements.Add("ALTER TABLE Customer ADD Remarks @NVARCHAR(200) @NULL");
            Version.StatementsAfter.Add(@"INSERT INTO Customer (Id, Remarks)
                VALUES (CAST('42' AS @INT64), '@NVARCHAR(200) @NULL')");

            Schema.Execute();

            SqlStore Store = new(Info);
            Assert.Equal(1L, Store.Int64Result(@"SELECT COUNT(*) FROM Customer
                WHERE Id = 42 AND Remarks = '@NVARCHAR(200) @NULL'", -1));
        }
        finally
        {
            Db.Connections.Remove(Name);
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
        }
    }
    /// <summary>
    /// Statements can use tables and views and roll back with them on SQLite.
    /// </summary>
    [Fact]
    public void ExecutesStatementsBeforeFirstCommit()
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-schema-{Guid.NewGuid():N}.db");
        string Name = $"test-{Guid.NewGuid():N}";
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        try
        {
            Db.Connections.Add(Info);
            Schema Schema = new() { Domain = "Application", ConnectionName = Name };
            SchemaVersion Version = Schema.FindOrAdd(1);
            Version.Tables.Add(new SchemaItem { Name = "Customer", SqlText = "CREATE TABLE Customer (Id integer PRIMARY KEY)" });
            Version.Views.Add(new SchemaItem { Name = "CustomerView", SqlText = "CREATE VIEW CustomerView AS SELECT CAST(Id AS @INT64) AS Id FROM Customer" });
            Version.Statements.Add("INSERT INTO Customer VALUES (1)");
            Version.Statements.Add("INSERT INTO Customer SELECT Id + 1 FROM CustomerView");
            Version.StatementsAfter.Add("INSERT INTO Customer VALUES (3)");
            Version.Statements.Add("INVALID SQL");

            SqliteException Error = Assert.Throws<SqliteException>(() => Schema.Execute());
            Assert.Equal("Statement before first commit", Error.Data["Schema.Operation"]);
            SqlStore Store = new(Info);
            Assert.False(Store.TableExists("Customer"));

            Version.Statements.Remove("INVALID SQL");
            Schema.Execute();
            Assert.Equal(3L, Store.Int64Result("SELECT COUNT(*) FROM CustomerView", -1));
        }
        finally
        {
            Db.Connections.Remove(Name);
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
    }
    /// <summary>
    /// A failed second phase leaves the version pending and allows a retry.
    /// </summary>
    [Fact]
    public void ExecutesVersionsAndRetriesFailedSecondPhase()
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-schema-{Guid.NewGuid():N}.db");
        string Name = $"test-{Guid.NewGuid():N}";
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        try
        {
            Db.Connections.Add(Info);
            Schema Schema = new() { Domain = "Application", ConnectionName = Name };
            SchemaVersion Version = Schema.FindOrAdd(1);
            Version.Tables.Add(new SchemaItem { Name = "Customer", SqlText = "CREATE TABLE Customer (Id @NVARCHAR(40) @NOT_NULL PRIMARY KEY)" });
            Version.StatementsAfter.Add("INVALID SQL");
            SqliteException Error = Assert.Throws<SqliteException>(() => Schema.Execute());
            Assert.Equal("Application", Error.Data["Schema.Domain"]);
            Assert.Equal(Name, Error.Data["Schema.Connection"]);
            Assert.Equal(1, Error.Data["Schema.Version"]);
            Assert.Equal("Subsequent structural statements", Error.Data["Schema.Phase"]);
            Assert.Equal("Statement after", Error.Data["Schema.Operation"]);
            Assert.Equal("INVALID SQL", Error.Data["Schema.SqlText"]);
            Assert.NotNull(Error.Data["Schema.Recovery"]);
            DbIni Ini = new(Info);
            string Entry = $"Database.Version.{Name}.Application";
            Assert.Equal(-1, Ini.ReadInteger(Entry, -1));
            Assert.True(new SqlStore(Info).TableExists("Customer"));
            Version.StatementsAfter.Clear();
            Version.StatementsAfter.Add("CREATE INDEX IX_Customer_Id ON Customer (Id)");
            Schema.Execute();
            Assert.Equal(1, Ini.ReadInteger(Entry, -1));
            Schema.Execute();
            Assert.Equal(1, Ini.ReadInteger(Entry, -1));
        }
        finally
        {
            Db.Connections.Remove(Name);
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
    }

    /// <summary>
    /// Executes both forms of key through the schema executor and verifies SQLite rowid behavior.
    /// </summary>
    [Fact]
    public void SqliteGeneratesIntegerKeysAndPreservesStringKeys()
    {
        string FilePath = Path.Combine(Path.GetTempPath(), $"tripous-keys-{Guid.NewGuid():N}.db");
        string Name = $"keys-{Guid.NewGuid():N}";
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        try
        {
            Db.Connections.Add(Info);
            Schema Schema = new() { Domain = "Keys", ConnectionName = Name };
            SchemaVersion Version = Schema.FindOrAdd(1);
            Version.Tables.Add(new SchemaItem
            {
                Name = "Customer",
                SqlText = "CREATE TABLE Customer (Id INTEGER @AUTO_INC @NOT_NULL @PRIMARY_KEY)"
            });
            Version.Tables.Add(new SchemaItem
            {
                Name = "Product",
                SqlText = "CREATE TABLE Product (Id @NVARCHAR(40) @NOT_NULL @PRIMARY_KEY)"
            });
            Version.Statements.Add("INSERT INTO Customer DEFAULT VALUES");
            Version.Statements.Add("INSERT INTO Customer DEFAULT VALUES");
            Version.StatementsAfter.Add("INSERT INTO Product VALUES ('A01')");
            Schema.Execute();

            SqlStore Store = new(Info);
            Assert.Equal(2L, Store.Int64Result("SELECT MAX(Id) FROM Customer", -1));
            Assert.Equal(1L, Store.Int64Result("SELECT pk FROM pragma_table_info('Customer') WHERE name = 'Id'", -1));
            Assert.Equal(0L, Store.Int64Result("SELECT COUNT(*) FROM sqlite_master WHERE name = 'sqlite_sequence'", -1));
            Assert.Equal("A01", Store.SelectResult("SELECT Id FROM Product"));
            Assert.Throws<SqliteException>(() => Store.ExecSql("INSERT INTO Product VALUES ('A01')"));
        }
        finally
        {
            Db.Connections.Remove(Name);
            File.Delete(FilePath);
        }
    }
}
