/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Serializable data for the built-in item information FactBox.
/// </summary>
public class ItemStandardInfoFactBoxData
{
    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    public ItemStandardInfoFactBoxData()
    {
    }

    // ● properties
    /// <summary>
    /// The current item row information.
    /// </summary>
    public Dictionary<string, object> ItemInfo { get; set; } = new();
    /// <summary>
    /// The item module structure information.
    /// </summary>
    public DataModuleStructureFactBoxData Structure { get; set; }
}
