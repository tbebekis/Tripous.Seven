/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.RemoteOps;

/// <summary>
/// Initializes the remote operations subsystem.
/// </summary>
static public class RemOp
{
    // ● private fields
    static readonly object fLock = new();
    static bool fInitialized;

    // ● static public
    /// <summary>
    /// Registers the built-in operations once.
    /// </summary>
    static public void Initialize()
    {
        lock (fLock)
        {
            if (fInitialized)
            {
                return;
            }

            RemoteOperations.RegisterBuiltIns(
                typeof(Ping),
                typeof(DataModuleInitialize),
                typeof(DataModuleInsert),
                typeof(DataModuleGetRowDefaults),
                typeof(DataModuleEdit),
                typeof(DataModuleGetFactBoxes),
                typeof(DataModuleDelete),
                typeof(DataModuleSelectList),
                typeof(DataModuleCommit),
                typeof(LookupGetList),
                typeof(LocatorGetInfo),
                typeof(LocatorExecute));
            fInitialized = true;
        }
    }
}
