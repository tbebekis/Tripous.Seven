/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Provides a desktop editor for a complex configuration property.
/// </summary>
public interface IConfigEditor
{
    // ● public
    /// <summary>
    /// Loads a configuration value into the editor.
    /// </summary>
    void LoadValue(ConfigPropertyDef Def, string Value);
    /// <summary>
    /// Returns the edited configuration value.
    /// </summary>
    string SaveValue();
}
