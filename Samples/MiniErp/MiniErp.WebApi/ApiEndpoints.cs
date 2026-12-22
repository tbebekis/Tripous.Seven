using System.Net;

namespace MiniErp.WebApi;

/// <summary>
/// Maps the authentication and remote operation endpoints.
/// </summary>
static internal class ApiEndpoints
{
    static readonly object fFirstAccountLock = new();

    /// <summary>
    /// Extracts the access token from the Authorization header.
    /// </summary>
    static string GetAccessToken(HttpRequest Request)
    {
        string Header = Request.Headers.Authorization.ToString();
        return Header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? Header[7..] : null;
    }

    /// <summary>
    /// Loads the active login cultures with the default language first.
    /// </summary>
    static string[] LoadLoginCultures()
    {
        using (DataTable tblCultures = SqlStores.CreateDefaultSqlStore().Select($@"
select CultureName
from {DbConfig.SysLangTableName}
where (IsActive is not null and IsActive <> 0)
order by case when IsDefault is not null and IsDefault <> 0 then 1 else 0 end desc, Code"))
        {
            string[] Cultures = tblCultures.Rows.Cast<DataRow>()
                .Select(Row => Row.Field<string>("CultureName"))
                .Where(Culture => !string.IsNullOrWhiteSpace(Culture))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            return Cultures.Length > 0 ? Cultures : ["en-US"];
        }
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
    /// Permits first-account setup on the local HTTPS development listener.
    /// </summary>
    static bool IsLocalRequest(HttpContext Context)
    {
        return Context.Request.IsHttps
            && IsLoopback(Context.Connection.LocalIpAddress)
            && IsLoopback(Context.Connection.RemoteIpAddress);
    }

    /// <summary>
    /// Recognizes both native and mapped loopback addresses.
    /// </summary>
    static bool IsLoopback(IPAddress Address)
    {
        return Address != null && IPAddress.IsLoopback(Address.IsIPv4MappedToIPv6 ? Address.MapToIPv4() : Address);
    }

    /// <summary>
    /// Registers the API routes.
    /// </summary>
    static public void Map(WebApplication App, bool UseLocalSample)
    {
        RouteGroupBuilder Api = App.MapGroup("/api");
        Api.MapGet("/startup", (HttpContext Http, AppUserAccounts Accounts, ApiSessions Sessions) =>
        {
            UserContext Context = null;
            if (Http.Request.Headers.ContainsKey("Authorization") && Sessions.Authenticate(GetAccessToken(Http.Request), out Context) == null)
            {
                return Results.Unauthorized();
            }

            StartupInfo Info = StartupInfo.Resolve(false, Accounts.HasUsers(), Context != null);
            if (Info.Step == StartupStep.RequiresLogin)
            {
                Info = Info with { SupportedCultures = LoadLoginCultures() };
            }
            if (Info.Step == StartupStep.RequiresFirstRun && UseLocalSample && IsLocalRequest(Http))
            {
                Info = Info with { CanCreateFirstAccount = true };
            }
            return Results.Json(Info, Json.CreateJsonOptions(Formatted: false));
        });
        if (UseLocalSample)
        {
            Api.MapPost("/startup/first-account", (HttpContext Http, LoginRequest Request,
                DbConnectionInfo Connection, AppUserAccounts Accounts, ApiSessions Sessions) =>
            {
                if (!IsLocalRequest(Http))
                {
                    return Results.StatusCode(StatusCodes.Status403Forbidden);
                }

                if (string.IsNullOrWhiteSpace(Request.UserName) || Request.UserName.Trim().Length > 64 ||
                    string.IsNullOrWhiteSpace(Request.FullName) || Request.FullName.Trim().Length > 96 ||
                    string.IsNullOrWhiteSpace(Request.Password))
                {
                    return Results.BadRequest();
                }

                lock (fFirstAccountLock)
                {
                    if (Accounts.HasUsers())
                    {
                        return Results.Conflict();
                    }

                    AppUser User = Accounts.CreateFirstAdministrator(Request.UserName, Request.FullName, Request.Password);
                    SampleData.Load(Connection, User.Id);
                    return Results.Ok(Sessions.CreateSession(User));
                }
            });
        }
        Api.MapGet("/login/cultures", () => Results.Ok(LoadLoginCultures()));
        Api.MapPost("/login", (LoginRequest Request, AppUserAccounts Accounts, ApiSessions Sessions) =>
        {
            string Culture = null;
            if (!string.IsNullOrWhiteSpace(Request.CultureCode))
            {
                Culture = LoadLoginCultures().FirstOrDefault(Item => Item.IsSameText(Request.CultureCode));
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
            {
                return Results.Unauthorized();
            }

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
    /// Carries the sign-in credentials and optional culture.
    /// </summary>
    internal sealed class LoginRequest
    {
        /// <summary>
        /// Gets the account name.
        /// </summary>
        public string UserName { get; init; }
        /// <summary>
        /// Gets the display name for local first-account setup.
        /// </summary>
        public string FullName { get; init; }
        /// <summary>
        /// Gets the account password.
        /// </summary>
        public string Password { get; init; }
        /// <summary>
        /// Gets the optional login culture.
        /// </summary>
        public string CultureCode { get; init; }
    }

    /// <summary>
    /// Carries the current refresh credential.
    /// </summary>
    internal sealed class RefreshRequest
    {
        /// <summary>
        /// Gets the refresh token.
        /// </summary>
        public string RefreshToken { get; init; }
    }
}
