/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Supplies editable user levels and the labels shared with the application users list.
/// </summary>
[TypeStore]
public sealed class UserLevelLookupSource : LookupSource
{
    static readonly Lazy<IReadOnlyList<(UserLevel Value, string Text)>> fLevels =
        new(() => BuildLevels(Enum.GetValues<UserLevel>()));

    /// <summary>
    /// Combines distinct single bits in ascending order, ignoring aliases and composite constants.
    /// </summary>
    static IReadOnlyList<(UserLevel Value, string Text)> BuildLevels(UserLevel[] Values)
    {
        UserLevel[] Bits = Values.Where(Value => int.IsPow2((int)Value)).Distinct().Order().ToArray();
        if (Bits.Length > 10)
        {
            throw new InvalidOperationException("The user level list supports at most 10 individual flags.");
        }

        List<(UserLevel Value, string Text)> Result = new() { (UserLevel.None, nameof(UserLevel.None)) };
        foreach (UserLevel Bit in Bits)
        {
            int Count = Result.Count;
            for (int Index = 0; Index < Count; Index++)
            {
                (UserLevel Value, string Text) = Result[Index];
                string Label = Value == UserLevel.None ? Bit.ToString() : $"{Text}, {Bit}";
                Result.Add((Value | Bit, Label));
            }
        }
        return Result.AsReadOnly();
    }

    /// <summary>
    /// Includes all known masks so that existing accounts with combined God privileges remain identifiable.
    /// </summary>
    internal static IReadOnlyList<(UserLevel Value, string Text)> Levels => fLevels.Value;

    /// <summary>
    /// Offers God alone for the bootstrap account and all combinations without God.
    /// </summary>
    public override List<LookupItem> GetList()
    {
        List ??= Levels
            .Where(Item => Item.Value == UserLevel.God || (Item.Value & UserLevel.God) == 0)
            .Select(Item => new LookupItem((int)Item.Value, Item.Text))
            .ToList();
        return List;
    }
}
