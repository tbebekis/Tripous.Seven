/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Represents a connection string property value.
/// </summary>
public class DbConProp
{
    // ● public
    /// <summary>
    /// Returns the property name for diagnostics.
    /// </summary>
    public override string ToString() => Keyword ?? PropType.ToString();

    // ● properties
    /// <summary>
    /// Gets or sets the input keyword, including the original spelling of unmodeled options.
    /// </summary>
    public string Keyword { get; set; }

    /// <summary>
    /// Gets or sets the connection property type.
    /// </summary>
    public DbConPropType PropType { get; set; }
    /// <summary>
    /// Gets or sets the property value.
    /// </summary>
    public string Value { get; set; } = "";
}
