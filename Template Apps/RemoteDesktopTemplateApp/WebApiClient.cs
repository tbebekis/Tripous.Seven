namespace RemoteDesktopTemplateApp;

/// <summary>
/// Signs in to the application Web API and sends authenticated HTTP requests.
/// </summary>
public sealed class WebApiClient
{
    // ● private fields
    readonly HttpClient fHttp;
    readonly Action<string> fLogSql;

    static readonly JsonSerializerOptions fJsonOptions = Json.CreateJsonOptions(Formatted: false);
    readonly SemaphoreSlim fRefreshGate = new(1, 1);
    TokenPair fTokens;
    DateTimeOffset fExpiresAt;

    // ● constructor
    /// <summary>
    /// Stores the HTTP client used to communicate with the application Web API.
    /// </summary>
    public WebApiClient(HttpClient Http, Action<string> LogSql = null)
    {
        fHttp = Http;
        fLogSql = LogSql;
    }

    // ● private
    /// <summary>
    /// Reads a successful token response and updates the in-memory credentials.
    /// </summary>
    async Task ReadTokensAsync(HttpResponseMessage Response, DateTimeOffset StartedAt, CancellationToken Cancellation)
    {
        Response.EnsureSuccessStatusCode();
        TokenPair Tokens = await Response.Content.ReadFromJsonAsync<TokenPair>(fJsonOptions, Cancellation);
        if (Tokens == null || string.IsNullOrEmpty(Tokens.AccessToken) || string.IsNullOrEmpty(Tokens.RefreshToken))
        {
            throw new InvalidOperationException("The API did not return a token pair.");
        }

        fTokens = Tokens;
        fExpiresAt = StartedAt.AddSeconds(Tokens.ExpiresIn);
    }
    /// <summary>
    /// Refreshes the credentials when required, allowing only one refresh at a time.
    /// </summary>
    async Task<string> GetAccessTokenAsync(CancellationToken Cancellation)
    {
        await fRefreshGate.WaitAsync(Cancellation);
        try
        {
            if (fTokens == null)
            {
                throw new InvalidOperationException("Sign in to the application API first.");
            }

            return await GetOrRefreshAccessTokenAsync(Cancellation);
        }
        finally
        {
            fRefreshGate.Release();
        }
    }
    /// <summary>
    /// Gets the access token with the session lock held, refreshing it if it has expired.
    /// </summary>
    async Task<string> GetOrRefreshAccessTokenAsync(CancellationToken Cancellation)
    {
        DateTimeOffset UtcNow = DateTimeOffset.UtcNow;
        if (UtcNow >= fExpiresAt)
        {
            string RefreshToken = fTokens.RefreshToken;
            // A failed or interrupted refresh may have consumed the old token.
            fTokens = null;
            using (HttpResponseMessage Response = await fHttp.PostAsJsonAsync(
                "api/refresh", new { RefreshToken }, fJsonOptions, Cancellation))
            {
                await ReadTokensAsync(Response, UtcNow, Cancellation);
            }
        }

        return fTokens.AccessToken;
    }

