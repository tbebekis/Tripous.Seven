namespace TemplateWebApi;

/// <summary>
/// Issues protected tokens and checks session state against the shared database.
/// </summary>
internal sealed class ApiSessions
{
    // ● private fields
    static readonly TimeSpan fAccessLifetime = TimeSpan.FromMinutes(15);
    static readonly TimeSpan fSessionLifetime = TimeSpan.FromHours(8);
    readonly IDataProtector fAccess;
    readonly IDataProtector fRefresh;
    readonly SqlStore fStore;
    static readonly string fLevelIds = string.Join(",", Enum.GetValues<UserLevel>().Select(Level => (int)Level));
    readonly string fUserTable = DbConfig.SysAppUserTableName;

    // ● constructor
    /// <summary>
    /// Creates the token protectors and the session store.
    /// </summary>
    public ApiSessions(DbConnectionInfo Connection, IDataProtectionProvider Protection)
    {
        fAccess = Protection.CreateProtector("TemplateApplication.Access.v1");
        fRefresh = Protection.CreateProtector("TemplateApplication.Refresh.v1");
        fStore = new(Connection);
    }

    // ● private
    /// <summary>
    /// Protects a new pair of tokens within the original session lifetime.
    /// </summary>
    TokenResponse Issue(SessionToken Session, DateTime UtcNow)
    {
        DateTime AccessExpiry = UtcNow.Add(fAccessLifetime);
        if (AccessExpiry > Session.ExpiresAt)
        {
            AccessExpiry = Session.ExpiresAt;
        }

        SessionToken AccessSession = Session with
        {
            ExpiresAt = AccessExpiry
        };
        string AccessJson = JsonSerializer.Serialize(AccessSession);
        string AccessToken = fAccess.Protect(AccessJson);

        string RefreshJson = JsonSerializer.Serialize(Session);
        string RefreshToken = fRefresh.Protect(RefreshJson);

        int ExpiresIn = (int)(AccessExpiry - UtcNow).TotalSeconds;
        return new TokenResponse(AccessToken, RefreshToken, ExpiresIn);
    }
    /// <summary>
    /// Reads an unexpired token for the specified purpose.
    /// </summary>
    static SessionToken Read(IDataProtector Protector, string Token, DateTime UtcNow)
    {
        if (string.IsNullOrWhiteSpace(Token) || Token.Length > 4096)
        {
            return null;
        }

        try
        {
            SessionToken Value = JsonSerializer.Deserialize<SessionToken>(Protector.Unprotect(Token));
            if (Value == null || Value.ExpiresAt <= UtcNow)
            {
                return null;
            }

            return Value;
        }
        catch (CryptographicException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
    /// <summary>
    /// Supplies the identity and current time for session queries.
    /// </summary>
    static SqlParams Parameters(SessionToken Token, DateTime Now)
    {
        return new SqlParams()
            .Add("Id", Token.SessionId)
            .Add("AppUserId", Token.UserId)
            .Add("Now", Now);
    }

    /// <summary>
    /// Builds the session identity and expiry for a new sign-in.
    /// </summary>
    static SessionToken NewSession(AppUser User, DateTime Now)
    {
        return new SessionToken(Guid.NewGuid().ToString(), User.Id, Now.Add(fSessionLifetime), 1)
        {
            CultureCode = User.CultureCode ?? string.Empty
        };
    }
    /// <summary>
    /// Saves the session using the login transaction when supplied.
    /// </summary>
    void SaveSession(SessionToken Session, DateTime Now, DbTransaction Transaction)
    {
        string SqlText = @"
insert into AppUserSession (
    Id, AppUserId, CreatedAt, ExpiresAt, RefreshTokenVersion
)
values (
    :Id, :AppUserId, :Now, :ExpiresAt, :Version
)";
        SqlParams Params = Parameters(Session, Now)
            .Add("ExpiresAt", Session.ExpiresAt)
            .Add("Version", Session.Version);
        int Inserted = Transaction == null
            ? fStore.ExecSql(SqlText, Params)
            : fStore.ExecSql(Transaction, SqlText, Params);
        if (Inserted != 1)
        {
            throw new InvalidOperationException("Could not save the login session.");
        }
    }

    // ● public
    /// <summary>
    /// Saves the session with the password login. Token protection can access
    /// the database independently, so issue tokens only after commit.
    /// </summary>
    public TokenResponse Login(AppUserAccounts Accounts, string UserName, string Password, string CultureCode)
    {
        SessionToken Session = null;
        AppUser User = Accounts.Authenticate(UserName, Password, CultureCode, (Transaction, Profile) =>
        {
            DateTime Now = DateTime.UtcNow;
            Session = NewSession(Profile, Now);
            SaveSession(Session, Now, Transaction);
        });
        if (User == null)
        {
            return null;
        }

        return Issue(Session, DateTime.UtcNow);
    }
    /// <summary>
    /// Creates the initial session after first-account setup.
    /// </summary>
    public TokenResponse CreateSession(AppUser User)
    {
        DateTime Now = DateTime.UtcNow;
        SessionToken Session = NewSession(User, Now);
        TokenResponse Tokens = Issue(Session, Now);
        SaveSession(Session, Now, null);
        return Tokens;
    }
    /// <summary>
    /// Validates an access token and loads the session's current user and permissions from the database.
    /// </summary>
    public SessionToken Authenticate(string AccessToken, out UserContext UserContext)
    {
        UserContext = null;
        DateTime Now = DateTime.UtcNow;
        SessionToken Token = Read(fAccess, AccessToken, Now);
        if (Token == null)
        {
            return null;
        }

        string SqlText = $@"
select U.Id, U.UserName, U.FullName, U.UserLevelId, U.CultureCode
from AppUserSession S
join {fUserTable} U on U.Id = S.AppUserId
where S.Id = :Id
    and S.AppUserId = :AppUserId
    and S.ExpiresAt > :Now
    and S.RevokedAt is null
    and (U.IsActive is not null and U.IsActive <> 0)
    and U.UserLevelId in ({fLevelIds})
";
        using (DataTable tblUsers = fStore.Select(SqlText, Parameters(Token, Now)))
        {
            if (tblUsers.Rows.Count != 1)
            {
                return null;
            }

            DataRow Row = tblUsers.Rows[0];
            UserContext = new(new AppUser
            {
                Id = Row.Field<string>("Id"),
                UserName = Row.Field<string>("UserName"),
                FullName = Row.Field<string>("FullName"),
                UserLevel = UserLevels.FromId(Row["UserLevelId"]),
                CultureCode = Token.CultureCode == null
                    ? Row.Field<string>("CultureCode")
                    : (Token.CultureCode.Length == 0 ? null : Token.CultureCode),
                IsActive = true,
            })
            {
                CompanyId = SystemSchema.DefaultCompanyId,
                SessionId = Token.SessionId,
            };
            return Token;
        }
    }
    /// <summary>
    /// Atomically rotates the current refresh token or revokes a session on replay.
    /// <para>Updates the user session table in the database.</para>
    /// </summary>
    public TokenResponse Refresh(string RefreshToken)
    {
        DateTime UtcNow = DateTime.UtcNow;
        SessionToken Token = Read(fRefresh, RefreshToken, UtcNow);
        if (Token == null)
        {
            return null;
        }

        TokenResponse Tokens = Issue(Token with { Version = checked(Token.Version + 1) }, UtcNow);
        SqlParams Params = Parameters(Token, UtcNow).Add("Version", Token.Version);
        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            string RotateSql = $@"
update AppUserSession
set RefreshTokenVersion = RefreshTokenVersion + 1
where Id = :Id
    and AppUserId = :AppUserId
    and ExpiresAt > :Now
    and RevokedAt is null
    and RefreshTokenVersion = :Version
    and exists (
        select 1
        from {fUserTable} U
        where U.Id = AppUserSession.AppUserId
            and (U.IsActive is not null and U.IsActive <> 0)
            and U.UserLevelId in ({fLevelIds})
    )
";
            int Updated = fStore.ExecSql(Context.Transaction, RotateSql, Params);
            if (Updated == 0)
            {
                string RevokeSql = @"
update AppUserSession
set RevokedAt = :Now
where Id = :Id
    and AppUserId = :AppUserId
    and ExpiresAt > :Now
    and RevokedAt is null
    and RefreshTokenVersion > :Version
";
                fStore.ExecSql(Context.Transaction, RevokeSql, Params);
            }

            Context.Commit();
            if (Updated == 1)
            {
                return Tokens;
            }

            return null;
        }
    }
    /// <summary>
    /// Revokes the authenticated session by updating the user session table in the database.
    /// </summary>
    public void Revoke(SessionToken Token)
    {
        string SqlText = @"
update AppUserSession
set RevokedAt = :Now
where Id = :Id
    and AppUserId = :AppUserId
    and RevokedAt is null
";
        fStore.ExecSql(SqlText, Parameters(Token, DateTime.UtcNow));
    }

    /// <summary>
    /// Identifies the session represented by a protected token.
    /// </summary>
    internal sealed record SessionToken
    {
        // ● constructor
        /// <summary>
        /// Initializes a new SessionToken instance.
        /// </summary>
        public SessionToken(string SessionId, string UserId, DateTime ExpiresAt, long Version)
        {
            this.SessionId = SessionId;
            this.UserId = UserId;
            this.ExpiresAt = ExpiresAt;
            this.Version = Version;
        }

        // ● public
        /// <summary>
        /// Returns the values in constructor order.
        /// </summary>
        public void Deconstruct(out string SessionId, out string UserId, out DateTime ExpiresAt, out long Version)
        {
            SessionId = this.SessionId;
            UserId = this.UserId;
            ExpiresAt = this.ExpiresAt;
            Version = this.Version;
        }

        // ● properties
        /// <summary>
        /// Gets the session id.
        /// </summary>
        public string SessionId { get; init; }
        /// <summary>
        /// Gets the user id.
        /// </summary>
        public string UserId { get; init; }
        /// <summary>
        /// Gets the sign-in culture. Empty preserves an unset culture. Older tokens omit it.
        /// </summary>
        public string CultureCode { get; init; }
        /// <summary>
        /// Gets the expires at.
        /// </summary>
        public DateTime ExpiresAt { get; init; }
        /// <summary>
        /// Gets the version.
        /// </summary>
        public long Version { get; init; }
    }
}

/// <summary>
/// Returns the current access and refresh credentials to the client.
/// </summary>
internal sealed record TokenResponse
{
    // ● constructor
    /// <summary>
    /// Initializes a new TokenResponse instance.
    /// </summary>
    public TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn)
    {
        this.AccessToken = AccessToken;
        this.RefreshToken = RefreshToken;
        this.ExpiresIn = ExpiresIn;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(out string AccessToken, out string RefreshToken, out int ExpiresIn)
    {
        AccessToken = this.AccessToken;
        RefreshToken = this.RefreshToken;
        ExpiresIn = this.ExpiresIn;
    }

    // ● properties
    /// <summary>
    /// Gets the access token.
    /// </summary>
    public string AccessToken { get; init; }
    /// <summary>
    /// Gets the refresh token.
    /// </summary>
    public string RefreshToken { get; init; }
    /// <summary>
    /// Gets the expires in.
    /// </summary>
    public int ExpiresIn { get; init; }
}
