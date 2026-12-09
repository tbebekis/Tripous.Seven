namespace TemplateWebApi;

/// <summary>
/// Maps the TemplateApplication authentication and operation endpoints.
/// </summary>
static internal class ApiEndpoints
{
    // ● private fields
    // ● private
    /// <summary>
    /// Extracts an access credential from the Authorization header.
    /// </summary>
    static string GetAccessToken(HttpRequest Request)
    {
        string Header = Request.Headers.Authorization.ToString();
        return Header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? Header[7..] : null;
    }

    /// <summary>
    /// Adds statement text from this operation to an administrator's response when requested.
    /// </summary>
    static RemoteResponse ExecuteOperation(RemoteRequest Request, UserContext Context)
    {
        AppUser User = Context.CurrentUser;
        if (!Db.Settings.LogSqlStatements || !(User.IsAdmin || User.IsGod)
            || Request["IncludeSqlLog"] is not JsonElement Include || Include.ValueKind != JsonValueKind.True)
        {
            return RemoteOperations.Execute(Request, Context);
        }

        List<string> Statements = [];
        int Remaining = 64_000;
        RemoteResponse Result = SqlStore.CaptureSqlStatements(
            () => RemoteOperations.Execute(Request, Context),
            Statement =>
            {
                if (Statement.Length <= Remaining)
                {
                    Statements.Add(Statement);
                    Remaining -= Statement.Length;
                }
            });
        if (Statements.Count > 0)
        {
            Result["SqlStatements"] = Statements;
        }
        return Result;
    }

