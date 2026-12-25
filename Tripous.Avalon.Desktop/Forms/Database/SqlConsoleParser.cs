/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Separates console statements without interpreting delimiters inside SQL tokens.
/// </summary>
static internal class SqlConsoleParser
{
    /// <summary>
    /// Tests for characters that can continue an unquoted identifier.
    /// </summary>
    static bool IsWordPart(char Ch)
    {
        return char.IsLetterOrDigit(Ch) || Ch is '_' or '$';
    }
    /// <summary>
    /// Skips a quoted string or identifier, including doubled closing quotes.
    /// </summary>
    static int QuoteEnd(string Text, int Index, char End, bool Escapes)
    {
        Index++;
        while (Index < Text.Length)
        {
            char Ch = Text[Index++];
            if (Escapes && Ch == '\\' && Index < Text.Length)
            {
                Index++;
            }
            else if (Ch == End)
            {
                if (Index == Text.Length || Text[Index] != End)
                {
                    break;
                }
                Index++;
            }
        }
        return Index;
    }
    /// <summary>
    /// Skips a literal with a provider-specific closing delimiter.
    /// </summary>
    static int LiteralEnd(string Text, int Start, string Delimiter)
    {
        int End = Text.IndexOf(Delimiter, Start, StringComparison.Ordinal);
        return End < 0 ? Text.Length : End + Delimiter.Length;
    }
    /// <summary>
    /// Returns the first position after a quoted token, or the starting position for ordinary SQL.
    /// </summary>
    static int TokenEnd(string Text, int Index, DbServerType ServerType)
    {
        char Ch = Text[Index];
        bool PostgreSql = ServerType == DbServerType.PostgreSql;
        if (Ch is '\'' or '"')
        {
            bool Escape = ServerType == DbServerType.MySql || PostgreSql && Ch == '\'' && Index > 0
                && (Text[Index - 1] is 'E' or 'e') && (Index == 1 || !IsWordPart(Text[Index - 2]));
            return QuoteEnd(Text, Index, Ch, Escape);
        }
        if (Ch == '[' && ServerType is DbServerType.MsSql or DbServerType.Sqlite)
        {
            return QuoteEnd(Text, Index, ']', false);
        }
        if (Ch == '`' && ServerType is DbServerType.MySql or DbServerType.Sqlite)
        {
            return QuoteEnd(Text, Index, Ch, false);
        }
        if (Index > 0 && IsWordPart(Text[Index - 1]))
        {
            return Index;
        }
        if (PostgreSql && Ch == '$')
        {
            int End = Index + 1;
            if (End < Text.Length && (char.IsLetter(Text[End]) || Text[End] == '_'))
            {
                while (End < Text.Length && (char.IsLetterOrDigit(Text[End]) || Text[End] == '_'))
                {
                    End++;
                }
            }
            if (End < Text.Length && Text[End] == '$')
            {
                return LiteralEnd(Text, End + 1, Text[Index..(End + 1)]);
            }
        }
        if ((ServerType is DbServerType.Oracle or DbServerType.Firebird) && (Ch is 'q' or 'Q')
            && Index + 2 < Text.Length && Text[Index + 1] == '\'')
        {
            char Open = Text[Index + 2];
            int Pair = "([{<".IndexOf(Open);
            char Close = Pair < 0 ? Open : ")]}>"[Pair];
            return LiteralEnd(Text, Index + 3, Close + "'");
        }
        return Index;
    }
    /// <summary>
    /// Skips a block comment, accounting for nesting in providers that support it.
    /// </summary>
    static int BlockEnd(string Text, int Index, DbServerType ServerType)
    {
        bool Nested = ServerType is DbServerType.PostgreSql or DbServerType.MsSql or DbServerType.Firebird;
        int Depth = 1;
        Index += 2;
        while (Index < Text.Length && Depth > 0)
        {
            if (Text.AsSpan(Index).StartsWith("*/", StringComparison.Ordinal))
            {
                Depth--;
                Index += 2;
            }
            else if (Nested && Text.AsSpan(Index).StartsWith("/*", StringComparison.Ordinal))
            {
                Depth++;
                Index += 2;
            }
            else
            {
                Index++;
            }
        }
        return Index;
    }
    /// <summary>
    /// Preserves SQL comments and hints, discards console comment lines and identifies the outer command.
    /// Only a semicolon separates statements. The final delimiter is optional.
    /// </summary>
    internal static IEnumerable<(string Text, string Name)> Parse(string Text, DbServerType ServerType)
    {
        StringBuilder Sql = new();
        string Name = null;
        bool LineStart = true;
        bool MySql = ServerType == DbServerType.MySql;
        int Depth = 0;
        int Index = 0;
        while (Index <= Text.Length)
        {
            if (Index == Text.Length || Text[Index] == ';' && Depth == 0)
            {
                if (Name != null)
                {
                    yield return (Sql.ToString().Trim(), Name);
                }
                Sql.Clear();
                Name = null;
                LineStart = false;
                Index++;
                continue;
            }

            char Ch = Text[Index];
            if (char.IsWhiteSpace(Ch))
            {
                LineStart |= Ch is '\r' or '\n';
                Sql.Append(Ch);
                Index++;
                continue;
            }
            bool ConsoleComment = LineStart && (Text.AsSpan(Index).StartsWith("//", StringComparison.Ordinal)
                || Text.AsSpan(Index).StartsWith("##", StringComparison.Ordinal));
            LineStart = false;
            int Start = Index;
            bool LineComment = Text.AsSpan(Index).StartsWith("--", StringComparison.Ordinal)
                && (!MySql || Index + 2 == Text.Length || char.IsWhiteSpace(Text[Index + 2]));
            if (ConsoleComment || LineComment || MySql && Ch == '#')
            {
                while (Index < Text.Length && Text[Index] is not ('\r' or '\n'))
                {
                    Index++;
                }
                if (!ConsoleComment)
                {
                    Sql.Append(Text, Start, Index - Start);
                }
                continue;
            }
            if (Text.AsSpan(Index).StartsWith("/*", StringComparison.Ordinal))
            {
                Index = BlockEnd(Text, Index, ServerType);
                Sql.Append(Text, Start, Index - Start);
                continue;
            }

            Index = TokenEnd(Text, Start, ServerType);
            if (Index == Start)
            {
                Index++;
                if (Ch == '(')
                {
                    Depth++;
                }
                else if (Ch == ')' && Depth > 0)
                {
                    Depth--;
                }
                else if (char.IsLetter(Ch) || Ch == '_')
                {
                    while (Index < Text.Length && IsWordPart(Text[Index]))
                    {
                        Index++;
                    }
                    if (Name == null || Name == "with" && Depth == 0)
                    {
                        string Word = Text[Start..Index].ToLowerInvariant();
                        if (Name == null || Word is "select" or "insert" or "update" or "delete" or "merge")
                        {
                            Name = Word;
                        }
                    }
                }
            }
            Name ??= string.Empty;
            Sql.Append(Text, Start, Index - Start);
        }
    }
}
