/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Defines the versioned Tripous system schema for a database connection.
/// The SYS_INI bootstrap table is created separately by DbIni.
/// </summary>
static public class SystemSchema
{
    // ● constants
    /// <summary>
    /// Identifies the initial company created by the system schema.
    /// </summary>
    public const string DefaultCompanyId = "CC0A4BB8-B948-42F2-ABF2-D6C8C61EA8DD";

    // ● static public
    /// <summary>
    /// Registers the system schema versions for a connection. Call Schema.Execute to apply them.
    /// </summary>
    static public Schema Register(string ConnectionName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ConnectionName);
        Schema Result = Schemas.FindOrAdd("System", ConnectionName);
        new SystemSchemaVersion1().Register(Result);
        return Result;
    }
}
