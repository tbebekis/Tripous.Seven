/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Projects resource strings into an editor grid with one column per active language.
/// </summary>
static public class ResourceTranslationService
{
    // ● static internal
    /// <summary>
    /// Projects the two required key columns as expressions. The Firebird driver otherwise
    /// reports each part of the composite unique key as individually unique to DataTable.Load.
    /// </summary>
    internal static string SelectResourcesSql(string Table)
    {
        return $@"
select coalesce(LanguageId, LanguageId) as LanguageId,
       coalesce(ResKey, ResKey) as ResKey, ResValue
from {Table}
order by ResKey";
    }

    /// <summary>
    /// Attempts the shared resource insert. The caller decides how to resolve a duplicate.
    /// </summary>
    internal static DbException InsertResource(SqlStore Store, DbTransaction Transaction, string Table,
        string LanguageId, string Key, string Value)
    {
        string InsertSql = $@"
insert into {Table} (Id, LanguageId, ResKey, ResValue)
values (:Id, :LanguageId, :ResKey, :ResValue)";
        SqlParams Values = new SqlParams().Add("Id", Guid.NewGuid().ToString())
            .Add("LanguageId", LanguageId).Add("ResKey", Key).Add("ResValue", Value);
        return Store.InsertOrGetDuplicate(Transaction, InsertSql, Values);
    }

    // ● static public
    /// <summary>
    /// Loads translations, with the resource key and English source text marked read-only.
    /// </summary>
    static public DataTable Load(SqlStore Store)
    {
        using (DataTable Languages = Store.Select(
            $@"
select Id, Code, Name, CultureName
from {DbConfig.SysLangTableName}
where (IsActive is not null and IsActive <> 0)
order by case when IsDefault is not null and IsDefault <> 0 then 1 else 0 end desc, Code"))
        using (DataTable Source = Store.Select(SelectResourcesSql(DbConfig.SysStrResTableName)))
        {
            DataTable Result = new("ResourceTranslations");
            DataColumn KeyColumn = Result.Columns.Add("ResKey", typeof(string));
            KeyColumn.Caption = "Resource Key";
            Dictionary<string, DataColumn> Columns = new(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow Language in Languages.Rows)
            {
                string Id = Language.Field<string>("Id");
                string Code = Language.Field<string>("Code");
                string Culture = Language.Field<string>("CultureName");
                DataColumn Column = Result.Columns.Add($"Lang_{Columns.Count + 1}", typeof(string));
                Column.Caption = Language.Field<string>("Name") ?? Code;
                Column.ExtendedProperties["LanguageId"] = Id;
                Column.ExtendedProperties["IsEnglish"] = Code.IsSameText("EN")
                    || Culture.IsSameText("en")
                    || Culture?.StartsWith("en-", StringComparison.OrdinalIgnoreCase) == true;
                Columns.Add(Id, Column);
            }
            Dictionary<string, DataRow> Rows = new(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow Translation in Source.Rows)
            {
                if (!Columns.TryGetValue(Translation.Field<string>("LanguageId"), out DataColumn Column))
                    continue;
                string Key = Translation.Field<string>("ResKey");
                if (!Rows.TryGetValue(Key, out DataRow Row))
                {
                    Row = Result.Rows.Add(Key);
                    Rows.Add(Key, Row);
                }
                Row[Column] = Translation["ResValue"];
            }

            KeyColumn.ReadOnly = true;
            foreach (DataColumn Column in Columns.Values)
                Column.ReadOnly = Column.ExtendedProperties["IsEnglish"] is true;
            Result.AcceptChanges();
            return Result;
        }
    }
    /// <summary>
    /// Saves one translated value, or clears it when the editor supplies an empty value.
    /// </summary>
    static public void Save(SqlStore Store, string LanguageId, string Key, string Value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(LanguageId);
        ArgumentException.ThrowIfNullOrWhiteSpace(Key);
        string Table = DbConfig.SysStrResTableName;
        string Where = "LanguageId = :LanguageId and ResKey = :ResKey";
        SqlParams Params = new SqlParams().Add("LanguageId", LanguageId).Add("ResKey", Key);
        if (string.IsNullOrWhiteSpace(Value))
        {
            Store.ExecSql($"delete from {Table} where {Where}", Params);
        }
        else
        {
            DbException Duplicate = null;
            while (true)
            {
                using (SqlTransactionContext Context = Store.BeginTransactionContext())
                {
                    object Id = Store.SelectResult(Context.Transaction, $"select Id from {Table} where {Where}", null, Params);
                    if (Sys.IsNull(Id))
                    {
                        // Only retry as an update of the same language and key.
                        if (Duplicate != null)
                        {
                            Sys.LogError(Duplicate);
                            ExceptionDispatchInfo.Throw(Duplicate);
                        }
                        Duplicate = InsertResource(Store, Context.Transaction, Table, LanguageId, Key, Value);
                        if (Duplicate != null)
                        {
                            Context.Rollback();
                            continue;
                        }
                    }
                    else
                    {
                        Store.ExecSql(Context.Transaction, $"update {Table} set ResValue = :ResValue where Id = :Id",
                            new SqlParams().Add("Id", Id).Add("ResValue", Value));
                    }
                    Context.Commit();
                    break;
                }
            }
        }
        if (Texts.Current is SysStrResLocalizer Localizer)
            Localizer.MarkDirty();
    }
    /// <summary>
    /// Deletes all translations for the selected resource key.
    /// </summary>
    static public void DeleteResourceKey(SqlStore Store, string Key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Key);
        Store.ExecSql($"delete from {DbConfig.SysStrResTableName} where ResKey = :ResKey", new SqlParams().Add("ResKey", Key));
        if (Texts.Current is SysStrResLocalizer Localizer)
            Localizer.MarkDirty();
    }
}
