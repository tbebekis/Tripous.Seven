/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Provides checks for data field types.
/// </summary>
static public class DataFieldTypeExtensions
{
    // ● static public
    /// <summary>
    /// Returns true for a date or a date and time field.
    /// </summary>
    static public bool IsDateTime(this DataFieldType Value)
        => Value is DataFieldType.Date or DataFieldType.DateTime;
    /// <summary>
    /// Returns true for an integer, floating-point, or decimal field.
    /// </summary>
    static public bool IsNumeric(this DataFieldType Value)
        => Value is DataFieldType.Integer or DataFieldType.Int64 or DataFieldType.Double or DataFieldType.Decimal or DataFieldType.Decimal_;
    /// <summary>
    /// Returns the CLR type used by in-memory columns, or null for an unsupported field type.
    /// Boolean columns store integer values.
    /// </summary>
    static public Type GetNetType(this DataFieldType Value) => Value switch
    {
        DataFieldType.String or DataFieldType.TextBlob => typeof(string),
        DataFieldType.Integer or DataFieldType.Boolean => typeof(int),
        DataFieldType.Int64 => typeof(long),
        DataFieldType.Double => typeof(double),
        DataFieldType.Decimal or DataFieldType.Decimal_ => typeof(decimal),
        DataFieldType.Date or DataFieldType.DateTime => typeof(DateTime),
        DataFieldType.Blob => typeof(byte[]),
        _ => null,
    };
    /// <summary>
    /// Returns the field type corresponding to a CLR type, or None for an unsupported type.
    /// </summary>
    static public DataFieldType GetDataFieldType(this Type Type)
    {
        if (Type == typeof(string) || Type == typeof(char)) return DataFieldType.String;
        if (Type == typeof(bool)) return DataFieldType.Boolean;
        if (Type == typeof(byte) || Type == typeof(sbyte) || Type == typeof(short) || Type == typeof(ushort) || Type == typeof(int)) return DataFieldType.Integer;
        if (Type == typeof(uint) || Type == typeof(long)) return DataFieldType.Int64;
        if (Type == typeof(float) || Type == typeof(double)) return DataFieldType.Double;
        if (Type == typeof(decimal)) return DataFieldType.Decimal;
        if (Type == typeof(DateTime)) return DataFieldType.DateTime;
        if (Type == typeof(byte[])) return DataFieldType.Blob;
        return DataFieldType.None;
    }
}
