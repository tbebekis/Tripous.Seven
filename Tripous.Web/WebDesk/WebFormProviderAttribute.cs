/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.WebDesk;

/// <summary>
/// Marks a class as a provider for a registered WebDesk form.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public class WebFormProviderAttribute : Attribute
{
    // ● constructor
    /// <summary>
    /// Constructor.
    /// </summary>
    public WebFormProviderAttribute(string WebFormName)
    {
        this.WebFormName = WebFormName;
    }

    // ● properties
    /// <summary>
    /// Gets the registered web form name handled by the provider.
    /// </summary>
    public string WebFormName { get; }
}
