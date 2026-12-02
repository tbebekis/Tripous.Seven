/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Specifies the configuration scopes supported by a configuration property definition.
/// </summary>
[Flags]
public enum ConfigScopeFlags
{
    /// <summary>
    /// No configuration scope is supported.
    /// </summary>
    None = 0,
    /// <summary>
    /// The System configuration scope is supported.
    /// </summary>
    System = 1,
    /// <summary>
    /// The Company configuration scope is supported.
    /// </summary>
    Company = 2,
    /// <summary>
    /// The User configuration scope is supported.
    /// </summary>
    User = 4,
    /// <summary>
    /// All configuration scopes are supported.
    /// </summary>
    All = System | Company | User
}
