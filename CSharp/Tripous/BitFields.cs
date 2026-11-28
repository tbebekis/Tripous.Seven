/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Provides operations on enum flags.
/// </summary>
static public class BitFields
{
    // ● static public
    /// <summary>
    /// Returns true when all bits in the specified value are present in the mask.
    /// </summary>
    static public bool In<T>(this T Value, T Mask) where T : struct, Enum
        => Mask.HasFlag(Value);
}
