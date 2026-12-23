/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

public partial class SqlStore
{
    internal const string ProvisionalListColumnType = "Tripous.ProvisionalListColumnType";

    /// <summary>
    /// Loads a SQLite list while preserving known types when expression metadata is ambiguous.
    /// </summary>
    int SelectListTo_Sqlite(DataTable Table, string SqlText, SqlParams Params)
    {
        /*
         * SQLite declares types for table columns. For a SELECT expression such as CASE,
         * Microsoft.Data.Sqlite normally reports the type of the current value. An empty
         * result, or a first row with NULL, may leave the driver without a type and it
         * reports BLOB (byte[]) for the expression. DataTable.Load checks column types
         * before loading any rows and rejects that metadata if a previous query already
         * created the column as, for example, String.
         *
         * Empty results clear the rows and keep the existing columns. If the empty query
         * introduces an ambiguous expression column, the list creates it as provisional
         * Object. When values arrive, the column gets a type from the reader or from the
         * actual non-null values if the reader still reports the BLOB fallback. Declared
         * BLOB columns keep their byte[] type. The list still exposes column names on its
         * first empty load so callers can bind the grid before there are any rows.
         */
        ArgumentNullException.ThrowIfNull(Table);
        ArgumentNullException.ThrowIfNull(Params);
        try
        {
            using (SqlTransactionContext Context = BeginTransactionContext())
            using (DbCommand Command = fProvider.CreateCommand(Context.Transaction, SqlText, Params, fConnectionInfo.CommandTimeoutSeconds))
            {
                LogSql(Command);
                using (DbDataReader Reader = Command.ExecuteReader())
                {
                    Table.BeginLoadData();
                    try
                    {
                        Table.Clear();
                        LoadSqliteList(Table, Reader);
                    }
                    finally
                    {
                        Table.EndLoadData();
                    }
                    Table.AcceptChanges();
                }
                Context.Commit();
                return Table.Rows.Count;
            }
        }
        catch (Exception Error)
        {
            Log(Error, SqlText, Params, Table);
            throw;
        }
    }

    /// <summary>
    /// Preserves list column types on empty results and resolves new expression columns when values arrive.
    /// </summary>
    static void LoadSqliteList(DataTable Table, DbDataReader Reader)
    {
        ReadOnlyCollection<DbColumn> Schema = Reader.GetColumnSchema();
        if (!Reader.HasRows)
        {
            using (DataTable tblSchema = new())
            {
                ResultAdapter.LoadRows(tblSchema, Reader);
                foreach (DataColumn Source in tblSchema.Columns)
                {
                    if (Table.Columns.Contains(Source.ColumnName))
                    {
                        continue;
                    }

                    bool Provisional = IsAmbiguousSqliteExpression(Schema[Source.Ordinal]);
                    DataColumn Target = Table.Columns.Add(Source.ColumnName, Provisional ? typeof(object) : Source.DataType);
                    if (Provisional)
                    {
                        Target.ExtendedProperties[ProvisionalListColumnType] = true;
                    }
                }
            }
            return;
        }

        if (Schema.Any(IsAmbiguousSqliteExpression))
        {
            LoadSqliteListWithAmbiguousExpressions(Table, Reader, Schema);
            return;
        }

        foreach (DbColumn Source in Schema)
        {
            DataColumn Target = Table.Columns[Source.ColumnName];
            if (Target?.ExtendedProperties[ProvisionalListColumnType] is true)
            {
                Target.DataType = Source.DataType;
                Target.ExtendedProperties.Remove(ProvisionalListColumnType);
            }
        }
        ResultAdapter.LoadRows(Table, Reader);
    }

    /// <summary>
    /// Determines whether the driver reports BLOB for a column without a declared source type.
    /// </summary>
    static bool IsAmbiguousSqliteExpression(DbColumn Column)
    {
        return Column.IsExpression == true && Column.DataType == typeof(byte[]);
    }

    /// <summary>
    /// Reads values before choosing the types of expressions with a BLOB fallback.
    /// </summary>
    static void LoadSqliteListWithAmbiguousExpressions(DataTable Table, DbDataReader Reader, ReadOnlyCollection<DbColumn> Schema)
    {
        Type[] Types = Schema.Select(Column => IsAmbiguousSqliteExpression(Column) ? null : Column.DataType).ToArray();
        bool[] Infer = Schema.Select(IsAmbiguousSqliteExpression).ToArray();
        List<object[]> Rows = new();
        while (Reader.Read())
        {
            object[] Values = new object[Schema.Count];
            Reader.GetValues(Values);
            Rows.Add(Values);
            for (int Index = 0; Index < Values.Length; Index++)
            {
                if (Infer[Index] && Values[Index] != DBNull.Value)
                {
                    Type ValueType = Values[Index].GetType();
                    Types[Index] = Types[Index] == null || Types[Index] == ValueType ? ValueType : typeof(object);
                }
            }
        }

        DataColumn[] Columns = new DataColumn[Schema.Count];
        HashSet<string> UsedNames = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> SourceNames = Schema.Select(Column => Column.ColumnName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (int Index = 0; Index < Schema.Count; Index++)
        {
            string Name = Schema[Index].ColumnName;
            if (string.IsNullOrEmpty(Name) || !UsedNames.Add(Name))
            {
                string Prefix = string.IsNullOrEmpty(Name) ? "Column" : Name;
                int Suffix = 1;
                do
                {
                    Name = Prefix + Suffix++;
                } while (SourceNames.Contains(Name) || !UsedNames.Add(Name));
            }

            DataColumn Column = Table.Columns[Name];
            if (Column == null)
            {
                Column = Table.Columns.Add(Name, Types[Index] ?? typeof(object));
                if (Types[Index] == null)
                {
                    Column.ExtendedProperties[ProvisionalListColumnType] = true;
                }
            }
            else if (Column.ExtendedProperties[ProvisionalListColumnType] is true && Types[Index] != null)
            {
                Column.DataType = Types[Index];
                Column.ExtendedProperties.Remove(ProvisionalListColumnType);
            }
            Columns[Index] = Column;
        }

        foreach (object[] Values in Rows)
        {
            DataRow Row = Table.NewRow();
            for (int Index = 0; Index < Values.Length; Index++)
            {
                Row[Columns[Index]] = Values[Index];
            }
            Table.Rows.Add(Row);
        }
    }
}
