/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Provides read-only access to application user profiles for administrators.
/// </summary>
[TypeStore]
public class SysAppUserDataModule : DataModule
{
    // ● protected
    /// <summary>
    /// Keeps the explicit profile projection when automatic schema completion is enabled.
    /// </summary>
    protected override void UpdateTableSchema(ModuleDef Definition, SqlStore Store) { }

    // ● public
    /// <summary>
    /// Rejects creating users through the profile viewer.
    /// </summary>
    public override void CheckCanInsert() => throw new NotSupportedException("Application user profiles are read-only.");
    /// <summary>
    /// Rejects deleting users through the profile viewer.
    /// </summary>
    public override void CheckCanDelete(object RowId) => throw new NotSupportedException("Application user profiles are read-only.");
    /// <summary>
    /// Rejects saving user profile changes.
    /// </summary>
    public override void CheckCanCommit(bool Reselect) => throw new NotSupportedException("Application user profiles are read-only.");
    /// <summary>
    /// Rejects saving edits made on the profile list.
    /// </summary>
    public override void ListSave() => throw new NotSupportedException("Application user profiles are read-only.");
}
