using System.Data.Common;

namespace PasswordManager.Services;

/// <summary>
/// Provides master password validation and field encryption services.
/// </summary>
static public class VaultService
{
    // ● private fields
    const string Prefix = "v1:";
    static byte[] fKey;

    // ● private methods
    /// <summary>
    /// Derives a cryptographic key from a password and salt.
    /// </summary>
    static byte[] DeriveKey(string Password, byte[] Salt, int Iterations)
    {
        return Rfc2898DeriveBytes.Pbkdf2(Password, Salt, Iterations, HashAlgorithmName.SHA256, 32);
    }
    /// <summary>
    /// Creates a verifier hash from a derived key without storing the key itself.
    /// </summary>
    static byte[] CreateVerifier(byte[] Key)
    {
        byte[] PrefixBytes = Encoding.UTF8.GetBytes("PasswordManager.MasterVerifier.v1");
        byte[] Payload = new byte[PrefixBytes.Length + Key.Length];
        Buffer.BlockCopy(PrefixBytes, 0, Payload, 0, PrefixBytes.Length);
        Buffer.BlockCopy(Key, 0, Payload, PrefixBytes.Length, Key.Length);
        return SHA256.HashData(Payload);
    }
    /// <summary>
    /// Returns true when the specified text contains an uppercase letter.
    /// </summary>
    static bool HasUppercase(string Text) => Text.Any(char.IsUpper);
    /// <summary>
    /// Returns true when the specified text contains a lowercase letter.
    /// </summary>
    static bool HasLowercase(string Text) => Text.Any(char.IsLower);
    /// <summary>
    /// Returns true when the specified text contains a digit.
    /// </summary>
    static bool HasDigit(string Text) => Text.Any(char.IsDigit);
    /// <summary>
    /// Returns the configured integer value.
    /// </summary>
    static int GetConfigInteger(string Name, int DefaultValue)
    {
        string Value = new DbIni(Db.GetDefaultConnectionInfo()).ReadString(Name, Config.GetValue(Name));
        return int.TryParse(Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int Result) ? Result : DefaultValue;
    }
    /// <summary>
    /// Reads all master settings together. Only an empty vault without settings may be initialized.
    /// </summary>
    static (byte[] Salt, byte[] Verifier, int Iterations)? ReadMaster(SqlStore Store, DbTransaction Transaction)
    {
        string SqlText = $@"
            select {DbConfig.SysDbIniEntryField}, {DbConfig.SysDbIniValueField}
            from {DbConfig.SysDbIniTableName}
            where {DbConfig.SysDbIniEntryField} in
                ('PasswordManager.MasterSalt', 'PasswordManager.MasterHash', 'PasswordManager.KdfIterations')";
        DataTable tblSettings = Store.Select(Transaction, SqlText);
        if (tblSettings.Rows.Count == 0 &&
            Store.SelectResult(Transaction, "select 1 from Credential", null) == null)
        {
            return null;
        }

        Dictionary<string, string> Settings = new();
        foreach (DataRow Row in tblSettings.Rows)
        {
            Settings.Add(Row[0].ToString(), Row[1].ToString());
        }

        byte[] Salt = new byte[16];
        byte[] Verifier = new byte[32];
        if (!Settings.TryGetValue("PasswordManager.MasterSalt", out string SaltText) ||
            !Convert.TryFromBase64String(SaltText, Salt, out int SaltLength) || SaltLength != Salt.Length ||
            !Settings.TryGetValue("PasswordManager.MasterHash", out string HashText) ||
            !Convert.TryFromBase64String(HashText, Verifier, out int HashLength) || HashLength != Verifier.Length ||
            !Settings.TryGetValue("PasswordManager.KdfIterations", out string Value) ||
            !int.TryParse(Value, NumberStyles.None, CultureInfo.InvariantCulture, out int Iterations) || Iterations <= 0)
        {
            throw new InvalidDataException("Vault settings are missing or invalid. Restore a backup of this vault.");
        }
        return (Salt, Verifier, Iterations);
    }
    /// <summary>
    /// Reads the default vault without falling back to configuration defaults.
    /// </summary>
    static (byte[] Salt, byte[] Verifier, int Iterations)? ReadMaster()
    {
        SqlStore Store = SqlStores.CreateDefaultSqlStore();
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            return ReadMaster(Store, Context.Transaction);
        }
    }
    /// <summary>
    /// Ensures a transfer uses the vault that is currently unlocked.
    /// </summary>
    internal static void RequireUnlockedVault(SqlStore Store, DbTransaction Transaction)
    {
        var Master = ReadMaster(Store, Transaction);
        if (fKey == null || Master == null ||
            !CryptographicOperations.FixedTimeEquals(CreateVerifier(fKey), Master.Value.Verifier))
        {
            throw new InvalidOperationException("Unlock the selected vault before transferring credentials.");
        }
    }

    // ● static public
    /// <summary>
    /// Returns false only for a new vault and refuses damaged settings.
    /// </summary>
    static public bool HasMasterPassword()
    {
        return ReadMaster().HasValue;
    }
    /// <summary>
    /// Validates the sample master password policy and returns an error message.
    /// </summary>
    static public bool ValidateMasterPassword(string Password, out string Message)
    {
        int MinimumLength = GetConfigInteger("PasswordManager.MinimumPasswordLength", 8);
        if (string.IsNullOrWhiteSpace(Password) || Password.Length < MinimumLength)
        {
            Message = $"The master password must be at least {MinimumLength} characters long.";
            return false;
        }
        if (!HasUppercase(Password))
        {
            Message = "The master password must contain at least one uppercase letter.";
            return false;
        }
        if (!HasLowercase(Password))
        {
            Message = "The master password must contain at least one lowercase letter.";
            return false;
        }
        if (!HasDigit(Password))
        {
            Message = "The master password must contain at least one digit.";
            return false;
        }

        Message = string.Empty;
        return true;
    }
    /// <summary>
    /// Creates and stores the master password verifier.
    /// </summary>
    static public void CreateMasterPassword(string Password)
    {
        if (!int.TryParse(Config.GetValue("PasswordManager.KdfIterations"), NumberStyles.None,
            CultureInfo.InvariantCulture, out int Iterations) || Iterations <= 0)
        {
            throw new InvalidDataException("Invalid vault iteration count.");
        }
        DbIni Ini = new(Db.GetDefaultConnectionInfo());
        SqlStore Store = SqlStores.CreateDefaultSqlStore();
        byte[] Salt = RandomNumberGenerator.GetBytes(16);
        byte[] Key = DeriveKey(Password, Salt, Iterations);
        try
        {
            Store.ExecSql(Transaction =>
            {
                if (ReadMaster(Store, Transaction).HasValue)
                {
                    throw new InvalidOperationException("This vault already has a master password.");
                }
                Ini.WriteString(Transaction, "PasswordManager.MasterSalt", Convert.ToBase64String(Salt));
                Ini.WriteString(Transaction, "PasswordManager.MasterHash", Convert.ToBase64String(CreateVerifier(Key)));
                Ini.WriteInteger(Transaction, "PasswordManager.KdfIterations", Iterations);
            });
        }
        catch
        {
            CryptographicOperations.ZeroMemory(Key);
            throw;
        }
        Lock();
        fKey = Key;
    }
    /// <summary>
    /// Unlocks the vault using the specified master password.
    /// </summary>
    static public bool Unlock(string Password)
    {
        Lock();
        var Master = ReadMaster();
        if (string.IsNullOrEmpty(Password) || Master == null)
        {
            return false;
        }
        byte[] Key = DeriveKey(Password, Master.Value.Salt, Master.Value.Iterations);
        if (!CryptographicOperations.FixedTimeEquals(CreateVerifier(Key), Master.Value.Verifier))
        {
            CryptographicOperations.ZeroMemory(Key);
            return false;
        }
        fKey = Key;
        return true;
    }
    /// <summary>
    /// Locks the vault and forgets the runtime key.
    /// </summary>
    static public void Lock()
    {
        if (fKey != null)
            CryptographicOperations.ZeroMemory(fKey);
        fKey = null;
    }
    /// <summary>
    /// Encrypts a plaintext value.
    /// </summary>
    static public string Encrypt(string PlainText)
    {
        if (string.IsNullOrEmpty(PlainText))
            return string.Empty;
        return Encrypt(PlainText, default);
    }
    /// <summary>
    /// Authenticates a complete export separately from individual credential fields.
    /// </summary>
    internal static string EncryptExport(string Json)
    {
        return Encrypt(Json, "PasswordManager.Export.v1"u8);
    }
    /// <summary>
    /// Encrypts a value with its intended use as authenticated data.
    /// </summary>
    static string Encrypt(string PlainText, ReadOnlySpan<byte> Purpose)
    {
        if (fKey == null)
            throw new InvalidOperationException("The vault is locked.");
        byte[] Nonce = RandomNumberGenerator.GetBytes(12);
        byte[] PlainBytes = Encoding.UTF8.GetBytes(PlainText);
        byte[] CipherBytes = new byte[PlainBytes.Length];
        byte[] Tag = new byte[16];
        using (AesGcm Aes = new(fKey, 16))
        {
            Aes.Encrypt(Nonce, PlainBytes, CipherBytes, Tag, Purpose);
        }
        byte[] Payload = new byte[Nonce.Length + Tag.Length + CipherBytes.Length];
        Buffer.BlockCopy(Nonce, 0, Payload, 0, Nonce.Length);
        Buffer.BlockCopy(Tag, 0, Payload, Nonce.Length, Tag.Length);
        Buffer.BlockCopy(CipherBytes, 0, Payload, Nonce.Length + Tag.Length, CipherBytes.Length);
        return Prefix + Convert.ToBase64String(Payload);
    }
    /// <summary>
    /// Decrypts an encrypted value.
    /// </summary>
    static public string Decrypt(string CipherText)
    {
        if (string.IsNullOrEmpty(CipherText))
            return string.Empty;
        return Decrypt(CipherText, default);
    }
    /// <summary>
    /// Opens an authenticated export from the unlocked vault.
    /// </summary>
    internal static string DecryptExport(string CipherText)
    {
        return Decrypt(CipherText, "PasswordManager.Export.v1"u8);
    }
    /// <summary>
    /// Requires a complete authenticated payload before returning any plaintext.
    /// </summary>
    static string Decrypt(string CipherText, ReadOnlySpan<byte> Purpose)
    {
        if (CipherText == null || !CipherText.StartsWith(Prefix, StringComparison.Ordinal))
        {
            throw new InvalidDataException("Missing encrypted vault data.");
        }
        if (fKey == null)
            throw new InvalidOperationException("The vault is locked.");
        byte[] Payload = Convert.FromBase64String(CipherText[Prefix.Length..]);
        if (Payload.Length < 28)
        {
            throw new InvalidDataException("Incomplete encrypted vault data.");
        }
        byte[] Nonce = Payload[..12];
        byte[] Tag = Payload[12..28];
        byte[] CipherBytes = Payload[28..];
        byte[] PlainBytes = new byte[CipherBytes.Length];
        using (AesGcm Aes = new(fKey, 16))
        {
            Aes.Decrypt(Nonce, CipherBytes, Tag, PlainBytes, Purpose);
        }
        return Encoding.UTF8.GetString(PlainBytes);
    }
    /// <summary>
    /// Generates a random password for manual use by the user.
    /// </summary>
    static public string GeneratePassword(int Length = 20)
    {
        const string Chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789!@#$%";
        char[] Result = new char[Length];
        byte[] Bytes = RandomNumberGenerator.GetBytes(Length);
        for (int i = 0; i < Result.Length; i++)
            Result[i] = Chars[Bytes[i] % Chars.Length];
        return new string(Result);
    }

    // ● properties
    /// <summary>
    /// Gets true when the vault is unlocked.
    /// </summary>
    static public bool IsUnlocked => fKey != null;
}
