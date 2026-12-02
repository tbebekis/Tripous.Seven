/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Specifies the structural classification or serialization type of a configuration entry value.
/// </summary>
[TypeStore]
public enum ConfigValueKind
{
    /// <summary>
    /// Text or string primitive scalar value.
    /// </summary>
    String = 0,
    /// <summary>
    /// Whole 32-bit signed integer numeric value.
    /// </summary>
    Integer = 1,
    /// <summary>
    /// Boolean conditional true or false status flag.
    /// </summary>
    Boolean = 2,
    /// <summary>
    /// Calendar date value representation.
    /// </summary>
    Date = 3,
    /// <summary>
    /// Daily time-of-day clock measurement representation.
    /// </summary>
    Time = 4,
    /// <summary>
    /// Double precision binary floating-point representation.
    /// </summary>
    Double = 5,
    /// <summary>
    /// Precise fixed-point decimal financial numeric value.
    /// </summary>
    Decimal = 6,
    /// <summary>
    /// Relational key identifier linking to external lookup source tables.
    /// </summary>
    Lookup = 7,
    /// <summary>
    /// Discrete numeric token tracking an external registered code list.
    /// </summary>
    Enum = 8,
    /// <summary>
    /// Large multi-line plain text or structural data payload.
    /// </summary>
    Memo = 50,
    /// <summary>
    /// Complex structured custom object serialized descriptor mapping.
    /// </summary>
    Object = 100,
}
