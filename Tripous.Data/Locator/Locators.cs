/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Resolves locator requests through registered definitions.
/// </summary>
static public class Locators
{
    // ● public
    /// <summary>
    /// Executes a request using the locator named in its context.
    /// </summary>
    static public LocatorResult Execute(LocatorRequest Request)
    {
        ArgumentNullException.ThrowIfNull(Request);
        string Name = Request.Context.LocatorName;
        LocatorDef Definition = string.IsNullOrWhiteSpace(Name) ? null : DataRegistry.Locators.Find(Name);
        return Execute(Definition, Request);
    }
    /// <summary>
    /// Executes a request using a resolved locator definition.
    /// </summary>
    static public LocatorResult Execute(LocatorDef Definition, LocatorRequest Request)
    {
        ArgumentNullException.ThrowIfNull(Request);
        if (Definition == null)
            return new LocatorResult { Status = LocatorResultStatus.InvalidContext, Message = "A registered locator name is required." };

        Definition.CheckDescriptor();
        if (Definition.Parameters.Count > 0)
        {
            LocatorContext Bound = Request.Context.Bind(Definition);
            // A specialized locator may resolve a historical key without a master.
            if (Definition.Parameters.Any(Item => Item.SourceScope == LocatorSourceScope.Row && Bound.Parameters[Item.Name] == null))
            {
                return new LocatorResult { Status = LocatorResultStatus.NoResult };
            }
            Request = new LocatorRequest
            {
                Context = Bound,
                KeyValue = Request.KeyValue,
                SearchTerm = Request.SearchTerm,
                SearchField = Request.SearchField,
                IsMultiRow = Request.IsMultiRow
            };
        }
        Locator Engine = TypeStore.CreateInstance<Locator>(Definition.ClassName);
        return Engine.Execute(Definition, Request);
    }
}
