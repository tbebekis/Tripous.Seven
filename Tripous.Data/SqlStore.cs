/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

using System.Globalization;

namespace Tripous.Data;

/// <summary>
/// Executes SQL statements using the supplied database connection settings.
/// </summary>
public partial class SqlStore
{
    // ● private types
    /// <summary>
    /// Exposes the provider-independent Fill overload for an open reader.
    /// </summary>
    sealed class ResultAdapter : DbDataAdapter
    {
        /// <summary>
        /// A projected source key can repeat in a join, a partial key or a UNION ALL.
        /// Keep caller-defined constraints without inferring keys from reader metadata.
        /// </summary>
        static public void LoadRows(DataTable tblResult, DbDataReader Reader)
        {
            using (ResultAdapter Adapter = new())
            {
                Adapter.MissingSchemaAction = MissingSchemaAction.Add;
                Adapter.FillLoadOption = LoadOption.PreserveChanges;
                Adapter.Fill(tblResult, Reader);
            }
        }
    }

    // ● private fields
    static readonly AsyncLocal<Action<string>> fSqlStatementSink = new();
    readonly DbConnectionInfo fConnectionInfo;
    readonly SqlProvider fProvider;

    // ● private
    SqlParams CreateParams(IDictionary<string, object> Values)
    {
        ArgumentNullException.ThrowIfNull(Values);
        SqlParams Result = new();
        foreach (var Item in Values)
            Result.Add(Item.Key, Item.Value);
        return Result;
    }
    SqlParams CreateParams(DataRow Row)
    {
        ArgumentNullException.ThrowIfNull(Row);
        SqlParams Result = new();
        foreach (DataColumn Column in Row.Table.Columns)
            Result.Add(Column.ColumnName, Row[Column]);
        return Result;
    }

    // ● internal
    /// <summary>
    /// Returns a duplicate key error for the caller to resolve after rollback.
    /// Logs other errors normally. The caller must report any unresolved duplicate.
    /// </summary>
    internal DbException InsertOrGetDuplicate(DbTransaction Transaction, string SqlText, SqlParams Params)
    {
        try
        {
            using (DbCommand Command = fProvider.CreateCommand(Transaction, SqlText, Params, fConnectionInfo.CommandTimeoutSeconds))
            {
                LogSql(Command);
                try
                {
                    Command.ExecuteNonQuery();
                    return null;
                }
                catch (DbException Error) when (fProvider.IsUniqueConstraintViolation(Error))
                {
                    return Error;
                }
            }
        }
        catch (Exception Error)
        {
            Log(Error, SqlText, Params);
            throw;
        }
    }

    /// <summary>
    /// Gets the shared metadata schema associated with the store's connection.
    /// </summary>
    internal DbSchema Schema => fConnectionInfo.Schema;
    /// <summary>
    /// Gets the provider selected when the store was created.
    /// </summary>
    internal SqlProvider Provider => fProvider;
    /// <summary>
    /// Gets the identifier generation mode selected by the store's provider.
    /// </summary>
    internal OidMode OidMode => fProvider.OidMode;
    /// <summary>
    /// Applies the provider-specific row limit to a list SELECT.
    /// </summary>
    internal string ApplyRowLimit(string SqlText, int RowLimit) => fProvider.ApplyRowLimit(SqlText, RowLimit);
    /// <summary>
    /// Maps a native column declaration to the provider's default field type.
    /// </summary>
    internal DataFieldType GetMetadataFieldType(DbMetaColumn Column) => fProvider.GetMetadataFieldType(Column);
    /// <summary>
    /// Executes a scalar command using the caller's transaction and the store's command timeout.
    /// </summary>
    internal object ExecuteScalar(DbTransaction Transaction, string SqlText, SqlParams Params)
    {
        ArgumentNullException.ThrowIfNull(Transaction);
        ArgumentNullException.ThrowIfNull(Params);
        try
        {
            using (DbCommand Command = fProvider.CreateCommand(Transaction, SqlText, Params, fConnectionInfo.CommandTimeoutSeconds))
            {
                LogSql(Command);
                return Command.ExecuteScalar();
            }
        }
        catch (Exception Error)
        {
            Log(Error, SqlText, Params);
            throw;
        }
    }

