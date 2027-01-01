/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Provides case-insensitive text comparisons.
/// </summary>
static public class StringExtensions
{
    // ● static public
    /// <summary>
    /// Compares two strings using the invariant culture, ignoring case.
    /// Two null strings compare equal.
    /// </summary>
    static public bool IsSameText(this string A, string B)
        => string.Equals(A, B, StringComparison.InvariantCultureIgnoreCase);
    /// <summary>
    /// Returns true if the instance is nonblank and ends with the specified value.
    /// Performs a case-insensitive check using the invariant culture.
    /// </summary>
    static public bool EndsWithText(this string Instance, string Value)
        => !string.IsNullOrWhiteSpace(Instance) && Instance.EndsWith(Value, StringComparison.InvariantCultureIgnoreCase);
    /// <summary>
    /// Splits a string into words at each uppercase letter.
    /// </summary>
    static public List<string> SplitToWordList(this string Text)
    {
        List<string> Result = new();

        if (string.IsNullOrWhiteSpace(Text))
        {
            return Result;
        }

        StringBuilder CurrentWord = new();

        for (int i = 0; i < Text.Length; i++)
        {
            char C = Text[i];

            if (char.IsUpper(C) && i > 0)
            {
                if (char.IsLower(Text[i - 1]) || (i + 1 < Text.Length && char.IsLower(Text[i + 1])))
                {
                    if (CurrentWord.Length > 0)
                    {
                        Result.Add(CurrentWord.ToString());
                        CurrentWord.Clear();
                    }
                }
            }

            CurrentWord.Append(C);
        }

        if (CurrentWord.Length > 0)
        {
            Result.Add(CurrentWord.ToString());
        }

        return Result;
    }
    /// <summary>
    /// Converts a word to its plural form.
    /// </summary>
    static public string ToPlural(this string Word)
    {
        if (string.IsNullOrWhiteSpace(Word) || Word.Length < 2)
            return Word;

        // ● Rule -us: Status -> Statuses
        if (Word.EndsWith("us", StringComparison.OrdinalIgnoreCase))
            return Word + "es";

        // ● Rule 0: If already plural, do nothing
        // Check for -ies (Categories), -es (Boxes), or just -s (Users)
        if (Word.EndsWith("people", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("ies", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("es", StringComparison.OrdinalIgnoreCase) ||
            (Word.EndsWith("s", StringComparison.OrdinalIgnoreCase) && !Word.EndsWith("ss", StringComparison.OrdinalIgnoreCase)))
        {
            return Word;
        }

        // ● Rule -y: Category -> Categories (consonant + y)
        if (Word.EndsWith("y", StringComparison.OrdinalIgnoreCase) && !"aeiou".Contains(char.ToLowerInvariant(Word[^2])))
            return Word.Substring(0, Word.Length - 1) + "ies";

        // ● Rule -s, -x, -ch, -sh: Box -> Boxes, Dish -> Dishes
        if (Word.EndsWith("s", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("x", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("ch", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("sh", StringComparison.OrdinalIgnoreCase))
            return Word + "es";

        // ● Rule for professional/technical endings: -er, -or, -ar, -ir
        if (Word.EndsWith("er", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("or", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("ar", StringComparison.OrdinalIgnoreCase) ||
            Word.EndsWith("ir", StringComparison.OrdinalIgnoreCase))
            return Word + "s";

        // ● Default fallback (standard -s)
        return Word + "s";
    }
}
