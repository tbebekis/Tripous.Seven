/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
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
}