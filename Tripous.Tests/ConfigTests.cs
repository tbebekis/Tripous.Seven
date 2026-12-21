/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Tests database configuration values and their scope rules.
/// </summary>
[Collection("Database registry")]
public class ConfigTests
{
    // ● public
    /// <summary>
    /// Resolves values from the current context and enforces write and descriptor permissions.
    /// </summary>
    [Fact]
    public void ResolvesAndProtectsScopedValues()
    {
        string Name = $"config-{Guid.NewGuid():N}";
        string FilePath = Path.Combine(Path.GetTempPath(), $"{Name}.db");
        DbConnectionInfo Info = new() { Name = Name, ConnectionString = $"Data Source={FilePath};Pooling=False" };
        Db.Connections.Add(Info);
        ConfigPropertyDef Definition = DataRegistry.AddConfigProperty(Name);
        ConfigPropertyDef Restricted = DataRegistry.AddConfigProperty(Name + "-restricted");
        ConfigPropertyDef Layout = DataRegistry.AddConfigProperty(Name + "-layout");
        try
        {
            Definition.DefaultValue = "Default";
            Restricted.SecurityLevel = UserLevel.Admin;
            Layout.Kind = ConfigValueKind.Object;
            Layout.Scopes = ConfigScopeFlags.User;

            SystemSchema.Register(Name).Execute();
            SqlStore Store = new(Info);
            Store.ExecSql(@"INSERT INTO SYS_APP_USER (Id, UserName, Password, Salt, FullName, UserLevelId)
VALUES ('admin', 'admin', 'fixture', 'fixture', 'Admin', 4), ('user', 'user', 'fixture', 'fixture', 'User', 2)");
            UserContext Admin = new(new AppUser { Id = "admin", UserLevel = UserLevel.Admin }) { CompanyId = SystemSchema.DefaultCompanyId };
            UserContext User = new(new AppUser { Id = "user", UserLevel = UserLevel.User }) { CompanyId = SystemSchema.DefaultCompanyId };

            Assert.Equal("Default", Config.GetValue(Name, User, Store));
            Assert.Throws<UnauthorizedAccessException>(() => Config.SetValue(Name, "Denied", ConfigScope.System, User, Store));
            Config.SetValue(Name, "System value", ConfigScope.System, Admin, Store);
            Config.SetValue(Name, "Company value", ConfigScope.Company, Admin, Store);
            Assert.Equal("System value", Config.GetValue(Name, Store: Store));
            Assert.Equal("Company value", Config.GetValue(Name, User, Store));

            Config.SetValue(Name, "User value", ConfigScope.User, User, Store);
            Assert.Equal("User value", Config.GetValue(Name, User, Store));
            Assert.Equal("Company value", Config.GetValue(Name, Admin, Store));
            Assert.Equal("User value", Config.GetValue(Name, ConfigScope.User, User, Store));
            Config.SetValue(Name, "", ConfigScope.User, User, Store);
            Assert.Equal("Company value", Config.GetValue(Name, User, Store));
            Assert.Equal("user", Store.SelectResult("SELECT ModifiedBy FROM SYS_CONFIG WHERE ScopeId = 2"));

            Assert.Throws<UnauthorizedAccessException>(() => Config.GetValue(Restricted.Name, User, Store));
            Assert.Throws<UnauthorizedAccessException>(() => Config.SetValue(Name, "Denied", ConfigScope.Company, User, Store));
            Assert.Throws<KeyNotFoundException>(() => Config.SetValue(Name, "Unknown company", ConfigScope.Company,
                new UserContext(Admin.CurrentUser) { CompanyId = "missing" }, Store));

            Config.SetValue(Layout.Name, "{\"Count\":3}", ConfigScope.User, User, Store);
            Assert.Equal(3, Config.GetObjectValue<Dictionary<string, int>>(Layout.Name, User, Store)["Count"]);
            Assert.Throws<InvalidOperationException>(() => Config.SetValue(Layout.Name, "Invalid scope", ConfigScope.System, Admin, Store));
            Assert.Equal(1L, Store.Int64Result("SELECT COUNT(*) FROM SYS_CONFIG WHERE TextValue IS NOT NULL AND ConfigValue IS NULL", -1));
        }
        finally
        {
            DataRegistry.ConfigProperties.Remove(Layout);
            DataRegistry.ConfigProperties.Remove(Restricted);
            DataRegistry.ConfigProperties.Remove(Definition);
            Schema Registered = Schemas.Find("System", Name);
            if (Registered != null)
                Schemas.List.Remove(Registered);
            Db.Connections.Remove(Name);
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
    }
}
