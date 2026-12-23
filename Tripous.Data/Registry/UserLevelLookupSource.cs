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
    /// <summary>
    /// Offers each declared level once, including God for the bootstrap account.
    /// </summary>
    public override List<LookupItem> GetList()
    {
        List ??= Enum.GetValues<UserLevel>()
            .Select(Level => new LookupItem((int)Level, Level.ToString()))
            .ToList();
        return List;
    }
}
