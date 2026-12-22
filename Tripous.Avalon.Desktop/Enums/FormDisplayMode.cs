/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;


/// <summary>
/// Indicates how a form is opened and hosted.
/// </summary>
public enum FormDisplayMode
{
    /// <summary>
    /// Opens the form in the main UI, typically inside a tab.
    /// Full functionality is available.
    /// </summary>
    TabItem,
    /// <summary>
    /// Opens the form in a modal dialog window.
    /// Enables OK/Cancel semantics and result returning.
    /// </summary>
    Dialog,
}