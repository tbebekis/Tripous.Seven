/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Reads and writes registered configuration properties in user, company and system scope.
/// </summary>
static public class Config
{
    // ● constants
    /// <summary>
    /// Identifies the owner of settings in system scope.
    /// </summary>
    public const string SystemOwnerKey = "SYSTEM";
    /// <summary>
    /// The configuration property that enables the DataForm FactBox pane.
    /// </summary>
    public const string SShowDataFormFactBoxPane = "ShowDataFormFactBoxPane";

    // ● private
    /// <summary>
    /// Validates the definition and checks its access requirements.
    /// </summary>
    static ConfigPropertyDef GetDefinition(string Name, UserContext Context)
    {
        ConfigPropertyDef Definition = DataRegistry.ConfigProperties.Get(Name);
        Definition.CheckDescriptor();
        if (!Definition.CanAccess(Context))
            throw new UnauthorizedAccessException($"Access denied to configuration property '{Name}'.");

        return Definition;
    }
    /// <summary>
    /// Returns the scope owner from the context supplied by the host.
    /// </summary>
    static string GetOwnerKey(ConfigScope Scope, UserContext Context) => Scope switch
    {
        ConfigScope.System => SystemOwnerKey,
        ConfigScope.Company => Context?.CompanyId,
        ConfigScope.User => Context?.CurrentUser?.Id,
        _ => throw new ArgumentOutOfRangeException(nameof(Scope)),
    };
    /// <summary>
    /// Binds the unique scope, owner and property name of a stored value.
    /// </summary>
    static SqlParams CreateParams(ConfigPropertyDef Definition, ConfigScope Scope, string OwnerKey)
        => new SqlParams().Add("ScopeId", (int)Scope).Add("OwnerKey", OwnerKey).Add("Name", Definition.Name);
    /// <summary>
    /// Reads the stored scalar or long text value for the selected scope.
    /// </summary>
    static string SelectValue(SqlStore Store, ConfigPropertyDef Definition, ConfigScope Scope, string OwnerKey)
    {
        string Table = DbConfig.SysConfigTableName;
        DataTableDef.ValidateIdentifier(Table);
        string Field = Definition.Kind is ConfigValueKind.Memo or ConfigValueKind.Object ? "TextValue" : "ConfigValue";
        return Store.SelectResult($"SELECT {Field} FROM {Table} WHERE ScopeId = :ScopeId AND OwnerKey = :OwnerKey AND Name = :Name",
            null, CreateParams(Definition, Scope, OwnerKey)) as string;
    }

