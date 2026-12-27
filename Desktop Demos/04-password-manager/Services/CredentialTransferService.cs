namespace PasswordManager.Services;

/// <summary>
/// Imports and exports encrypted credential rows.
/// </summary>
static public class CredentialTransferService
{
    // ● private
    /// <summary>
    /// Creates a transfer category row from a data row.
    /// </summary>
    static CredentialTransferCategoryRow CreateCategoryRow(DataRow Row)
    {
        CredentialTransferCategoryRow Result = new();
        Result.Id = Convert.ToInt32(Row["Id"], CultureInfo.InvariantCulture);
        Result.Name = Row["Name"].ToString();
        Result.DisplayOrder = Convert.ToInt32(Row["DisplayOrder"], CultureInfo.InvariantCulture);
        return Result;
    }
    /// <summary>
    /// Creates a transfer credential row from a data row.
    /// </summary>
    static CredentialTransferRow CreateCredentialRow(DataRow Row)
    {
        CredentialTransferRow Result = new();
        Result.Id = Row["Id"].ToString();
        Result.CategoryId = Convert.ToInt32(Row["CategoryId"], CultureInfo.InvariantCulture);
        Result.Title = Row["Title"].ToString();
        Result.UserName = Row["UserName"] == DBNull.Value ? string.Empty : Row["UserName"].ToString();
        Result.Url = Row["Url"] == DBNull.Value ? string.Empty : Row["Url"].ToString();
        Result.Password = Row["Password"] == DBNull.Value ? string.Empty : Row["Password"].ToString();
        Result.Notes = Row["Notes"] == DBNull.Value ? string.Empty : Row["Notes"].ToString();
        Result.CreatedAt = Convert.ToDateTime(Row["CreatedAt"], CultureInfo.InvariantCulture);
        Result.UpdatedAt = Convert.ToDateTime(Row["UpdatedAt"], CultureInfo.InvariantCulture);
        return Result;
    }
    /// <summary>
    /// Inserts a category row inside the current import transaction.
    /// </summary>
    static void InsertCategory(SqlStore Store, System.Data.Common.DbTransaction Transaction, CredentialTransferCategoryRow Item)
    {
        string SqlText = @"
                         insert into Category
                            (Id, Name, DisplayOrder)
                         values
                            (:Id, :Name, :DisplayOrder)
                         ";
        SqlParams Params = new SqlParams().Add("Id", Item.Id).Add("Name", Item.Name).Add("DisplayOrder", Item.DisplayOrder);
        Store.ExecSql(Transaction, SqlText, Params);
    }
    /// <summary>
    /// Inserts a credential row inside the current import transaction.
    /// </summary>
    static void InsertCredential(SqlStore Store, System.Data.Common.DbTransaction Transaction, CredentialTransferRow Item)
    {
        string SqlText = @"
                         insert into Credential
                            (Id, CategoryId, Title, UserName, Url, Password, Notes, CreatedAt, UpdatedAt)
                         values
                            (:Id, :CategoryId, :Title, :UserName, :Url, :Password, :Notes, :CreatedAt, :UpdatedAt)
                         ";
        SqlParams Params = new SqlParams().Add("Id", Item.Id).Add("CategoryId", Item.CategoryId).Add("Title", Item.Title).Add("UserName", Item.UserName).Add("Url", Item.Url).Add("Password", Item.Password).Add("Notes", Item.Notes).Add("CreatedAt", Item.CreatedAt).Add("UpdatedAt", Item.UpdatedAt);
        Store.ExecSql(Transaction, SqlText, Params);
    }

