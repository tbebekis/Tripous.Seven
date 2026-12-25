/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Represents a parsed SQL statement.
/// </summary>
public class SqlConsoleStatementItem
{
    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="SqlText">The SQL text.</param>
    public SqlConsoleStatementItem(string SqlText)
    {
        this.SqlText = SqlText ?? string.Empty;
        StatementName = SqlConsoleParser.Parse(this.SqlText, DbServerType.Sqlite).FirstOrDefault().Name ?? string.Empty;
    }
    /// <summary>
    /// Uses the command identified while scanning the batch.
    /// </summary>
    internal SqlConsoleStatementItem(string SqlText, string Name)
    {
        this.SqlText = SqlText;
        StatementName = Name;
    }

    // ● properties
    /// <summary>
    /// Gets the SQL text.
    /// </summary>
    public string SqlText { get; }
    /// <summary>
    /// Gets the statement name.
    /// </summary>
    public string StatementName { get; }
    /// <summary>
    /// Returns true when this statement is a SELECT statement.
    /// </summary>
    public bool IsSelect => StatementName.IsSameText("select");
}
