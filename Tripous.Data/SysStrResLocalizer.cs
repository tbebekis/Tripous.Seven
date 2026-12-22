/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Resolves localized text from a cache of system language and string resource rows.
/// </summary>
public class SysStrResLocalizer : ILocalizer
{
    /// <summary>
    /// Holds the lookup settings of a language.
    /// </summary>
    sealed record Language
    {
        // ● constructor
        /// <summary>
        /// Initializes a new Language instance.
        /// </summary>
        public Language(string Id, string Code, string CultureName, bool IsDefault, bool IsActive)
        {
            this.Id = Id;
            this.Code = Code;
            this.CultureName = CultureName;
            this.IsDefault = IsDefault;
            this.IsActive = IsActive;
        }

        // ● public
        /// <summary>
        /// Returns the values in constructor order.
        /// </summary>
        public void Deconstruct(
            out string Id,
            out string Code,
            out string CultureName,
            out bool IsDefault,
            out bool IsActive)
        {
            Id = this.Id;
            Code = this.Code;
            CultureName = this.CultureName;
            IsDefault = this.IsDefault;
            IsActive = this.IsActive;
        }

        // ● properties
        /// <summary>
        /// Gets the id.
        /// </summary>
        public string Id { get; init; }
        /// <summary>
        /// Gets the code.
        /// </summary>
        public string Code { get; init; }
        /// <summary>
        /// Gets the culture name.
        /// </summary>
        public string CultureName { get; init; }
        /// <summary>
        /// Gets the is default.
        /// </summary>
        public bool IsDefault { get; init; }
        /// <summary>
        /// Gets the is active.
        /// </summary>
        public bool IsActive { get; init; }
    }

    // ● private fields
    readonly object fLock = new();
    readonly SqlStore fStore;
    readonly string fLangTable;
    readonly string fResourceTable;
    List<Language> fLanguages;
    Dictionary<string, Dictionary<string, string>> fResources;
    string fEnglishId;
    bool fDirty = true;