    /// <summary>
    /// Checks the complete snapshot before writing a file or replacing any rows.
    /// </summary>
    static void Validate(CredentialTransferFile File)
    {
        if (File?.Categories == null || File.Credentials == null)
        {
            throw new InvalidDataException("Missing vault export data.");
        }

        HashSet<int> Categories = new();
        HashSet<string> Names = new();
        foreach (CredentialTransferCategoryRow Category in File.Categories)
        {
            if (Category == null || string.IsNullOrWhiteSpace(Category.Name) ||
                !Categories.Add(Category.Id) || !Names.Add(Category.Name))
            {
                throw new InvalidDataException("Invalid category in vault export.");
            }
        }

        HashSet<string> Credentials = new();
        foreach (CredentialTransferRow Item in File.Credentials)
        {
            if (Item == null || string.IsNullOrWhiteSpace(Item.Id) || !Credentials.Add(Item.Id) ||
                !Categories.Contains(Item.CategoryId) || string.IsNullOrWhiteSpace(Item.Title) ||
                Item.CreatedAt == default || Item.UpdatedAt == default || Item.Password == null || Item.Notes == null)
            {
                throw new InvalidDataException("Invalid credential in vault export.");
            }
            VaultService.Decrypt(Item.Password);
            VaultService.Decrypt(Item.Notes);
        }
    }

    // ● static public
    /// <summary>
    /// Returns the fixed export file path used by this sample.
    /// </summary>
    static public string GetExportFilePath()
    {
        return System.IO.Path.Combine(SysConfig.AppFolderPath, "credential-export.json");
    }
    /// <summary>
    /// Exports encrypted credential rows to the fixed sample export file.
    /// </summary>
    static public string Export(SqlStore Store)
    {
        CredentialTransferFile TransferFile = new();
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            VaultService.RequireUnlockedVault(Store, Context.Transaction);
            DataTable tblCategories = Store.Select(Context.Transaction, @"
                                             select
                                                 Id,
                                                 Name,
                                                 DisplayOrder
                                             from Category
                                             order by DisplayOrder
                                             ");
            DataTable tblCredentials = Store.Select(Context.Transaction, @"
                                               select
                                                   Id,
                                                   CategoryId,
                                                   Title,
                                                   UserName,
                                                   Url,
                                                   Password,
                                                   Notes,
                                                   CreatedAt,
                                                   UpdatedAt
                                               from Credential
                                               order by Title
                                               ");
            foreach (DataRow Row in tblCategories.Rows)
            {
                TransferFile.Categories.Add(CreateCategoryRow(Row));
            }
            foreach (DataRow Row in tblCredentials.Rows)
            {
                TransferFile.Credentials.Add(CreateCredentialRow(Row));
            }
            Context.Commit();
        }

        Validate(TransferFile);
        string Payload = VaultService.EncryptExport(JsonSerializer.Serialize(TransferFile));
        string FilePath = GetExportFilePath();
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(FilePath));
        File.WriteAllText(FilePath, JsonSerializer.Serialize(Payload), Encoding.UTF8);
        return FilePath;
    }
    /// <summary>
    /// Imports encrypted credential rows from the fixed sample export file.
    /// </summary>
    static public int Import(SqlStore Store)
    {
        string FilePath = GetExportFilePath();
        if (!File.Exists(FilePath))
            throw new InvalidOperationException($"Export file not found: {FilePath}");
        string JsonText = File.ReadAllText(FilePath, Encoding.UTF8);
        CredentialTransferFile TransferFile;
        try
        {
            string Payload = VaultService.DecryptExport(JsonSerializer.Deserialize<string>(JsonText));
            TransferFile = JsonSerializer.Deserialize<CredentialTransferFile>(Payload);
            Validate(TransferFile);
        }
        catch (Exception Error) when (Error is JsonException or CryptographicException or FormatException)
        {
            throw new InvalidDataException("Invalid export. Select an authenticated export from this vault.", Error);
        }
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            VaultService.RequireUnlockedVault(Store, Context.Transaction);
            Store.ExecSql(Context.Transaction, "delete from Credential");
            Store.ExecSql(Context.Transaction, "delete from Category");
            foreach (CredentialTransferCategoryRow Item in TransferFile.Categories)
            {
                InsertCategory(Store, Context.Transaction, Item);
            }
            foreach (CredentialTransferRow Item in TransferFile.Credentials)
            {
                InsertCredential(Store, Context.Transaction, Item);
            }
            Context.Commit();
        }
        return TransferFile.Credentials.Count;
    }
}
