/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Event arguments for locator row selection.
/// </summary>
public class LocatorBoxRowEventArgs: EventArgs
{
    // ● constructors
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="Row">The selected source row.</param>
    public LocatorBoxRowEventArgs(DataRow Row)
    {
        this.Row = Row;
    }

    // ● properties
    /// <summary>
    /// The selected source row.
    /// </summary>
    public DataRow Row { get; }
}
