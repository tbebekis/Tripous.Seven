/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

using System.Data;
using Tripous.Logging;

namespace Tripous.Data.Logging;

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
        fDefinition = SystemDefs.CreateSysLogModule(ConnectionName);
        fDefinition.SecurityLevel = UserLevel.None;
    }

    // ● private
    /// <summary>
    /// Maps a log entry to the fields of the system log table.
    /// </summary>
    static void FillRow(DataRow Row, LogEntry Entry)
    {
        Row["Id"] = Entry.Id;
        Row["LogYear"] = Entry.TimeStamp.Year;
        Row["LogMonth"] = Entry.TimeStamp.Month;
        Row["LogDayOfMonth"] = Entry.TimeStamp.Day;
        Row["LogTime"] = Entry.TimeStampText;
        Row["LogUser"] = Entry.User ?? string.Empty;
        Row["LogHost"] = Entry.Host;
        Row["LogLevel"] = Entry.LevelText;
        Row["LogSource"] = Entry.Source;
        Row["LogScope"] = Entry.ScopeId;
        Row["LogEventId"] = Entry.EventId;
        Row["LogMessage"] = new LogRecord(Entry).MessageFull();
    }

    // ● public
    /// <summary>
    /// Appends a log entry using an independent module instance and transaction.
    /// </summary>
    public override void ProcessLog(LogEntry Entry)
    {
        SysLogDataModule Module = new();
        Module.Initialize(fDefinition);
        Module.Append(Row => FillRow(Row, Entry));
    }
}
