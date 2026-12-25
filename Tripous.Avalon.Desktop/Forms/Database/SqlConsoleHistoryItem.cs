/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Represents an SQL text entry in the SQL console history.
/// </summary>
public class SqlConsoleHistoryItem
{
    // ● private fields
    /// <summary>
    /// The parsed SQL statements.
    /// </summary>
    readonly List<SqlConsoleStatementItem> fSqlStatements = new();

    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="SqlText">The SQL text.</param>
    public SqlConsoleHistoryItem(string SqlText)
        : this(SqlText, DbServerType.Sqlite)
    {
    }
    /// <summary>
    /// Splits the original editor text using the batch provider's quoting rules.
    /// </summary>
    internal SqlConsoleHistoryItem(string SqlText, DbServerType ServerType)
    {
        this.SqlText = SqlText ?? string.Empty;
        foreach (var Statement in SqlConsoleParser.Parse(this.SqlText, ServerType))
        {
            fSqlStatements.Add(new SqlConsoleStatementItem(Statement.Text, Statement.Name));
        }
    }

    // ● properties
    /// <summary>
    /// Gets the original SQL text.
    /// </summary>
    public string SqlText { get; }
    /// <summary>
    /// Gets the parsed SQL statements.
    /// </summary>
    public IReadOnlyList<SqlConsoleStatementItem> SqlStatements => fSqlStatements;
    /// <summary>
    /// Gets the known statement names.
    /// </summary>
    static public string[] StatementNames { get; } = ["select", "execute", "exec", "insert", "update", "delete", "create", "alter", "drop", "truncate"];
}
