/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Event arguments carrying database connection information.
/// </summary>
public class DbConnectionExplorerEventArgs: EventArgs
{
    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    /// <param name="ConnectionInfo">The connection information.</param>
    public DbConnectionExplorerEventArgs(DbConnectionInfo ConnectionInfo)
    {
        this.ConnectionInfo = ConnectionInfo;
    }

    // ● properties
    /// <summary>
    /// Gets the connection information.
    /// </summary>
    public DbConnectionInfo ConnectionInfo { get; }
}
