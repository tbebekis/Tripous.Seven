/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.WebDesk;

/// <summary>
/// Default provider for standard WebDesk forms.
/// </summary>
public class StandardWebFormProvider : WebFormProvider
{
    // ● protected
    /// <summary>
    /// Returns the HTML markup for the form.
    /// </summary>
    protected override Task<string> GetHtmlAsync(WebFormProviderContext Context)
    {
        return Context.ViewToStringConverter.ViewToStringAsync(Context.Form.ViewName, Context.Form);
    }
}
