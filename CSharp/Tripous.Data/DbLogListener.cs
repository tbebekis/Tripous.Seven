/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Writes logger entries to the system log on the logger worker.
/// Call Register after the target connection and system schema are available.
/// </summary>
public class DbLogListener : LogListener
{
    // ● private fields
    readonly ModuleDef fDefinition;

    // ● constructor
    /// <summary>
    /// Creates an opt-in listener for the specified connection.
    /// </summary>
    public DbLogListener(string ConnectionName = null) : base(false)
    {
        fDefinition = SystemDefs.CreateLogDefinition(ConnectionName);
        fDefinition.SecurityLevel = UserLevel.None;
    }

    // ● public
    /// <summary>
    /// Appends a log entry using an independent module instance and transaction.
    /// </summary>
    public override void ProcessLog(LogEntry Entry)
    {
        SysLogDataModule Module = new();
        Module.Initialize(fDefinition);
        Module.Append(new LogRecord(Entry));
    }
}