    // ● private
    void EnsureLoaded()
    {
        if (!fDirty)
            return;

        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            DataTable Languages = fStore.Select(Context.Transaction,
                $"SELECT Id, Code, CultureName, IsDefault, IsActive FROM {fLangTable} ORDER BY Code");
            DataTable Resources = fStore.Select(Context.Transaction,
                ResourceTranslationService.SelectResourcesSql(fResourceTable));
            List<Language> LoadedLanguages = Languages.Rows.Cast<DataRow>()
                .Select(Row => new Language((string)Row["Id"], (string)Row["Code"], Convert.ToString(Row["CultureName"]),
                    Sys.ToBoolean(Row["IsDefault"]), Sys.ToBoolean(Row["IsActive"]))).ToList();
            Dictionary<string, Dictionary<string, string>> LoadedResources = new(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow Row in Resources.Rows)
            {
                string Id = (string)Row["LanguageId"];
                if (!LoadedResources.TryGetValue(Id, out Dictionary<string, string> Entries))
                {
                    Entries = new(StringComparer.OrdinalIgnoreCase);
                    LoadedResources.Add(Id, Entries);
                }
                Entries.TryAdd((string)Row["ResKey"], (string)Row["ResValue"]);
            }
            Context.Commit();
            fLanguages = LoadedLanguages;
            fResources = LoadedResources;
            fEnglishId = fLanguages.FirstOrDefault(Item => Item.IsActive &&
                (Same(Item.Code, "en") || Same(Item.CultureName, "en") ||
                 Item.CultureName.StartsWith("en-", StringComparison.OrdinalIgnoreCase)))?.Id;
            fDirty = false;
        }
    }
    static bool Same(string Left, string Right) => string.Equals(Left, Right, StringComparison.OrdinalIgnoreCase);
    string FindLanguage(string CultureName)
    {
        string Code = CultureName.Split('-')[0];
        return fLanguages.FirstOrDefault(Item => Item.IsActive && Same(Item.CultureName, CultureName) && CultureName.Length > 0)?.Id
            ?? fLanguages.FirstOrDefault(Item => Item.IsActive && Same(Item.Code, Code))?.Id
            ?? fLanguages.FirstOrDefault(Item => Item.IsActive && Item.IsDefault)?.Id
            ?? fEnglishId;
    }
    string Find(string LangId, string Key)
    {
        if (!string.IsNullOrWhiteSpace(LangId) && fResources.TryGetValue(LangId, out Dictionary<string, string> Entries)
            && Entries.TryGetValue(Key, out string Value))
            return Value;
        return null;
    }
    string Resolve(string LangId, string Key, string Default)
    {
        string Result = Find(LangId, Key);
        if (string.IsNullOrWhiteSpace(Result))
            Result = Find(fEnglishId, Key);
        if (!string.IsNullOrWhiteSpace(Result))
            return Result;
        if (AutoInsertMissingKeys && fEnglishId != null && Result == null)
        {
            string Inserted = InsertMissingEnglishKey(Key, Default ?? Key);
            if (!string.IsNullOrWhiteSpace(Inserted))
                return Inserted;
        }
        return Default ?? Key;
    }
    /// <summary>
    /// Caches the committed English value, including one inserted by a competing localizer.
    /// </summary>
    string InsertMissingEnglishKey(string Key, string Value)
    {
        string SelectSql = $@"
select ResValue from {fResourceTable}
where LanguageId = :LanguageId and ResKey = :ResKey";
        SqlParams Params = new SqlParams().Add("LanguageId", fEnglishId).Add("ResKey", Key);
        DbException Duplicate = null;
        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            DataRow Existing = fStore.SelectResults(Context.Transaction, SelectSql, Params);
            if (Existing != null)
            {
                Value = (string)Existing["ResValue"];
            }
            else
            {
                Duplicate = ResourceTranslationService.InsertResource(fStore, Context.Transaction,
                    fResourceTable, fEnglishId, Key, Value);
            }
            if (Duplicate == null)
            {
                Context.Commit();
            }
            else
            {
                Context.Rollback();
            }
        }

        if (Duplicate != null)
        {
            DataRow Winner = fStore.SelectResults(SelectSql, Params);
            if (Winner == null)
            {
                Sys.LogError(Duplicate);
                ExceptionDispatchInfo.Throw(Duplicate);
            }
            Value = (string)Winner["ResValue"];
        }
        if (!fResources.TryGetValue(fEnglishId, out Dictionary<string, string> Entries))
        {
            Entries = new(StringComparer.OrdinalIgnoreCase);
            fResources.Add(fEnglishId, Entries);
        }
        Entries[Key] = Value;
        return Value;
    }

    // ● constructor
    /// <summary>
    /// Creates a localizer for a store whose system schema has been applied.
    /// </summary>
    public SysStrResLocalizer(SqlStore Store)
    {
        ArgumentNullException.ThrowIfNull(Store);
        fStore = Store;
        fLangTable = DbConfig.SysLangTableName;
        fResourceTable = DbConfig.SysStrResTableName;
        DataTableDef.ValidateIdentifier(fLangTable);
        DataTableDef.ValidateIdentifier(fResourceTable);
    }

    // ● public
    /// <summary>
    /// Copies the effective translations for a culture without inserting missing keys.
    /// </summary>
    public Dictionary<string, string> GetResources(string CultureName)
    {
        lock (fLock)
        {
            EnsureLoaded();
            Dictionary<string, string> Result = new(StringComparer.OrdinalIgnoreCase);
            foreach (string LanguageId in new[] { fEnglishId, FindLanguage(CultureName ?? string.Empty) })
            {
                if (LanguageId == null || !fResources.TryGetValue(LanguageId, out Dictionary<string, string> Entries))
                {
                    continue;
                }

                foreach ((string Key, string Value) in Entries)
                {
                    if (!string.IsNullOrWhiteSpace(Value))
                    {
                        Result[Key] = Value;
                    }
                }
            }
            return Result;
        }
    }
    /// <summary>
    /// Invalidates the cache so the next lookup reloads languages and resources.
    /// </summary>
    public void MarkDirty()
    {
        lock (fLock)
            fDirty = true;
    }
    /// <summary>
    /// Looks up a key using the current UI culture.
    /// </summary>
    public string GetText(string Key) => GetText(Key, null);
    /// <summary>
    /// Looks up a key using the current UI culture and a fallback.
    /// </summary>
    public string GetText(string Key, string Default)
    {
        if (string.IsNullOrWhiteSpace(Key))
            return Default;
        lock (fLock)
        {
            EnsureLoaded();
            return Resolve(FindLanguage(System.Globalization.CultureInfo.CurrentUICulture.Name), Key, Default);
        }
    }
    /// <summary>
    /// Looks up a key for a language identified by its SYS_LANG primary key.
    /// </summary>
    public string GetText(string LangId, string Key, string Default)
    {
        if (string.IsNullOrWhiteSpace(Key))
            return Default;
        lock (fLock)
        {
            EnsureLoaded();
            return Resolve(LangId, Key, Default);
        }
    }

    // ● properties
    /// <summary>
    /// Gets or sets whether missing keys are inserted as English resources.
    /// </summary>
    public bool AutoInsertMissingKeys { get; set; } = true;
}