    /// <summary>
    /// Prepares the database after the local development operator confirms setup.
    /// </summary>
    static IResult SetUpDatabase(DatabaseSetupRequest Request, HttpContext Context, AppDb Database)
    {
        if (!Database.CanRunSetup(Context))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            Database.CreateDatabase(Request.ServerType, Request.ConnectionString);
            return Results.NoContent();
        }
        catch (Exception)
        {
            return Results.BadRequest();
        }
    }

    /// <summary>
    /// Creates the first God account and issues its initial session.
    /// </summary>
    static IResult CreateFirstAccount(FirstAccountRequest Request, HttpContext Context, AppDb Database)
    {
        if (!Database.CanRunSetup(Context))
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (string.IsNullOrWhiteSpace(Request.UserName) || Request.UserName.Trim().Length > 64
            || string.IsNullOrWhiteSpace(Request.FullName) || Request.FullName.Trim().Length > 96
            || string.IsNullOrWhiteSpace(Request.Password))
        {
            return Results.BadRequest();
        }

        AppUser User = Database.CreateFirstAccount(Request.UserName, Request.FullName, Request.Password);
        if (User == null)
        {
            return Results.Conflict();
        }

        ApiSessions Sessions = Context.RequestServices.GetRequiredService<ApiSessions>();
        return Results.Ok(Sessions.CreateSession(User));
    }

    // ● static public
    /// <summary>
    /// Adds authentication and protected operation routes.
    /// </summary>
    static public void Map(WebApplication App)
    {
        RouteGroupBuilder Api = App.MapGroup("/api");
        Api.MapGet("/startup", (HttpContext Http, AppDb Database) =>
        {
            UserContext Context = null;
            AppUserAccounts Accounts = Database.GetAccounts();
            if (Http.Request.Headers.ContainsKey("Authorization"))
            {
                if (Accounts == null || Http.RequestServices.GetRequiredService<ApiSessions>()
                    .Authenticate(GetAccessToken(Http.Request), out Context) == null)
                {
                    return Results.Unauthorized();
                }
            }

            StartupInfo Info = Database.GetSetupInfo(AppHost.GetStartupInfo(Accounts, Context), Http);
            return Results.Json(Info, Json.CreateJsonOptions(Formatted: false));
        }).WithName("App.GetStartupInfo");
        Api.MapPost("/startup/database", SetUpDatabase).WithName("App.SetUpDatabase");
        Api.MapPost("/startup/first-account", CreateFirstAccount).WithName("App.CreateFirstAccount");
        Api.MapGet("/login/cultures", () => Results.Ok(AppDb.LoadLoginCultures()));
        Api.MapPost("/login", (LoginRequest Request, AppUserAccounts Accounts, ApiSessions Sessions) =>
        {
            string Culture = null;
            if (!string.IsNullOrWhiteSpace(Request.CultureCode))
            {
                Culture = AppDb.LoadLoginCultures().FirstOrDefault(Item => Item.IsSameText(Request.CultureCode));
                if (Culture == null)
                {
                    return Results.BadRequest();
                }
            }

            AppUser User = Accounts.Authenticate(Request.UserName, Request.Password, Culture);
            return User == null ? Results.Unauthorized() : Results.Ok(Sessions.CreateSession(User));
        });
        Api.MapPost("/refresh", (RefreshRequest Request, ApiSessions Sessions) =>
        {
            TokenResponse Tokens = Sessions.Refresh(Request.RefreshToken);
            return Tokens == null ? Results.Unauthorized() : Results.Ok(Tokens);
        });
        Api.MapPost("/logout", (HttpRequest Request, ApiSessions Sessions) =>
        {
            ApiSessions.SessionToken Token = Sessions.Authenticate(GetAccessToken(Request), out _);
            if (Token == null)
                return Results.Unauthorized();
            Sessions.Revoke(Token);
            return Results.NoContent();
        });
        Api.MapPost("/operations", (HttpRequest HttpRequest, RemoteRequest Request, ApiSessions Sessions) =>
        {
            if (Sessions.Authenticate(GetAccessToken(HttpRequest), out UserContext Context) == null)
            {
                return Results.Unauthorized();
            }

            RemoteResponse Response = ExecuteOperation(Request, Context);
            return Results.Ok(Response.ToJsonObject());
        });
    }

    /// <summary>
    /// Carries the sign-in credentials sent over HTTPS.
    /// </summary>
    internal sealed record LoginRequest
    {
        // ● constructor
        /// <summary>
        /// Initializes a new LoginRequest instance.
        /// </summary>
        public LoginRequest(string UserName, string Password, string CultureCode = null)
        {
            this.UserName = UserName;
            this.Password = Password;
            this.CultureCode = CultureCode;
        }

        // ● public
        /// <summary>
        /// Returns the values in constructor order.
        /// </summary>
        public void Deconstruct(out string UserName, out string Password, out string CultureCode)
        {
            UserName = this.UserName;
            Password = this.Password;
            CultureCode = this.CultureCode;
        }

        // ● properties
        /// <summary>
        /// Gets the user name.
        /// </summary>
        public string UserName { get; init; }
        /// <summary>
        /// Gets the password.
        /// </summary>
        public string Password { get; init; }
        /// <summary>
        /// Gets the culture code.
        /// </summary>
        public string CultureCode { get; init; }
    }
    /// <summary>
    /// Carries the data required to provision the first account.
    /// </summary>
    internal sealed record FirstAccountRequest
    {
        // ● constructor
        /// <summary>
        /// Initializes a new FirstAccountRequest instance.
        /// </summary>
        public FirstAccountRequest(string UserName, string FullName, string Password)
        {
            this.UserName = UserName;
            this.FullName = FullName;
            this.Password = Password;
        }

        // ● public
        /// <summary>
        /// Returns the values in constructor order.
        /// </summary>
        public void Deconstruct(out string UserName, out string FullName, out string Password)
        {
            UserName = this.UserName;
            FullName = this.FullName;
            Password = this.Password;
        }

        // ● properties
        /// <summary>
        /// Gets the user name.
        /// </summary>
        public string UserName { get; init; }
        /// <summary>
        /// Gets the full name.
        /// </summary>
        public string FullName { get; init; }
        /// <summary>
        /// Gets the password.
        /// </summary>
        public string Password { get; init; }
    }
    /// <summary>
    /// Supplies a new database connection when the host has none configured.
    /// </summary>
    internal sealed record DatabaseSetupRequest
    {
        // ● constructor
        /// <summary>
        /// Initializes a new DatabaseSetupRequest instance.
        /// </summary>
        public DatabaseSetupRequest(DbServerType? ServerType, string ConnectionString)
        {
            this.ServerType = ServerType;
            this.ConnectionString = ConnectionString;
        }

        // ● public
        /// <summary>
        /// Returns the values in constructor order.
        /// </summary>
        public void Deconstruct(out DbServerType? ServerType, out string ConnectionString)
        {
            ServerType = this.ServerType;
            ConnectionString = this.ConnectionString;
        }

        // ● properties
        /// <summary>
        /// Gets the server type.
        /// </summary>
        [System.Text.Json.Serialization.JsonConverter(
            typeof(System.Text.Json.Serialization.JsonStringEnumConverter<DbServerType>))]
        public DbServerType? ServerType { get; init; }
        /// <summary>
        /// Gets the connection string.
        /// </summary>
        public string ConnectionString { get; init; }
    }
    /// <summary>
    /// Carries the current refresh credential sent over HTTPS.
    /// </summary>
    internal sealed record RefreshRequest
    {
        // ● constructor
        /// <summary>
        /// Initializes a new RefreshRequest instance.
        /// </summary>
        public RefreshRequest(string RefreshToken)
        {
            this.RefreshToken = RefreshToken;
        }

        // ● public
        /// <summary>
        /// Returns the values in constructor order.
        /// </summary>
        public void Deconstruct(out string RefreshToken)
        {
            RefreshToken = this.RefreshToken;
        }

        // ● properties
        /// <summary>
        /// Gets the refresh token.
        /// </summary>
        public string RefreshToken { get; init; }
    }
}
