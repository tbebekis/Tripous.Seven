/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Identifies the UI surfaces on which a command may appear.
/// </summary>
[Flags]
public enum CommandPlace
{
    /// <summary>
    /// No predefined placement.
    /// </summary>
    None = 0,
    /// <summary>
    /// The command may appear in a menu.
    /// </summary>
    Menu = 1,
    /// <summary>
    /// The command may appear in a toolbar.
    /// </summary>
    ToolBar = 2,
    /// <summary>
    /// The command may appear in a tree view.
    /// </summary>
    TreeView = 4,
}
