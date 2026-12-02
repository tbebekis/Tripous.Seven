/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Holds the application user's identity for a session or request.
/// </summary>
public sealed class UserContext
{
    /// <summary>
    /// Creates a context for a user supplied by the host.
    /// </summary>
    public UserContext(AppUser CurrentUser) => this.CurrentUser = CurrentUser;

    /// <summary>
    /// Gets the user associated with this context.
    /// </summary>
    public AppUser CurrentUser { get; }
    /// <summary>
    /// Gets the active company ID selected by the host for this session or request.
    /// </summary>
    public string CompanyId { get; init; }
    /// <summary>
    /// Gets the authenticated session ID supplied by the host, when available.
    /// </summary>
    public string SessionId { get; init; }
}
