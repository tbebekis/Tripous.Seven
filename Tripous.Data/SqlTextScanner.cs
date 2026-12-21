/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Identifies quoted SQL text, quoted identifiers and comments while scanning SQL.
/// </summary>
static internal class SqlTextScanner
{
    // ● internal
    /// <summary>
    /// Adds the provider's row limit to the outer result of a list SELECT.
    /// </summary>
    static internal string ApplyLimit(string SqlText, int RowLimit, DbServerType ServerType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(SqlText);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(RowLimit);
        bool PostgreSql = ServerType == DbServerType.PostgreSql;
        bool Firebird = ServerType == DbServerType.Firebird;
        bool MySql = ServerType == DbServerType.MySql;
        bool MsSql = ServerType == DbServerType.MsSql;
        bool Oracle = ServerType == DbServerType.Oracle;
        int Index = 0;
        int Depth = 0;
        int LastCodeEnd = 0;
        int LockClauseStart = -1;
        int SelectStart = -1;
        int TopOffset = -1;
        int QueryHintStart = -1;
        bool Compound = false;
        bool Ordered = false;
        bool AfterSelect = false;
        while (Index < SqlText.Length)
        {
            int Start = Index;
            if (MySql && SqlText.AsSpan(Index).StartsWith("/*!", StringComparison.Ordinal))
                throw new InvalidOperationException("MySQL list SELECTs must not contain executable comments.");
            bool Comment = StartsLineComment(SqlText, Index, ServerType)
                || SqlText.AsSpan(Index).StartsWith("/*", StringComparison.Ordinal);
            if (SkipProtectedRegion(SqlText, ref Index, ServerType))
            {
                if (!Comment)
                {
                    LastCodeEnd = Index;
                    AfterSelect = false;
                }
                continue;
            }
            char Ch = SqlText[Index];
            if (Ch == '(' || (PostgreSql && Ch == '['))
                Depth++;
            else if (Ch == ')' || (PostgreSql && Ch == ']'))
                Depth--;
            if (char.IsLetter(Ch) || Ch == '_')
            {
                Index++;
                while (Index < SqlText.Length && (char.IsLetterOrDigit(SqlText[Index]) || SqlText[Index] == '_' || SqlText[Index] == '$'))
                    Index++;
                bool Parameter = Start > 0 && (SqlText[Start - 1] == ':' || SqlText[Start - 1] == '@' || SqlText[Start - 1] == '$');
                var Word = SqlText.AsSpan(Start, Index - Start);
                if (MySql && Depth == 0 && !Parameter && LockClauseStart < 0
                    && (Word.Equals("for", StringComparison.OrdinalIgnoreCase) || Word.Equals("lock", StringComparison.OrdinalIgnoreCase)))
                    LockClauseStart = LastCodeEnd;
                if (MsSql && Depth == 0 && !Parameter)
                {
                    if ((AfterSelect && Word.Equals("top", StringComparison.OrdinalIgnoreCase))
                        || (Ordered && (Word.Equals("offset", StringComparison.OrdinalIgnoreCase) || Word.Equals("fetch", StringComparison.OrdinalIgnoreCase))))
                        throw new InvalidOperationException($"List SELECTs must not specify a top-level {Word}; Tripous applies the row limit.");

                    bool Select = Word.Equals("select", StringComparison.OrdinalIgnoreCase);
                    bool Modifier = AfterSelect && (Word.Equals("distinct", StringComparison.OrdinalIgnoreCase) || Word.Equals("all", StringComparison.OrdinalIgnoreCase));
                    if (Select && SelectStart < 0)
                    {
                        SelectStart = Start;
                        TopOffset = Index;
                    }
                    else if (Modifier && TopOffset == LastCodeEnd && !Compound)
                    {
                        TopOffset = Index;
                    }

                    AfterSelect = Select || Modifier;
                    Compound |= Word.Equals("union", StringComparison.OrdinalIgnoreCase)
                        || Word.Equals("intersect", StringComparison.OrdinalIgnoreCase)
                        || Word.Equals("except", StringComparison.OrdinalIgnoreCase);
                    Ordered |= Word.Equals("order", StringComparison.OrdinalIgnoreCase);
                    if (Word.Equals("option", StringComparison.OrdinalIgnoreCase))
                        QueryHintStart = LastCodeEnd;
                }
                if (Depth == 0 && !Parameter && (
                    (!Firebird && !MsSql && !Oracle && Word.Equals("limit", StringComparison.OrdinalIgnoreCase))
                    || ((PostgreSql || Firebird || Oracle) && Word.Equals("fetch", StringComparison.OrdinalIgnoreCase))
                    || (Oracle && (Word.Equals("offset", StringComparison.OrdinalIgnoreCase) || Word.Equals("for", StringComparison.OrdinalIgnoreCase)))
                    || (Firebird && (Word.Equals("offset", StringComparison.OrdinalIgnoreCase)
                        || Word.Equals("rows", StringComparison.OrdinalIgnoreCase)
                        || (AfterSelect && (Word.Equals("first", StringComparison.OrdinalIgnoreCase)
                            || Word.Equals("skip", StringComparison.OrdinalIgnoreCase)))))))
                    throw new InvalidOperationException($"List SELECTs must not specify a top-level {Word}; Tripous applies the row limit.");
                if (!MsSql)
                    AfterSelect = Firebird && Depth == 0 && !Parameter && Word.Equals("select", StringComparison.OrdinalIgnoreCase);
                LastCodeEnd = Index;
                continue;
            }
            Index++;
            if (!char.IsWhiteSpace(Ch))
            {
                LastCodeEnd = Index;
                AfterSelect = false;
            }
        }
        if (LastCodeEnd > 0 && SqlText[LastCodeEnd - 1] == ';')
        {
            LastCodeEnd--;
            if (Oracle)
                SqlText = SqlText.Remove(LastCodeEnd, 1);
        }
        if (MsSql)
        {
            if (SelectStart < 0)
                throw new InvalidOperationException("A SQL Server list query requires an outer SELECT.");
            if (!Compound)
            {
                string Separator = TopOffset < SqlText.Length && !char.IsWhiteSpace(SqlText[TopOffset]) ? " " : "";
                return SqlText.Insert(TopOffset, $" TOP ({RowLimit}){Separator}");
            }
            int QueryEnd = QueryHintStart >= 0 ? QueryHintStart : LastCodeEnd;
            if (Ordered)
                return SqlText.Insert(QueryEnd, $" OFFSET 0 ROWS FETCH NEXT {RowLimit} ROWS ONLY");

            return SqlText[..SelectStart] + $"SELECT TOP ({RowLimit}) * FROM (" + SqlText[SelectStart..QueryEnd]
                + ") AS TripousList" + SqlText[QueryEnd..];
        }
        if (LockClauseStart >= 0)
        {
            string Separator = char.IsWhiteSpace(SqlText[LockClauseStart]) ? "" : " ";
            return SqlText.Insert(LockClauseStart, $" LIMIT {RowLimit}{Separator}");
        }
        return SqlText.Insert(LastCodeEnd, (Firebird || Oracle) ? $" FETCH FIRST {RowLimit} ROWS ONLY" : $" LIMIT {RowLimit}");
    }

