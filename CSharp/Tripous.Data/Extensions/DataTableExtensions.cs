/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Provides operations on in-memory data tables.
/// </summary>
static public class DataTableExtensions
{
    // ● static public
    /// <summary>
    /// Returns the first column whose name matches the specified field name, ignoring case.
    /// Returns null when the table, field name, or matching column is missing.
    /// </summary>
    static public DataColumn FindColumn(this DataTable Table, string FieldName)
    {
        if (Table == null || string.IsNullOrWhiteSpace(FieldName))
            return null;

        foreach (DataColumn Column in Table.Columns)
        {
            if (FieldName.IsSameText(Column.ColumnName))
                return Column;
        }

        return null;
    }
}
