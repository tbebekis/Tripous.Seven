/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Specifies the aggregate operation to be applied to a data column.
/// </summary>
public enum AggregateType
{
    /// <summary>
    /// No aggregate operation.
    /// </summary>
    None,
    /// <summary>
    /// Sum of values.
    /// </summary>
    Sum,
    /// <summary>
    /// Average of values.
    /// </summary>
    Avg,
    /// <summary>
    /// Number of values.
    /// </summary>
    Count,
    /// <summary>
    /// Minimum value.
    /// </summary>
    Min,
    /// <summary>
    /// Maximum value.
    /// </summary>
    Max,
}
