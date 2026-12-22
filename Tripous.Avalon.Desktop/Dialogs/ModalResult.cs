/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Defines the result of a modal dialog.
/// </summary>
public enum ModalResult
{
    /// <summary>
    /// No modal result has been assigned.
    /// </summary>
    None,
    /// <summary>
    /// The dialog was accepted.
    /// </summary>
    Ok,
    /// <summary>
    /// The dialog was cancelled.
    /// </summary>
    Cancel
}
