/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Binding information for simple controls (single-line controls, lookup combo-boxes and locator boxes).
/// </summary>
public class ControlBinding: TripousBinding
{
    // ● construction
    /// <summary>
    /// Constructor
    /// </summary>
    public ControlBinding()
    {
    }

    // ● public
    /// <summary>
    /// The control of this binding
    /// </summary>
    public Control Control { get; set; }
    /// <summary>
    /// Refreshes an editor that manages its own controls.
    /// </summary>
    internal Action RefreshAction { get; set; }
    /// <summary>
    /// The bitmap decoded by this binding. Images supplied by the caller remain caller-owned.
    /// </summary>
    internal Bitmap OwnedBitmap { get; set; }
}
