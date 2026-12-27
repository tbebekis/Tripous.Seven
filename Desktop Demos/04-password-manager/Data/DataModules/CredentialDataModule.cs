namespace PasswordManager.Data;

/// <summary>
/// Data module that encrypts and decrypts credential secret fields.
/// </summary>
public class CredentialDataModule : DataModule
{
    // ● private
    /// <summary>
    /// Decrypts secret fields in a data row.
    /// </summary>
    private void DecryptRow(DataRow Row)
    {
        if (Row == null || Row.RowState == DataRowState.Deleted)
            return;
        string Password = Row["Password"] == DBNull.Value ? string.Empty : Row["Password"].ToString();
        string Notes = Row["Notes"] == DBNull.Value ? string.Empty : Row["Notes"].ToString();
        string PlainPassword = VaultService.Decrypt(Password);
        string PlainNotes = VaultService.Decrypt(Notes);
        Row["Password"] = PlainPassword;
        Row["Notes"] = PlainNotes;
        Row.AcceptChanges();
    }

    // ● protected
    /// <summary>
    /// Sets default values for credential rows.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        if (Sys.IsNull(CurrentRow["CategoryId"]))
        {
            CurrentRow["CategoryId"] = 1;
        }
        CurrentRow["UpdatedAt"] = DateTime.UtcNow;
    }
    /// <summary>
    /// Decrypts the item row after it is loaded for editing.
    /// </summary>
    protected override void Edited(object RowId)
    {
        base.Edited(RowId);
        DecryptRow(CurrentRow);
    }

    // ● public
    /// <summary>
    /// Encrypts secret fields before commit and restores plaintext in memory afterwards.
    /// </summary>
    public override object Commit(bool Reselect = false)
    {
        DataRow Row = ItemTable.Rows.Count > 0 ? ItemTable.Rows[0] : null;
        if (Row == null || Row.RowState == DataRowState.Deleted)
        {
            return base.Commit(Reselect);
        }

        object Password = Row["Password"];
        object Notes = Row["Notes"];
        string EncryptedPassword = VaultService.Encrypt(Password.ToString());
        string EncryptedNotes = VaultService.Encrypt(Notes.ToString());
        try
        {
            Row["Password"] = EncryptedPassword;
            Row["Notes"] = EncryptedNotes;
            object Result = base.Commit(Reselect);
            DecryptRow(CurrentRow);
            return Result;
        }
        catch
        {
            if (Row.RowState is not (DataRowState.Deleted or DataRowState.Detached))
            {
                Row["Password"] = Password;
                Row["Notes"] = Notes;
            }
            throw;
        }
    }
}