    /// <summary>
    /// Moves only the final ORDER BY to the filtered result. Explicit paging in a
    /// SelectView uses the order to choose its rows and must stay inside the query.
    /// </summary>
    static internal string ExtractOrderBy(ref string Sql, DbServerType ServerType)
    {
        var Tokens = OuterTokens(Sql, ServerType);
        int Order = -1;
        int Select = -1;
        int From = -1;
        for (int I = 0; I < Tokens.Count; I++)
        {
            string Word = Tokens[I].Text;
            if (Word.Equals("select", StringComparison.OrdinalIgnoreCase) && Select < 0)
            {
                Select = I;
            }
            if (Word.Equals("from", StringComparison.OrdinalIgnoreCase) && From < 0)
            {
                From = I;
            }
            if (Word.Equals("order", StringComparison.OrdinalIgnoreCase) && I + 1 < Tokens.Count
                && Tokens[I + 1].Text.Equals("by", StringComparison.OrdinalIgnoreCase))
            {
                Order = I;
            }
            if (Order >= 0 && (Word.Equals("limit", StringComparison.OrdinalIgnoreCase)
                || Word.Equals("offset", StringComparison.OrdinalIgnoreCase)
                || Word.Equals("fetch", StringComparison.OrdinalIgnoreCase)
                || (ServerType == DbServerType.Firebird && Word.Equals("rows", StringComparison.OrdinalIgnoreCase))))
            {
                return "";
            }
        }
        if (Order < 0 || Select < 0 || Select + 1 >= Order)
        {
            return "";
        }

        int First = Select + 1;
        if (Tokens[First].Text.Equals("distinct", StringComparison.OrdinalIgnoreCase)
            || Tokens[First].Text.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            First++;
        }
        if ((ServerType == DbServerType.MsSql && Tokens[First].Text.Equals("top", StringComparison.OrdinalIgnoreCase))
            || (ServerType == DbServerType.Firebird && (Tokens[First].Text.Equals("first", StringComparison.OrdinalIgnoreCase)
                || Tokens[First].Text.Equals("skip", StringComparison.OrdinalIgnoreCase))))
        {
            return "";
        }

        int Start = Tokens[Order].Start;
        StringBuilder Sort = new(Sql[Start..]);
        // Resolve the original source columns before they go out of scope.
        // Work backwards to keep source offsets valid across replacements.
        int End = Tokens.Count;
        for (int I = Tokens.Count - 1; I > Order; I--)
        {
            if (I != Order + 1 && Tokens[I].Text != ",")
            {
                continue;
            }

            int Key = I + 1;
            int Last = Key;
            while (Last + 2 < End && Tokens[Last + 1].Text == ".")
            {
                Last += 2;
            }
            if (Key >= End)
            {
                return "";
            }

            string Word = Tokens[Key].Text;
            bool Simple = Last + 1 == End
                || Tokens[Last + 1].Text.ToUpperInvariant() is "ASC" or "DESC" or "NULLS" or "COLLATE";
            if (!Simple && ServerType != DbServerType.MsSql)
            {
                // A computed sort may depend on table aliases inside the query.
                return "";
            }
            if (Simple && !char.IsDigit(Word[0]) && From > First)
            {
                string Field = ProjectedField(Tokens, First, From, Key, Last);
                if (Field == null)
                {
                    // A hidden sort column is visible only in the original query.
                    // SQL Server requires an explicit output column for this wrapper.
                    if (ServerType == DbServerType.MsSql)
                    {
                        throw new InvalidOperationException($"Include the ORDER BY field '{Tokens[Last].Text}' in the filtered SELECT or use its output alias.");
                    }
                    return "";
                }
                if (Last > Key || Field != Word)
                {
                    int Offset = Tokens[Key].Start - Start;
                    Sort.Remove(Offset, Tokens[Last].Start + Tokens[Last].Text.Length - Tokens[Key].Start);
                    Sort.Insert(Offset, Field);
                }
            }
            End = I;
        }
        Sql = Sql[..Start] + "\n";
        return "\n" + Sort;
    }

