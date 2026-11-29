/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Lets administrators update existing application user profiles.
/// </summary>
[TypeStore]
public class SysAppUserDataModule : DataModule
{
    // ● internal
    /// <summary>
    /// Identifies the profile fields that the form allows administrators to edit.
    /// </summary>
    static internal bool IsEditableProfileField(string Name)
        => Name is "FullName" or "UserLevelId" or "Email" or "Phone" or "IsActive" or "Remarks";

    // ● protected
    /// <summary>
    /// Keeps the explicit profile projection when automatic schema completion is enabled.
    /// </summary>
    protected override void UpdateTableSchema(ModuleDef Definition, SqlStore Store) { }

    // ● public
    /// <summary>
    /// Rejects creating users through the profile viewer.
    /// </summary>
    public override void CheckCanInsert() => throw new NotSupportedException("This module only updates existing user profiles.");
    /// <summary>
    /// Rejects deleting users through the profile viewer.
    /// </summary>
    public override void CheckCanDelete(object RowId) => throw new NotSupportedException("This module only updates existing user profiles.");
    /// <summary>
    /// Allows updates to existing users and reserves God accounts and privileges for God users.
    /// </summary>
    public override void CheckCanCommit(bool Reselect)
    {
        base.CheckCanCommit(Reselect);
        foreach (DataRow Row in ItemTable.Rows)
        {
            if (Row.RowState is DataRowState.Added or DataRowState.Deleted)
                throw new NotSupportedException("This module only updates existing user profiles.");
            if (Row.RowState != DataRowState.Modified)
                continue;

            UserLevel Original = (UserLevel)Convert.ToInt32(Row["UserLevelId", DataRowVersion.Original]);
            UserLevel Current = (UserLevel)Convert.ToInt32(Row["UserLevelId"]);
            if (UserContext?.CurrentUser?.IsGod != true && ((Original | Current) & UserLevel.God) != 0)
                throw new UnauthorizedAccessException("God accounts and privileges can only be managed by a God user.");
        }
    }
    /// <summary>
    /// Rejects saving edits made on the profile list.
    /// </summary>
    public override void ListSave() => throw new NotSupportedException("User profiles can only be updated through the item form.");
}