    /// <summary>
    /// Persists a configuration value after the caller has checked scope and access.
    /// </summary>
    static void SaveValue(ConfigPropertyDef Definition, string Value, ConfigScope Scope, string OwnerKey, string UserId, SqlStore Store)
    {
        Store ??= SqlStores.CreateDefaultSqlStore();
        string Table = DbConfig.SysConfigTableName;
        string CompanyTable = DbConfig.SysCompanyTableName;
        DataTableDef.ValidateIdentifier(Table);
        DataTableDef.ValidateIdentifier(CompanyTable);
        bool IsLongText = Definition.Kind is ConfigValueKind.Memo or ConfigValueKind.Object;
        if (!IsLongText && Value?.Length > 512)
            throw new ArgumentException("A scalar configuration value cannot exceed 512 characters.", nameof(Value));
        if (string.IsNullOrEmpty(Value))
            Value = null;

        Store.ExecSql(Transaction =>
        {
            if (Scope == ConfigScope.Company && Store.SelectResult(Transaction, $"SELECT Id FROM {CompanyTable} WHERE Id = :Id",
                null, new SqlParams().Add("Id", OwnerKey)) == null)
                throw new KeyNotFoundException($"Company '{OwnerKey}' was not found.");

            SqlParams Params = CreateParams(Definition, Scope, OwnerKey);
            const string Where = "ScopeId = :ScopeId AND OwnerKey = :OwnerKey AND Name = :Name";
            object Id = Store.SelectResult(Transaction, $"SELECT Id FROM {Table} WHERE {Where}", null, Params);
            Params.Add("ConfigValue", IsLongText ? null : Value).Add("TextValue", IsLongText ? Value : null)
                .Add("ModifiedAt", DateTime.UtcNow).Add("ModifiedBy", UserId);
            if (Id == null)
            {
                Params.Add("Id", Guid.NewGuid().ToString("D").ToUpperInvariant());
                Store.ExecSql(Transaction, $@"INSERT INTO {Table}
                    (Id, ScopeId, OwnerKey, Name, ConfigValue, TextValue, ModifiedAt, ModifiedBy)
                    VALUES (:Id, :ScopeId, :OwnerKey, :Name, :ConfigValue, :TextValue, :ModifiedAt, :ModifiedBy)", Params);
            }
            else
            {
                Store.ExecSql(Transaction, $@"UPDATE {Table}
                    SET ConfigValue = :ConfigValue, TextValue = :TextValue,
                        ModifiedAt = :ModifiedAt, ModifiedBy = :ModifiedBy
                    WHERE {Where}", Params);
            }
        });
        Definition.ApplyValueFunc?.Invoke(Definition, Value);
    }

    // ● static public
    /// <summary>
    /// Reads the first configured value in user, company or system scope, then falls back to the definition default.
    /// </summary>
    static public string GetValue(string Name, UserContext Context = null, SqlStore Store = null)
    {
        ConfigPropertyDef Definition = GetDefinition(Name, Context);
        foreach (ConfigScope Scope in new[] { ConfigScope.User, ConfigScope.Company, ConfigScope.System })
        {
            string OwnerKey = GetOwnerKey(Scope, Context);
            if (!Definition.SupportsScope(Scope) || string.IsNullOrWhiteSpace(OwnerKey))
                continue;

            Store ??= SqlStores.CreateDefaultSqlStore();
            string Value = SelectValue(Store, Definition, Scope, OwnerKey);
            if (!string.IsNullOrEmpty(Value))
                return Value;
        }
        return Definition.DefaultValue;
    }
    /// <summary>
    /// Reads the stored value at one scope without resolving inherited values.
    /// </summary>
    static public string GetValue(string Name, ConfigScope Scope, UserContext Context, SqlStore Store = null)
    {
        ConfigPropertyDef Definition = GetDefinition(Name, Context);
        string OwnerKey = GetOwnerKey(Scope, Context);
        if (!Definition.SupportsScope(Scope) || string.IsNullOrWhiteSpace(OwnerKey))
            return null;

        return SelectValue(Store ?? SqlStores.CreateDefaultSqlStore(), Definition, Scope, OwnerKey);
    }
    /// <summary>
    /// Reads and deserializes the effective value of an object setting.
    /// </summary>
    static public T GetObjectValue<T>(string Name, UserContext Context = null, SqlStore Store = null) where T : class
    {
        string Value = GetValue(Name, Context, Store);
        if (string.IsNullOrWhiteSpace(Value))
            return null;

        ConfigPropertyDef Definition = DataRegistry.ConfigProperties.Get(Name);
        Type Type = string.IsNullOrWhiteSpace(Definition.TypeName) ? typeof(T) : TypeStore.Get(Definition.TypeName);
        if (!typeof(T).IsAssignableFrom(Type))
            throw new InvalidOperationException($"Configuration property '{Name}' is not assignable to {typeof(T).FullName}.");
        return (T)Json.Deserialize(Value, Type);
    }
    /// <summary>
    /// Creates or updates the current user's setting or an administrator-managed company or system setting.
    /// Empty values inherit from the next scope when resolving the effective value.
    /// </summary>
    static public void SetValue(string Name, string Value, ConfigScope Scope, UserContext Context, SqlStore Store = null)
    {
        ConfigPropertyDef Definition = GetDefinition(Name, Context);
        string OwnerKey = GetOwnerKey(Scope, Context);
        if (!Definition.SupportsScope(Scope))
            throw new InvalidOperationException($"Configuration property '{Name}' does not support {Scope} scope.");
        if (string.IsNullOrWhiteSpace(OwnerKey) || string.IsNullOrWhiteSpace(Context?.CurrentUser?.Id))
            throw new UnauthorizedAccessException("An identified user and scope owner are required.");
        if (Scope != ConfigScope.User && !Context.CurrentUser.IsAdmin && !Context.CurrentUser.IsGod)
            throw new UnauthorizedAccessException("Administrator access is required for company and system settings.");

        SaveValue(Definition, Value, Scope, OwnerKey, Context.CurrentUser.Id, Store);
    }
    /// <summary>
    /// Saves an application setting in system scope without a user audit ID.
    /// Hosts without application accounts must explicitly choose this entry point.
    /// The setting must allow system scope and access without a user.
    /// </summary>
    static public void SetApplicationValue(string Name, string Value, SqlStore Store = null)
    {
        ConfigPropertyDef Definition = GetDefinition(Name, null);
        if (!Definition.SupportsScope(ConfigScope.System))
            throw new InvalidOperationException($"Configuration property '{Name}' does not support system scope.");

        SaveValue(Definition, Value, ConfigScope.System, SystemOwnerKey, null, Store);
    }

}
