namespace MiniErp.Lib;

/// <summary>
/// Prepares the application database and provides its connection
/// and the associated <see cref="AppUserAccounts"/> instance.
/// </summary>
public abstract class AppDbBase
{
    // ● private fields
    readonly object fLock = new();
    readonly bool fLoadSampleData;
    DbConnectionInfo fConnection;
    AppUserAccounts fAccounts;
    string fConnectionFile;

    // ● constructor
    /// <summary>
    /// Sets whether database preparation includes the sample records.
    /// </summary>
    protected AppDbBase(bool LoadSampleData)
    {
        fLoadSampleData = LoadSampleData;
    }

    // ● private
    /// <summary>
    /// Installs the first administrator and optional samples together before or after publication.
    /// </summary>
    AppUser CreateFirstAccount(DbConnectionInfo Connection, AppUserAccounts Accounts, string UserName, string FullName, string Password)
    {
        if (Accounts.HasUsers())
        {
            return null;
        }

        SqlStore Store = new(Connection);
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            AppUser User = Accounts.CreateFirstAdministrator(Context.Transaction, UserName, FullName, Password);
            if (fLoadSampleData)
            {
                SampleData.Load(Connection, Context.Transaction, User.Id);
            }
            Context.Commit();
            return User;
        }
    }
    /// <summary>
    /// Saves the selected connection with access limited to the service user on Unix.
    /// </summary>
    void SaveConnection(DbConnectionInfo Connection)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(fConnectionFile));
        string TemporaryFile = fConnectionFile + "." + Guid.NewGuid().ToString("N");
        try
        {
            if (!OperatingSystem.IsWindows())
            {
                using (FileStream File = new(TemporaryFile, new FileStreamOptions
                {
                    Mode = FileMode.CreateNew,
                    Access = FileAccess.Write,
                    UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite,
                }))
                {
                }
            }

            DbConnections Saved = new();
            Saved.Add(Connection);
            Saved.Save(TemporaryFile);
            File.Move(TemporaryFile, fConnectionFile, overwrite: true);
        }
        finally
        {
            File.Delete(TemporaryFile);
        }
    }
    /// <summary>
    /// Creates the database if needed and applies the common MiniErp schemas.
    /// </summary>
    AppUserAccounts PrepareDatabase(DbConnectionInfo Connection)
    {
        SqlProvider Provider = Connection.GetSqlProvider();
        if (Provider.CanCreateDatabases && !Provider.DatabaseExists(Connection))
        {
            Provider.CreateDatabase(Connection);
        }

        Provider.EnsureConnection(Connection);
        SystemSchema.Register(Connection.Name).Execute();
        Registry.RegisterSchemas(Connection.Name).Execute();

        return new AppUserAccounts(Connection);
    }

    // ● protected
    /// <summary>
    /// Loads a connection saved by setup, or uses an existing suggested database.
    /// </summary>
    protected static DbConnectionInfo LoadSavedConnection(string ConnectionFile, DbConnectionInfo SuggestedConnection,
        DbConnectionInfo LegacyConnection)
    {
        DbConnections Saved = new();
        Saved.Load(ConnectionFile);
        DbConnectionInfo Connection = Saved.Find(DbConfig.DefaultConnectionName);
        if (Connection != null)
        {
            return Connection;
        }

        if (LegacyConnection != null && LegacyConnection.GetSqlProvider().DatabaseExists(LegacyConnection))
        {
            return LegacyConnection;
        }

        return SuggestedConnection != null && SuggestedConnection.GetSqlProvider().DatabaseExists(SuggestedConnection)
            ? SuggestedConnection : null;
    }
    /// <summary>
    /// Stores the initial connection and prepares it when setup confirmation is unnecessary.
    /// </summary>
    protected void InitializeConnection(DbConnectionInfo Connection, string ConnectionFile = null, bool WaitForMissingDatabase = false)
    {
        lock (fLock)
        {
            if (fAccounts != null)
            {
                return;
            }

            fConnection = Connection;
            fConnectionFile = ConnectionFile;
            if (Connection == null)
            {
                return;
            }

            SqlProvider Provider = Connection.GetSqlProvider();
            if (!WaitForMissingDatabase || !Provider.CanCreateDatabases || Provider.DatabaseExists(Connection))
            {
                CreateDatabase(null, null);
            }
        }
    }
    /// <summary>
    /// Runs application initialization before the ready database is published.
    /// </summary>
    protected virtual void OnPrepared(Action<string, string, string> CreateAccount)
    {
    }

    // ● public
    /// <summary>
    /// Returns active login cultures with the default language first.
    /// </summary>
    static public string[] LoadLoginCultures()
    {
        string SqlText = $@"
            select CultureName
            from {DbConfig.SysLangTableName}
            where (IsActive is not null and IsActive <> 0)
            order by case when IsDefault is not null and IsDefault <> 0 then 1 else 0 end desc, Code";
        using (DataTable tblCultures = SqlStores.CreateDefaultSqlStore().Select(SqlText))
        {
            string[] Cultures = tblCultures.Rows.Cast<DataRow>()
                .Select(Row => Row.Field<string>("CultureName"))
                .Where(Culture => !string.IsNullOrWhiteSpace(Culture))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            return Cultures.Length > 0 ? Cultures : ["en-US"];
        }
    }

    /// <summary>
    /// Confirms database preparation and avoids duplicate initialization.
    /// </summary>
    public void CreateDatabase(DbServerType? ServerType, string ConnectionString, int? CommandTimeoutSeconds = null)
    {
        lock (fLock)
        {
            if (fAccounts != null)
            {
                return;
            }

            bool Save = fConnection == null && !string.IsNullOrEmpty(fConnectionFile);
            DbConnectionInfo Connection = fConnection;
            if (Connection == null)
            {
                if (ServerType == null || !Enum.IsDefined(ServerType.Value) || string.IsNullOrWhiteSpace(ConnectionString))
                {
                    throw new ArgumentException("Supply a database provider and connection string.");
                }

                Connection = new DbConnectionInfo
                {
                    Name = DbConfig.DefaultConnectionName,
                    DbServerType = ServerType.Value,
                    ConnectionString = ConnectionString,
                };
                if (CommandTimeoutSeconds.HasValue)
                {
                    Connection.CommandTimeoutSeconds = CommandTimeoutSeconds.Value;
                }
            }

            bool Added = !ReferenceEquals(Db.Connections.Find(Connection.Name), Connection);
            if (Added)
            {
                Db.Connections.Add(Connection);
            }

            try
            {
                AppUserAccounts Accounts = PrepareDatabase(Connection);
                if (Save)
                {
                    SaveConnection(Connection);
                }
                OnPrepared((UserName, FullName, Password) =>
                {
                    CreateFirstAccount(Connection, Accounts, UserName, FullName, Password);
                });
                fConnection = Connection;
                fAccounts = Accounts;
            }
            catch
            {
                if (Added)
                {
                    Db.Connections.Remove(Connection.Name);
                }
                throw;
            }
        }
    }
    /// <summary>
    /// Gets the configured connection to test during setup.
    /// </summary>
    public DbConnectionInfo GetConfiguredConnection()
    {
        lock (fLock)
        {
            return fConnection;
        }
    }
    /// <summary>
    /// Gets the connection once schema preparation has succeeded.
    /// </summary>
    public DbConnectionInfo GetReadyConnection()
    {
        lock (fLock)
        {
            return fAccounts != null ? fConnection : null;
        }
    }
    /// <summary>
    /// Gets the account service once schema preparation has succeeded.
    /// </summary>
    public AppUserAccounts GetAccounts()
    {
        lock (fLock)
        {
            return fAccounts;
        }
    }
    /// <summary>
    /// Creates the initial account when the account table is still empty.
    /// </summary>
    public AppUser CreateFirstAccount(string UserName, string FullName, string Password)
    {
        lock (fLock)
        {
            if (fAccounts == null)
            {
                return null;
            }

            return CreateFirstAccount(fConnection, fAccounts, UserName, FullName, Password);
        }
    }
}
