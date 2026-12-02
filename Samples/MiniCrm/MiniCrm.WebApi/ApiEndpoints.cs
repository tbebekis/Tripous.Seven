namespace MiniCrm.WebApi;

/// <summary>
/// Maps the MiniCrm authentication and operation endpoints.
/// </summary>
static internal class ApiEndpoints
{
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
    /// Returns active login cultures with the default language first.
    /// </summary>
    static string[] LoadLoginCultures()
    {
        string SqlText = $@"
            select CultureName
            from {DbConfig.SysLangTableName}
            where IsActive = 1
            order by IsDefault desc, Code";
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

    // ● static public
    /// <summary>
    /// Adds authentication and protected operation routes.
    /// </summary>
    static public void Map(WebApplication App)
    {
        RouteGroupBuilder Api = App.MapGroup("/api");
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
    internal sealed record LoginRequest(string UserName, string Password, string CultureCode = null);
    /// <summary>
    /// Carries the current refresh credential sent over HTTPS.
    /// </summary>
    internal sealed record RefreshRequest(string RefreshToken);
}
