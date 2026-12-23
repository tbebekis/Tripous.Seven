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
        => Name is "FullName" or "UserLevelId" or "CultureCode" or "Email" or "Phone" or "IsActive" or "Remarks";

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
    /// Protects the first God account and checks changes to account activation.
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

            foreach (DataColumn Column in ItemTable.Columns)
            {
                if (Column.ColumnName != ItemTable.KeyField && !IsEditableProfileField(Column.ColumnName)
                    && !Equals(Row[Column, DataRowVersion.Current], Row[Column, DataRowVersion.Original]))
                {
                    throw new InvalidOperationException($"The profile field '{Column.ColumnName}' cannot be changed.");
                }
            }

            AppUser Actor = UserContext?.CurrentUser;
            UserLevel OriginalLevel = UserLevels.FromId(Row["UserLevelId", DataRowVersion.Original]);
            UserLevel CurrentLevel = UserLevels.FromId(Row["UserLevelId"]);
            bool WasActive = Sys.ToBoolean(Row["IsActive", DataRowVersion.Original]);
            bool IsActive = Sys.ToBoolean(Row["IsActive"]);

            if (OriginalLevel == UserLevel.God)
            {
                if (Actor?.IsGod != true || CurrentLevel != OriginalLevel || !IsActive)
                {
                    throw new UnauthorizedAccessException("The God account must remain active and keep its user level.");
                }
            }
            else if (CurrentLevel == UserLevel.God)
            {
                throw new UnauthorizedAccessException("God privileges can only be assigned during first run.");
            }

            if (WasActive != IsActive)
            {
                if (Actor?.IsActive != true || !(Actor.IsGod || Actor.IsAdmin))
                {
                    throw new UnauthorizedAccessException("Only an active administrator or God user can change account activation.");
                }
                if (!IsActive && string.Equals(Actor.Id, Convert.ToString(Row["Id", DataRowVersion.Original]), StringComparison.OrdinalIgnoreCase))
                {
                    throw new UnauthorizedAccessException("You cannot deactivate your own account.");
                }
            }
        }
    }
    /// <summary>
    /// Applies permitted profile values to the current database row.
    /// </summary>
    public override JsonDataModule JsonCommit(JsonDataModule Source)
    {
        ValidateJsonItemTree(Source);
        JsonDataTable Packet = Source.Tables.Single();
        if (Packet.Rows?.Count != 1 || Packet.Deleted?.Count > 0
            || Packet.Rows[0]?.State != (int)DataRowState.Modified)
        {
            throw new InvalidOperationException("An updated user profile is required.");
        }

        // Reject invalid IDs before the generic row conversion can coerce a Boolean to 0 or 1.
        int Index = ItemTable.Columns["UserLevelId"].Ordinal;
        if (Packet.Rows[0].Data?.Length == ItemTable.Columns.Count)
        {
            UserLevels.FromId(Packet.Rows[0].Data[Index]);
        }

        using (DataTable tblProfile = ItemTable.Clone())
        {
            Packet.RowsTo(tblProfile);
            DataRow Profile = tblProfile.Rows[0];
            if (!Edit(Profile["Id"]))
            {
                throw new InvalidOperationException("The selected user profile no longer exists.");
            }

            foreach (DataColumn Column in tblProfile.Columns)
            {
                if (IsEditableProfileField(Column.ColumnName))
                {
                    CurrentRow[Column.ColumnName] = Profile[Column];
                }
            }

            Commit(true);
            return new JsonDataModule(this);
        }
    }

    /// <summary>
    /// Rejects saving edits made on the profile list.
    /// </summary>
    public override void ListSave() => throw new NotSupportedException("User profiles can only be updated through the item form.");
}
