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

    // ● static public
    /// <summary>
    /// Adds authentication and protected operation routes.
    /// </summary>
    static public void Map(WebApplication App)
    {
        RouteGroupBuilder Api = App.MapGroup("/api");
        Api.MapPost("/login", (LoginRequest Request, AppUserAccounts Accounts, ApiSessions Sessions) =>
        {
            AppUser User = Accounts.Authenticate(Request.UserName, Request.Password);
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

            RemoteResponse Response = RemoteOperations.Execute(Request, Context);
            return Results.Ok(Response.ToJsonObject());
        });
    }

    /// <summary>
    /// Carries the sign-in credentials sent over HTTPS.
    /// </summary>
    internal sealed record LoginRequest(string UserName, string Password);
    /// <summary>
    /// Carries the current refresh credential sent over HTTPS.
    /// </summary>
    internal sealed record RefreshRequest(string RefreshToken);
}
