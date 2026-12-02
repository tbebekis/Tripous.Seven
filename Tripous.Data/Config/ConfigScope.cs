/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Specifies the target organizational layer or visibility context for a configuration property.
/// </summary>
[TypeStore]
public enum ConfigScope
{
    /// <summary>
    /// Global application-wide configuration layer.
    /// </summary>
    System = 0,
    /// <summary>
    /// Tenant or company-specific configuration layer.
    /// </summary>
    Company = 1,
    /// <summary>
    /// End-user personalized configuration layer.
    /// </summary>
    User = 2
}
