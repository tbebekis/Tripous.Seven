/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Provides access to the display metadata of data columns.
/// </summary>
static public class DataColumnExtensions
{
    // ● static public
    /// <summary>
    /// Returns whether the column's IsCheckBox extended property is true.
    /// </summary>
    static public bool IsCheckBox(this DataColumn Column)
        => Column?.ExtendedProperties["IsCheckBox"] is bool Flag && Flag;
}