    // ● public
    /// <summary>
    /// Waits for the API startup probe, within the supplied timeout.
    /// </summary>
    public async Task WaitUntilReadyAsync(TimeSpan Timeout, CancellationToken Cancellation)
    {
        using (CancellationTokenSource Deadline = CancellationTokenSource.CreateLinkedTokenSource(Cancellation))
        {
            Deadline.CancelAfter(Timeout);
            try
            {
                while (true)
                {
                    try
                    {
                        using (HttpResponseMessage Response = await fHttp.GetAsync("health/ready", Deadline.Token))
                        {
                            if (Response.StatusCode == HttpStatusCode.NoContent)
                            {
                                return;
                            }

                            if (Response.StatusCode != HttpStatusCode.ServiceUnavailable)
                            {
                                throw new HttpRequestException($"Unexpected response from the application API readiness endpoint: {(int)Response.StatusCode}.");
                            }
                        }
                    }
                    catch (HttpRequestException Error) when (Error.HttpRequestError == HttpRequestError.ConnectionError)
                    {
                        // The API and desktop client can start in parallel.
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(250), Deadline.Token);
                }
            }
            catch (OperationCanceledException) when (!Cancellation.IsCancellationRequested)
            {
                throw new TimeoutException("The application API did not become ready in time.");
            }
        }
    }
    /// <summary>
    /// Reads the next startup step from the API.
    /// </summary>
    public async Task<StartupInfo> GetStartupInfo(bool SignedIn, CancellationToken Cancellation)
    {
        using (HttpRequestMessage Request = new(HttpMethod.Get, "api/startup"))
        {
            if (SignedIn)
            {
                string Token = await GetAccessTokenAsync(Cancellation);
                Request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
            }

            using (HttpResponseMessage Response = await fHttp.SendAsync(Request, Cancellation))
            {
                Response.EnsureSuccessStatusCode();
                return await Response.Content.ReadFromJsonAsync<StartupInfo>(fJsonOptions, Cancellation)
                    ?? throw new InvalidOperationException("The API returned no startup information.");
            }
        }
    }
    /// <summary>
    /// Asks the API to prepare the configured or newly supplied database.
    /// </summary>
    public async Task SetUpDatabase(DbConnectionInfo Connection, CancellationToken Cancellation)
    {
        DbServerType? ServerType = Connection?.DbServerType;
        string ConnectionString = Connection?.ConnectionString;
        using (HttpResponseMessage Response = await fHttp.PostAsJsonAsync("api/startup/database",
            new { ServerType, ConnectionString }, fJsonOptions, Cancellation))
        {
            Response.EnsureSuccessStatusCode();
        }
    }
    /// <summary>
    /// Signs in with an active account and keeps its token pair in memory.
    /// </summary>
    public async Task<bool> SignInAsync(string UserName, string Password, CancellationToken Cancellation = default,
        string CultureCode = null)
    {
        return await StartSessionAsync("api/login", new { UserName, Password, CultureCode },
            HttpStatusCode.Unauthorized, Cancellation);
    }
    /// <summary>
    /// Creates the first account and starts its session. Returns false if setup is already complete.
    /// </summary>
    public async Task<bool> CreateFirstAccountAsync(string UserName, string FullName, string Password,
        CancellationToken Cancellation)
    {
        return await StartSessionAsync("api/startup/first-account", new { UserName, FullName, Password },
            HttpStatusCode.Conflict, Cancellation);
    }
    /// <summary>
    /// Posts credentials and stores the token pair returned by the API.
    /// </summary>
    async Task<bool> StartSessionAsync<T>(string Path, T Credentials, HttpStatusCode RejectedStatus,
        CancellationToken Cancellation)
    {
        await fRefreshGate.WaitAsync(Cancellation);
        try
        {
            fTokens = null;
            DateTimeOffset StartedAt = DateTimeOffset.UtcNow;
            using (HttpResponseMessage Response = await fHttp.PostAsJsonAsync(
                Path, Credentials, fJsonOptions, Cancellation))
            {
                if (Response.StatusCode == RejectedStatus)
                {
                    return false;
                }

                await ReadTokensAsync(Response, StartedAt, Cancellation);
                return true;
            }
        }
        finally
        {
            fRefreshGate.Release();
        }
    }
    /// <summary>
    /// Revokes the current API session and discards its credentials.
    /// </summary>
    public async Task SignOutAsync(CancellationToken Cancellation = default)
    {
        await fRefreshGate.WaitAsync(Cancellation);
        try
        {
            if (fTokens == null)
            {
                return;
            }

            string AccessToken = await GetOrRefreshAccessTokenAsync(Cancellation);
            using (HttpRequestMessage Message = new(HttpMethod.Post, "api/logout"))
            {
                Message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
                using (HttpResponseMessage Response = await fHttp.SendAsync(Message, Cancellation))
                {
                    if (Response.StatusCode != HttpStatusCode.Unauthorized)
                    {
                        Response.EnsureSuccessStatusCode();
                    }
                }
            }
        }
        finally
        {
            fTokens = null;
            fRefreshGate.Release();
        }
    }
    /// <summary>
    /// Sends a remote operation and returns its named results and status as JSON.
    /// </summary>
    public async Task<JsonObject> ExecuteAsync(RemoteRequest Request, CancellationToken Cancellation = default)
    {
        Request["IncludeSqlLog"] ??= IncludeSqlLog;
        string AccessToken = await GetAccessTokenAsync(Cancellation);
        using (HttpRequestMessage Message = new(HttpMethod.Post, "api/operations"))
        {
            Message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
            Message.Content = JsonContent.Create(Request, options: fJsonOptions);
            using (HttpResponseMessage Response = await fHttp.SendAsync(Message, Cancellation))
            {
                Response.EnsureSuccessStatusCode();
                JsonObject Result = await Response.Content.ReadFromJsonAsync<JsonObject>(fJsonOptions, Cancellation)
                    ?? throw new InvalidOperationException("The API did not return an operation response.");
                if (Result["SqlStatements"] is JsonArray Statements)
                {
                    foreach (JsonNode Statement in Statements)
                    {
                        fLogSql?.Invoke(Statement.GetValue<string>());
                    }
                }
                return Result;
            }
        }
    }
    /// <summary>
    /// Gets or sets whether to request SQL diagnostics for this client's operations.
    /// </summary>
    public bool IncludeSqlLog { get; set; }

    /// <summary>
    /// Holds the credentials and access lifetime returned by the API.
    /// </summary>
    sealed record TokenPair
    {
        // ● constructor
        /// <summary>
        /// Initializes a new TokenPair instance.
        /// </summary>
        public TokenPair(string AccessToken, string RefreshToken, int ExpiresIn)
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
}