    /// <summary>
    /// Resolves simple column references against the outer SELECT list, including
    /// aliases such as C.Name AS Customer and wildcard projections.
    /// </summary>
    static string ProjectedField(List<(int Start, string Text)> Tokens, int First, int From, int Key, int Last)
    {
        string Name = Tokens[Last].Text;
        string Candidate = null;
        for (int End = First; End <= From; End++)
        {
            if (End != From && Tokens[End].Text != ",")
            {
                continue;
            }
            if (End <= First)
            {
                return null;
            }

            string Output = Tokens[End - 1].Text;
            if (Output == "*" || SameIdentifier(Output, Name))
            {
                if (Key == Last)
                {
                    return Name;
                }
                Candidate = Name;
            }
            int Column = First;
            while (Column + 2 < End && Tokens[Column + 1].Text == ".")
            {
                Column += 2;
            }
            int Extra = End - Column - 1;
            bool Alias = Extra == 1 || (Extra == 2 && Tokens[Column + 1].Text.Equals("as", StringComparison.OrdinalIgnoreCase));
            if (Alias && SameIdentifier(Tokens[Column].Text, Name))
            {
                if (Key == Last || Column == First)
                {
                    Candidate = Output;
                }
                else if (SameIdentifier(Tokens[Column - 2].Text, Tokens[Last - 2].Text))
                {
                    return Output;
                }
            }
            First = End + 1;
        }
        return Candidate;
    }

