/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Provides default display formats for CLR types.
/// </summary>
static public class TypeExtensions
{
    // ● static public
    /// <summary>
    /// Returns the configured date or number format, or an empty string for other types.
    /// Integral numbers use a format without decimal places.
    /// </summary>
    static public string GetDefaultFormat(this Type Type)
    {
        if (Type == null)
            return string.Empty;

        Type = Nullable.GetUnderlyingType(Type) ?? Type;
        if (Type.IsEnum)
            return string.Empty;

        return System.Type.GetTypeCode(Type) switch
        {
            TypeCode.Byte or TypeCode.SByte or TypeCode.Int16 or TypeCode.UInt16
                or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 => "0",
            TypeCode.Single or TypeCode.Double or TypeCode.Decimal => Sys.Settings.NumericFormat,
            TypeCode.DateTime => Sys.Settings.DateTimeFormat,
            _ => string.Empty,
        };
    }
}
