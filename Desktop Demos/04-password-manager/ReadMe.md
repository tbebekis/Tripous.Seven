# Password Manager

Create a test vault and add fake credentials. This example covers the master password dialog, encrypted credential fields, the category lookup, lock and unlock, and encrypted import and export. Use disposable test data only.

## Run

From the repository root with the .NET 10 SDK, run:

```bash
dotnet run --project "Desktop Demos/04-password-manager"
```

The SQLite file and `DbConnections.json` are stored in the application’s own directory under the current user’s application data.

The theme selector saves `Ui.Theme` in the System scope of `SYS_CONFIG`. A new profile starts in Dark. The language setting `Ui.Language` accepts a culture code such as `en-US` or `el-GR`.

## Vault startup and locking

The maximized `StartupMainWindow` owns the dialogs until the vault is unlocked. The host hides it while the main window is open and shows it again when the vault is locked. The host prepares SQLite, applies the System Schema and vault schema, and registers the data and desktop descriptors. A fresh vault asks for a master password. Later runs show the unlock dialog. Missing or invalid master settings stop startup if any master setting or credential remains. Restore a backup of the database in that case. The **Lock** command clears the in-memory key and returns to the unlock dialog.

The demo derives the encryption key using PBKDF2. The salt, verifier and the iteration count used for the vault are stored in `DbIni`. The plaintext master password is never stored. The password rules are in [VaultService.cs](Services/VaultService.cs), including the configurable minimum length.

## Tables, forms and settings

- [SchemaVersion1.cs](Data/Registry/SchemaVersion1.cs) registers `Category` and `Credential` and seeds Personal, Work and Finance. The credential form uses a category lookup.
- [RegistryVersion1.cs](Data/Registry/RegistryVersion1.cs) describes the credential editors and the list filters for title, user name, URL, category and update date. Application Settings exposes the configurable password policy and the option to open the credentials list at startup.
- [CredentialDataModule.cs](Data/DataModules/CredentialDataModule.cs) owns the field encryption lifecycle. Password and Notes are encrypted with AES-GCM for storage and decrypted when a record is loaded for editing. A literal `v1:` prefix is part of the input. Other columns such as Title and URL and the SQLite file itself are readable.
- [CredentialTransferService.cs](Services/CredentialTransferService.cs) encrypts and authenticates the complete snapshot in `credential-export.json`, including category data and titles. Import verifies the file against the unlocked vault before replacing rows in one transaction. Even an empty snapshot must come from this vault. Earlier unauthenticated exports are rejected. Create a fresh export from the original vault. Keep a database backup because the export lacks the master key and vault parameters.

This demo runs without application accounts. **Application Settings** offers only **System** scope and saves values for the local application.

## Try it

1. Create a disposable vault and add a fake credential with a password and notes. Reopen it and check that the fields are readable after unlock.
2. Lock the vault, try an incorrect password and then unlock with the original. Confirm that the original credential is available again.
3. Export the disposable entries. The JSON contains one encrypted string. Use Import with the same vault to exercise the replacement flow.

Continue with [Mini CRM](../../Samples/MiniCrm/MiniCrm.App/ReadMe.md) for first-run database selection, users and related forms.