    /// <summary>
    /// Compares identifiers even when a reference omits the projection's delimiters.
    /// </summary>
    static bool SameIdentifier(string Left, string Right)
    {
        if (Left.Length > 1 && Left[0] is '"' or '[' or '`')
        {
            Left = Left[1..^1];
        }
        if (Right.Length > 1 && Right[0] is '"' or '[' or '`')
        {
            Right = Right[1..^1];
        }
        return Left.Equals(Right, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Reads outer SQL tokens with source offsets. Comments are whitespace and
    /// nested queries, window specifications and quoted regions are opaque.
    /// </summary>
    static List<(int Start, string Text)> OuterTokens(string Sql, DbServerType ServerType)
    {
        List<(int Start, string Text)> Result = new();
        int Depth = 0;
        int Index = 0;
        while (Index < Sql.Length)
        {
            int Start = Index;
            char Ch = Sql[Index];
            bool Comment = StartsLineComment(Sql, Index, ServerType) || Sql.AsSpan(Index).StartsWith("/*");
            if (SkipProtectedRegion(Sql, ref Index, ServerType))
            {
                if (!Comment && Depth == 0)
                {
                    Result.Add((Start, Sql[Start..Index]));
                }
                continue;
            }

            Index++;
            if (Ch == '(' || (Ch == '[' && ServerType == DbServerType.PostgreSql))
            {
                Depth++;
            }
            else if (Ch == ')' || (Ch == ']' && ServerType == DbServerType.PostgreSql))
            {
                Depth--;
            }
            if (Depth != 0 || char.IsWhiteSpace(Ch))
            {
                continue;
            }
            if (IsPostgreSqlIdentifierPart(Ch) || Ch is '@' or ':')
            {
                while (Index < Sql.Length && IsPostgreSqlIdentifierPart(Sql[Index]))
                {
                    Index++;
                }
            }
            Result.Add((Start, Sql[Start..Index]));
        }
        return Result;
    }

    /// <summary>
    /// Removes a trailing statement terminator and adds a newline so appended SQL
    /// remains executable when the statement ends with a line comment.
    /// </summary>
    static internal string PrepareForAppend(string SqlText, DbServerType ServerType = DbServerType.Sqlite)
    {
        ArgumentNullException.ThrowIfNull(SqlText);
        int Index = 0;
        int LastCodeEnd = 0;
        while (Index < SqlText.Length)
        {
            bool Comment = StartsLineComment(SqlText, Index, ServerType)
                || SqlText.AsSpan(Index).StartsWith("/*", StringComparison.Ordinal);
            if (SkipProtectedRegion(SqlText, ref Index, ServerType))
            {
                if (!Comment)
                    LastCodeEnd = Index;
                continue;
            }
            if (!char.IsWhiteSpace(SqlText[Index]))
                LastCodeEnd = Index + 1;
            Index++;
        }
        if (LastCodeEnd > 0 && SqlText[LastCodeEnd - 1] == ';')
            SqlText = SqlText.Remove(LastCodeEnd - 1, 1);
        return SqlText + "\n";
    }
    /// <summary>
    /// Advances past a quoted region or comment starting at the current index.
    /// Returns false without changing the index when no such region starts there.
    /// </summary>
    static internal bool SkipProtectedRegion(string SqlText, ref int Index, DbServerType ServerType = DbServerType.Sqlite)
    {
        bool PostgreSql = ServerType == DbServerType.PostgreSql;
        bool MySql = ServerType == DbServerType.MySql;
        char Ch = SqlText[Index];
        if (PostgreSql && Ch == '$' && (Index == 0 || !IsPostgreSqlIdentifierPart(SqlText[Index - 1])))
        {
            int End = Index + 1;
            if (End < SqlText.Length && (char.IsLetter(SqlText[End]) || SqlText[End] == '_'))
            {
                End++;
                while (End < SqlText.Length && SqlText[End] != '$' && IsPostgreSqlIdentifierPart(SqlText[End]))
                    End++;
            }
            if (End < SqlText.Length && SqlText[End] == '$')
            {
                string Delimiter = SqlText.Substring(Index, End - Index + 1);
                int Close = SqlText.IndexOf(Delimiter, End + 1, StringComparison.Ordinal);
                Index = Close < 0 ? SqlText.Length : Close + Delimiter.Length;
                return true;
            }
        }
        if (Ch == '\'' || Ch == '"' || (!PostgreSql && Ch == '`') || (!PostgreSql && !MySql && Ch == '['))
        {
            bool EscapeString = (MySql && (Ch is '\'' or '"'))
                || (PostgreSql && Ch == '\'' && Index > 0 && (SqlText[Index - 1] is 'E' or 'e')
                    && (Index == 1 || !IsPostgreSqlIdentifierPart(SqlText[Index - 2])));
            char End = Ch == '[' ? ']' : Ch;
            Index++;
            while (Index < SqlText.Length)
            {
                char Current = SqlText[Index++];
                if (EscapeString && Current == '\\' && Index < SqlText.Length)
                    Index++;
                else if (Current == End)
                {
                    if (Index < SqlText.Length && SqlText[Index] == End)
                        Index++;
                    else
                        break;
                }
            }
            return true;
        }
        if (StartsLineComment(SqlText, Index, ServerType))
        {
            Index += Ch == '#' ? 1 : 2;
            while (Index < SqlText.Length && SqlText[Index] != '\n' && SqlText[Index] != '\r')
                Index++;
            return true;
        }
        if (Ch == '/' && Index + 1 < SqlText.Length && SqlText[Index + 1] == '*')
        {
            Index += 2;
            int Depth = 1;
            while (Depth > 0 && Index + 1 < SqlText.Length)
            {
                if (SqlText[Index] == '*' && SqlText[Index + 1] == '/')
                {
                    Depth--;
                    Index += 2;
                }
                else if ((PostgreSql || ServerType == DbServerType.MsSql) && SqlText[Index] == '/' && SqlText[Index + 1] == '*')
                {
                    Depth++;
                    Index += 2;
                }
                else
                    Index++;
            }
            if (Depth > 0)
                Index = SqlText.Length;
            return true;
        }
        return false;
    }

    // ● private
    static bool StartsLineComment(string SqlText, int Index, DbServerType ServerType)
    {
        bool MySql = ServerType == DbServerType.MySql;
        return (MySql && SqlText[Index] == '#') || (SqlText.AsSpan(Index).StartsWith("--", StringComparison.Ordinal)
            && (!MySql || (Index + 2 < SqlText.Length
                && (char.IsWhiteSpace(SqlText[Index + 2]) || char.IsControl(SqlText[Index + 2])))));
    }
    static bool IsPostgreSqlIdentifierPart(char Ch) => char.IsLetterOrDigit(Ch) || Ch is '_' or '$';
}
