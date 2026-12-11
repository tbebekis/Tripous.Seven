namespace MiniErp.WebRemApp;

/// <summary>
/// Keeps API credentials on the server and resolves them through the authenticated browser session.
/// </summary>
public sealed class WebSession
{
    internal static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);
    readonly IMemoryCache fCache;

    /// <summary>
    /// Uses the process-local cache to store authenticated API clients.
    /// </summary>
    public WebSession(IMemoryCache Cache)
    {
        fCache = Cache;
    }

    /// <summary>
    /// Stores the server-side session and issues an opaque browser identifier.
    /// </summary>
    internal async Task SignInAsync(HttpContext Http, WebApiClient Api, AppUser User, JsonObject Registry, string Theme)
    {
        string Id = Guid.NewGuid().ToString();
        ClaimsIdentity Identity = new([new Claim(ClaimTypes.NameIdentifier, Id)], CookieAuthenticationDefaults.AuthenticationScheme);
        fCache.Set(Id, new Session(Api, User, Registry, Theme), Lifetime);
        await Http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(Identity));
    }

    /// <summary>
    /// Resolves an authenticated session from the current browser principal.
    /// </summary>
    internal Session Find(HttpContext Http)
    {
        string Id = Http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Id == null ? null : fCache.Get<Session>(Id);
    }

    /// <summary>
    /// Removes the local session and clears its browser cookie.
    /// </summary>
    internal async Task SignOutAsync(HttpContext Http)
    {
        string Id = Http.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Id != null)
        {
            fCache.Remove(Id);
        }
        await Http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    /// <summary>
    /// Holds the remote client and the profile used for workspace presentation.
    /// </summary>
    internal sealed class Session
    {
        /// <summary>
        /// Associates an authenticated API client with a browser user profile.
        /// </summary>
        public Session(WebApiClient Api, AppUser User, JsonObject Registry, string Theme)
        {
            this.Api = Api;
            this.User = User;
            this.Theme = RemoteWorkspaceOperations.Themes.Contains(Theme) ? Theme : "Dark";
            SelectViews = Registry["SelectViews"] == null ? [] :
                Tripous.Json.Deserialize<SelectViewDef[]>(Registry["SelectViews"].ToJsonString());
            OpenDashboard = Registry["OpenDashboard"]?.GetValue<bool>() == true;
            Commands = Tripous.Json.Deserialize<CommandDef[]>(Registry["Commands"].ToJsonString());
            Modules = Registry["Registry"]["Modules"].AsArray()
                .ToDictionary(Item => Item["Name"].GetValue<string>(), StringComparer.OrdinalIgnoreCase);
            Forms = Registry["Registry"]["Forms"].AsArray()
                .Select(Item => RemoteWorkspaceOperations.CreateForm(Item, Modules[Item["Module"].GetValue<string>()]))
                .Where(Form => Form.CanAccess(User))
                .ToDictionary(Form => Form.Name, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>The authenticated API client.</summary>
        public WebApiClient Api { get; }

        /// <summary>The user information supplied to the workspace.</summary>
        public AppUser User { get; }

        /// <summary>The application commands supplied by the API.</summary>
        public CommandDef[] Commands { get; }

        /// <summary>The accessible remote module definitions indexed by name.</summary>
        public IReadOnlyDictionary<string, JsonNode> Modules { get; }

        /// <summary>The accessible browser forms indexed by name.</summary>
        public IReadOnlyDictionary<string, WebFormDef> Forms { get; }

        /// <summary>
        /// Gets the display definitions of the server's standalone views.
        /// </summary>
        public SelectViewDef[] SelectViews { get; }

        /// <summary>
        /// Gets whether the user wants the dashboard to open at startup.
        /// </summary>
        public bool OpenDashboard { get; set; }

        /// <summary>The selected color palette.</summary>
        public string Theme { get; set; }
    }
}
