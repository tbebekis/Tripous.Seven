/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Keeps SQL console text history and navigation state.
/// </summary>
public class SqlConsoleHistory
{
    // ● private fields
    /// <summary>
    /// The history items.
    /// </summary>
    readonly List<SqlConsoleHistoryItem> fItems = new();
    /// <summary>
    /// The current history index.
    /// </summary>
    int fIndex = -1;
    /// <summary>
    /// The current SQL text.
    /// </summary>
    string fCurrentSqlText = string.Empty;

    // ● private
    void SetCurrentSqlText(string Value)
    {
        fCurrentSqlText = Value ?? string.Empty;
        CurrentSqlTextChanged?.Invoke(this, EventArgs.Empty);
    }

    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    public SqlConsoleHistory()
    {
    }

    // ● public
    /// <summary>
    /// Adds an SQL text to the history.
    /// </summary>
    /// <param name="SqlText">The SQL text.</param>
    public void Add(string SqlText)
    {
        Add(SqlText, DbServerType.Sqlite);
    }
    /// <summary>
    /// Parses for the current provider even when the previous batch had identical text.
    /// </summary>
    internal SqlConsoleHistoryItem Add(string SqlText, DbServerType ServerType)
    {
        if (string.IsNullOrWhiteSpace(SqlText))
        {
            return null;
        }
        SqlConsoleHistoryItem Item = new(SqlText, ServerType);
        if (fItems.Count > 0 && fItems[^1].SqlText == SqlText)
        {
            fItems[^1] = Item;
        }
        else
        {
            fItems.Add(Item);
        }
        fIndex = fItems.Count - 1;
        SetCurrentSqlText(SqlText);
        return Item;
    }
    /// <summary>
    /// Moves to the previous SQL text in history.
    /// </summary>
    public void Prior()
    {
        if (fItems.Count == 0)
            return;
        if (fIndex > 0)
            fIndex--;
        SetCurrentSqlText(Current?.SqlText);
    }
    /// <summary>
    /// Moves to the next SQL text in history.
    /// </summary>
    public void Next()
    {
        if (fItems.Count == 0)
            return;
        if (fIndex < fItems.Count - 1)
            fIndex++;
        SetCurrentSqlText(Current?.SqlText);
    }

    // ● properties
    /// <summary>
    /// Gets the current history item.
    /// </summary>
    public SqlConsoleHistoryItem Current => fIndex >= 0 && fIndex < fItems.Count ? fItems[fIndex] : null;
    /// <summary>
    /// True when the current item is the first history item.
    /// </summary>
    public bool Bof => fItems.Count == 0 || fIndex <= 0;
    /// <summary>
    /// True when the current item is the last history item.
    /// </summary>
    public bool Eof => fItems.Count == 0 || fIndex >= fItems.Count - 1;
    /// <summary>
    /// Gets the current SQL text.
    /// </summary>
    public string CurrentSqlText => fCurrentSqlText;

    // ● events
    /// <summary>
    /// Occurs when the current SQL text changes.
    /// </summary>
    public event EventHandler CurrentSqlTextChanged;
}