    // ● private logging
    /// <summary>
    /// Logs a prepared SQL command.
    /// </summary>
    void LogSql(DbCommand Command)
    {
        if (!Db.Settings.LogSqlStatements || Command == null || string.IsNullOrWhiteSpace(Command.CommandText))
            return;
        string IniTable = DbConfig.SysDbIniTableName;
        if (!string.IsNullOrWhiteSpace(IniTable) && Command.CommandText.Contains(IniTable, StringComparison.OrdinalIgnoreCase))
            return;
        try
        {
            fSqlStatementSink.Value?.Invoke(Command.CommandText);
            StringBuilder Text = new();
            Text.AppendLine(Command.CommandText);
            if (Sys.DebugMode)
            {
                Text.AppendLine();
                Text.AppendLine("Parameters");
                if (Command.Parameters.Count == 0)
                    Text.AppendLine("(none)");
                foreach (DbParameter Param in Command.Parameters)
                {
                    object Value = Param.Value;
                    string Formatted = Value == null || Value == DBNull.Value ? "NULL"
                        : Value is byte[] Bytes ? $"byte[{Bytes.Length}]"
                        : Value is DateTime Date ? Date.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture)
                        : Value is bool Flag ? (Flag ? "true" : "false")
                        : Convert.ToString(Value, System.Globalization.CultureInfo.InvariantCulture);
                    Text.AppendLine($"{Param.ParameterName} = {Formatted}");
                }
            }
            Sys.LogInfo(Text.ToString());
        }
        catch
        {
            // Logging must not prevent SQL execution.
        }
    }

    /// <summary>
    /// Captures SQL statement text while executing an operation with SQL logging enabled.
    /// </summary>
    static public TResult CaptureSqlStatements<TResult>(Func<TResult> Execute, Action<string> AddStatement)
    {
        Action<string> Previous = fSqlStatementSink.Value;
        try
        {
            fSqlStatementSink.Value = AddStatement;
            return Execute();
        }
        finally
        {
            fSqlStatementSink.Value = Previous;
        }
    }
    /// <summary>
    /// Logs a failed SQL operation.
    /// </summary>
    void Log(Exception Error, string SqlText, SqlParams Params, DataTable Table = null)
    {
        try
        {
            Error.Data["SQL Statement"] = SqlText ?? string.Empty;
            foreach (SqlParam Param in Params.Items)
                Error.Data[$"Parameter: {Param.Name}"] = Param.Value is byte[] Bytes ? $"byte[{Bytes.Length}]" : Param.Value ?? DBNull.Value;
            if (Table != null)
            {
                DataRow[] Errors = Table.GetErrors();
                for (int Index = 0; Index < Math.Min(Errors.Length, 5); Index++)
                {
                    DataRow Row = Errors[Index];
                    StringBuilder Details = new();
                    Details.AppendLine(Row.RowError);
                    foreach (DataColumn Column in Row.GetColumnsInError())
                        Details.AppendLine($"{Column.ColumnName}: {Row.GetColumnError(Column)}");
                    Error.Data[$"Table error {Index + 1}"] = Details.ToString();
                }
            }
        }
        catch
        {
            // Logging details must not replace the original database exception.
        }
        Sys.LogError(Error);
    }

    // ● constructor
    /// <summary>
    /// Creates a store using the supplied connection settings instance.
    /// The provider is selected when the store is created.
    /// </summary>
    public SqlStore(DbConnectionInfo ConnectionInfo)
    {
        ArgumentNullException.ThrowIfNull(ConnectionInfo);
        fConnectionInfo = ConnectionInfo;
        fProvider = fConnectionInfo.GetSqlProvider();
    }

    // ● public
    /// <summary>
    /// Returns whether a database table with the given name exists.
    /// </summary>
    public bool TableExists(string TableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(TableName);
        return Select(fProvider.TableExistsSql, new SqlParams().Add("TableName", TableName)).Rows.Count > 0;
    }
    /// <summary>
    /// Returns whether a table exists within the caller's transaction.
    /// </summary>
    public bool TableExists(DbTransaction Transaction, string TableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(TableName);
        return Select(Transaction, fProvider.TableExistsSql, new SqlParams().Add("TableName", TableName)).Rows.Count > 0;
    }
    /// <summary>
    /// Returns whether a view exists within the caller's transaction.
    /// </summary>
    public bool ViewExists(DbTransaction Transaction, string ViewName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ViewName);
        return Select(Transaction, fProvider.ViewExistsSql, new SqlParams().Add("ViewName", ViewName)).Rows.Count > 0;
    }
    /// <summary>
    /// Creates and begins a context that owns a connection and transaction.
    /// </summary>
    public SqlTransactionContext BeginTransactionContext()
        => fProvider.BeginTransactionContext(fConnectionInfo);
    /// <summary>
    /// Reads the current time from the database and returns it in UTC.
    /// Providers that return a timestamp without an offset must supply a UTC value.
    /// </summary>
    public DateTime GetServerDateTime()
    {
        using (DataTable Result = Select(fProvider.ServerDateTimeSql))
        {
            if (Result.Rows.Count == 0 || Result.Rows[0].IsNull(0))
                throw new InvalidOperationException("The database did not return a server timestamp.");

            object Value = Result.Rows[0][0];
            return Value switch
            {
                DateTimeOffset Timestamp => Timestamp.UtcDateTime,
                DateTime Timestamp when Timestamp.Kind == DateTimeKind.Local => Timestamp.ToUniversalTime(),
                DateTime Timestamp => DateTime.SpecifyKind(Timestamp, DateTimeKind.Utc),
                string Timestamp => DateTime.Parse(Timestamp, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal),
                _ => throw new InvalidOperationException("The database returned an unsupported timestamp type."),
            };
        }

    }
    /// <summary>
    /// Reads the result column metadata of a SELECT without loading its rows.
    /// </summary>
    public ReadOnlyCollection<DbColumn> GetSelectSqlSchema(string SqlText, SqlParams Params)
    {
        ArgumentNullException.ThrowIfNull(Params);
        using (SqlTransactionContext Context = BeginTransactionContext())
        using (DbCommand Command = fProvider.CreateCommand(Context.Transaction, SqlText, Params, fConnectionInfo.CommandTimeoutSeconds))
        {
            LogSql(Command);
            ReadOnlyCollection<DbColumn> Result;
            using (DbDataReader Reader = Command.ExecuteReader(CommandBehavior.SchemaOnly))
                Result = Reader.GetColumnSchema();
            Context.Commit();
            return Result;
        }
    }
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText) => SelectTo(Transaction, Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, new SqlParams());
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText, SqlParams Params) => SelectTo(Transaction, Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, Params);
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText, IDictionary<string, object> Params) => SelectTo(Transaction, Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText, DataRow Params) => SelectTo(Transaction, Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText, int CommandTimeout) => SelectTo(Transaction, Table, SqlText, CommandTimeout, new SqlParams());
    /// <summary>
    /// Clears and loads a table inside the supplied transaction.
    /// The caller owns the transaction and its connection.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText, int CommandTimeout, SqlParams Params)
    {
        ArgumentNullException.ThrowIfNull(Transaction);
        ArgumentNullException.ThrowIfNull(Table);
        ArgumentNullException.ThrowIfNull(Params);
        try
        {
            using (DbCommand Command = fProvider.CreateCommand(Transaction, SqlText, Params, CommandTimeout))
            {
                LogSql(Command);
                using (DbDataReader Reader = Command.ExecuteReader())
                {
                    Table.BeginLoadData();
                    try
                    {
                        Table.Clear();
                        ResultAdapter.LoadRows(Table, Reader);
                    }
                    finally
                    {
                        Table.EndLoadData();
                    }
                    Table.AcceptChanges();
                    return Table.Rows.Count;
                }
            }
        }
        catch (Exception Error)
        {
            Log(Error, SqlText, Params, Table);
            throw;
        }
    }

    /// <summary>
    /// Loads a list through the provider's list loading path.
    /// </summary>
    internal int SelectListTo(DataTable Table, string SqlText, SqlParams Params)
    {
        if (fProvider.ServerType == DbServerType.Sqlite)
        {
            return SelectListTo_Sqlite(Table, SqlText, Params);
        }

        return SelectTo(Table, SqlText, Params);
    }

    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText, int CommandTimeout, IDictionary<string, object> Params) => SelectTo(Transaction, Table, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DbTransaction Transaction, DataTable Table, string SqlText, int CommandTimeout, DataRow Params) => SelectTo(Transaction, Table, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText) => Select(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, new SqlParams());
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText, SqlParams Params) => Select(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, Params);
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText, IDictionary<string, object> Params) => Select(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText, DataRow Params) => Select(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText, int CommandTimeout) => Select(Transaction, SqlText, CommandTimeout, new SqlParams());
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText, int CommandTimeout, SqlParams Params)
    {
        DataTable Result = new();
        SelectTo(Transaction, Result, SqlText, CommandTimeout, Params);
        return Result;
    }
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText, int CommandTimeout, IDictionary<string, object> Params) => Select(Transaction, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT inside a supplied transaction and returns a new table.
    /// </summary>
    public DataTable Select(DbTransaction Transaction, string SqlText, int CommandTimeout, DataRow Params) => Select(Transaction, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText) => SelectTo(Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, new SqlParams());
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText, SqlParams Params) => SelectTo(Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, Params);
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText, IDictionary<string, object> Params) => SelectTo(Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText, DataRow Params) => SelectTo(Table, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText, int CommandTimeout) => SelectTo(Table, SqlText, CommandTimeout, new SqlParams());
    /// <summary>
    /// Loads a table using a transaction owned by the store.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText, int CommandTimeout, SqlParams Params)
    {
        using (SqlTransactionContext Context = BeginTransactionContext())
        {
            int Result = SelectTo(Context.Transaction, Table, SqlText, CommandTimeout, Params);
            Context.Commit();
            return Result;
        }
    }
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText, int CommandTimeout, IDictionary<string, object> Params) => SelectTo(Table, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Loads an existing table with the results of a SELECT.
    /// </summary>
    public int SelectTo(DataTable Table, string SqlText, int CommandTimeout, DataRow Params) => SelectTo(Table, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText) => Select(SqlText, fConnectionInfo.CommandTimeoutSeconds, new SqlParams());
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText, SqlParams Params) => Select(SqlText, fConnectionInfo.CommandTimeoutSeconds, Params);
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText, IDictionary<string, object> Params) => Select(SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText, DataRow Params) => Select(SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText, int CommandTimeout) => Select(SqlText, CommandTimeout, new SqlParams());
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText, int CommandTimeout, SqlParams Params)
    {
        DataTable Result = new();
        SelectTo(Result, SqlText, CommandTimeout, Params);
        return Result;
    }
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText, int CommandTimeout, IDictionary<string, object> Params) => Select(SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a SELECT with its own transaction and returns a new table.
    /// </summary>
    public DataTable Select(string SqlText, int CommandTimeout, DataRow Params) => Select(SqlText, CommandTimeout, CreateParams(Params));

    // ● result helpers
    /// <summary>
    /// Returns the first row of a SELECT, or null if it returns no rows.
    /// </summary>
    public DataRow SelectResults(string SqlText, SqlParams Params = null)
    {
        using (SqlTransactionContext Context = BeginTransactionContext())
        {
            DataRow Result = SelectResults(Context.Transaction, SqlText, Params);
            Context.Commit();
            return Result;
        }
    }
    /// <summary>
    /// Returns the first row of a SELECT in the supplied transaction, or null if it returns no rows.
    /// </summary>
    public DataRow SelectResults(DbTransaction Transaction, string SqlText, SqlParams Params = null)
    {
        using (DataTable Table = Select(Transaction, SqlText, Params ?? new SqlParams()))
        {
            return Table.Rows.Count > 0 ? Table.Rows[0] : null;
        }
    }
    /// <summary>
    /// Returns the first column of the first row, or DBNull.Value when the result is absent or SQL NULL.
    /// </summary>
    public object SelectResult(string SqlText) => SelectResult(SqlText, DBNull.Value);
    /// <summary>
    /// Returns the first column of the first row, or the supplied default when the result is absent or SQL NULL.
    /// </summary>
    public object SelectResult(string SqlText, object Default, SqlParams Params = null)
    {
        using (SqlTransactionContext Context = BeginTransactionContext())
        {
            object Result = SelectResult(Context.Transaction, SqlText, Default, Params);
            Context.Commit();
            return Result;
        }
    }
    /// <summary>
    /// Reads the first column of the first row in the caller's transaction.
    /// Returns the supplied default when the result is absent or SQL NULL.
    /// </summary>
    public object SelectResult(DbTransaction Transaction, string SqlText, object Default, SqlParams Params = null)
    {
        object Result = ExecuteScalar(Transaction, SqlText, Params ?? new SqlParams());
        return Result is null or DBNull ? Default : Result;
    }
    /// <summary>
    /// Reads a 32-bit integer from the first column of the first row, for example a SELECT COUNT query.
    /// Returns the supplied default if the result cannot be read as a 32-bit integer.
    /// </summary>
    public int IntegerResult(string SqlText, int Default, SqlParams Params = null)
    {
        using (SqlTransactionContext Context = BeginTransactionContext())
        {
            int Result = IntegerResult(Context.Transaction, SqlText, Default, Params);
            Context.Commit();
            return Result;
        }
    }
    /// <summary>
    /// Reads a 32-bit integer in the caller's transaction, or returns the supplied default.
    /// </summary>
    public int IntegerResult(DbTransaction Transaction, string SqlText, int Default, SqlParams Params = null)
    {
        long Result = Int64Result(Transaction, SqlText, Default, Params);
        return Result is >= int.MinValue and <= int.MaxValue ? (int)Result : Default;
    }
    /// <summary>
    /// Reads a 64-bit integer from the first column of the first row, or returns the supplied default.
    /// </summary>
    public long Int64Result(string SqlText, long Default, SqlParams Params = null)
    {
        using (SqlTransactionContext Context = BeginTransactionContext())
        {
            long Result = Int64Result(Context.Transaction, SqlText, Default, Params);
            Context.Commit();
            return Result;
        }
    }
    /// <summary>
    /// Reads a 64-bit integer in the caller's transaction, or returns the supplied default.
    /// </summary>
    public long Int64Result(DbTransaction Transaction, string SqlText, long Default, SqlParams Params = null)
    {
        object Value = SelectResult(Transaction, SqlText, null, Params);
        string Text = Convert.ToString(Value, CultureInfo.InvariantCulture);
        return long.TryParse(Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long Result) ? Result : Default;
    }

    // ● table creation
    /// <summary>
    /// Expands portable CREATE TABLE tokens and executes the DDL in its own transaction.
    /// </summary>
    public void CreateTable(string SqlText)
    {
        ExecSql(fProvider.ReplaceDataTypePlaceholders(SqlText));
    }
    /// <summary>
    /// Expands portable CREATE TABLE tokens and executes the DDL in the caller's transaction.
    /// </summary>
    public void CreateTable(DbTransaction Transaction, string SqlText)
    {
        ExecSql(Transaction, fProvider.ReplaceDataTypePlaceholders(SqlText));
    }

    // ● SQL execution
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText) => ExecSql(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, new SqlParams());
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText, SqlParams Params) => ExecSql(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, Params);
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText, IDictionary<string, object> Params) => ExecSql(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText, DataRow Params) => ExecSql(Transaction, SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText, int CommandTimeout) => ExecSql(Transaction, SqlText, CommandTimeout, new SqlParams());
    /// <summary>
    /// Executes a statement in the caller's transaction and returns the affected row count.
    /// The caller owns the transaction and its connection.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText, int CommandTimeout, SqlParams Params)
    {
        ArgumentNullException.ThrowIfNull(Transaction);
        ArgumentNullException.ThrowIfNull(Params);
        try
        {
            using (DbCommand Command = fProvider.CreateCommand(Transaction, SqlText, Params, CommandTimeout))
            {
                LogSql(Command);
                return Command.ExecuteNonQuery();
            }
        }
        catch (Exception Error)
        {
            Log(Error, SqlText, Params);
            throw;
        }
    }
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText, int CommandTimeout, IDictionary<string, object> Params) => ExecSql(Transaction, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(DbTransaction Transaction, string SqlText, int CommandTimeout, DataRow Params) => ExecSql(Transaction, SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText) => ExecSql(SqlText, fConnectionInfo.CommandTimeoutSeconds, new SqlParams());
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText, SqlParams Params) => ExecSql(SqlText, fConnectionInfo.CommandTimeoutSeconds, Params);
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText, IDictionary<string, object> Params) => ExecSql(SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText, DataRow Params) => ExecSql(SqlText, fConnectionInfo.CommandTimeoutSeconds, CreateParams(Params));
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText, int CommandTimeout) => ExecSql(SqlText, CommandTimeout, new SqlParams());
    /// <summary>
    /// Executes a statement in a store-owned transaction and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText, int CommandTimeout, SqlParams Params)
    {
        using (SqlTransactionContext Context = BeginTransactionContext())
        {
            int Result = ExecSql(Context.Transaction, SqlText, CommandTimeout, Params);
            Context.Commit();
            return Result;
        }
    }
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText, int CommandTimeout, IDictionary<string, object> Params) => ExecSql(SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a SQL statement and returns the affected row count.
    /// </summary>
    public int ExecSql(string SqlText, int CommandTimeout, DataRow Params) => ExecSql(SqlText, CommandTimeout, CreateParams(Params));
    /// <summary>
    /// Executes a list of SQL statements in order inside a single transaction.
    /// </summary>
    public void ExecSql(IEnumerable<string> SqlTextList)
    {
        ArgumentNullException.ThrowIfNull(SqlTextList);
        ExecSql(Transaction =>
        {
            foreach (string SqlText in SqlTextList)
                ExecSql(Transaction, SqlText);
        });
    }
    /// <summary>
    /// Runs multiple SQL operations inside a single transaction using a callback.
    /// Pass the supplied transaction to each operation. The store commits when the callback
    /// returns and attempts to roll back if the callback throws.
    /// </summary>
    public void ExecSql(Action<DbTransaction> Action)
    {
        ArgumentNullException.ThrowIfNull(Action);
        using (SqlTransactionContext Context = BeginTransactionContext())
        {
            Action(Context.Transaction);
            Context.Commit();
        }
    }

    // ● id generation
    /// <summary>
    /// Inserts one row and returns its database-generated integer key using the store's provider.
    /// </summary>
    public long InsertAndGetId(DbTransaction Transaction, string SqlText, SqlParams Params, string TableName, string KeyField)
        => fProvider.InsertAndGetId(this, Transaction, SqlText, Params, TableName, KeyField);
    /// <summary>
    /// Returns the next ID from the generator associated with a table.
    /// </summary>
    public long NextId(DbTransaction Transaction, string TableName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(TableName);
        return NextIdByGenerator(Transaction, "G_" + TableName);
    }
    /// <summary>
    /// Returns the next ID from a named generator in the supplied transaction.
    /// </summary>
    public long NextIdByGenerator(DbTransaction Transaction, string GeneratorName)
    {
        ArgumentNullException.ThrowIfNull(Transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(GeneratorName);
        DataTable Table = Select(Transaction, fProvider.NextIdByGeneratorSql(GeneratorName));
        if (Table.Rows.Count == 0 || Table.Rows[0].IsNull(0))
            throw new InvalidOperationException("The generator did not return an ID.");
        return Convert.ToInt64(Table.Rows[0][0], System.Globalization.CultureInfo.InvariantCulture);
    }
    /// <summary>
    /// Returns the last generated ID from the connection of the supplied transaction.
    /// </summary>
    public long LastId(DbTransaction Transaction, string TableName)
    {
        ArgumentNullException.ThrowIfNull(Transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(TableName);
        DataTable Table = Select(Transaction, fProvider.LastIdSql(TableName));
        if (Table.Rows.Count == 0 || Table.Rows[0].IsNull(0))
            throw new InvalidOperationException("The provider did not return a generated ID.");
        return Convert.ToInt64(Table.Rows[0][0], System.Globalization.CultureInfo.InvariantCulture);
    }
}
