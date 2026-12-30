namespace RemoteWebTemplateApp;

/// <summary>
/// Connects the browser startup screen to the application Web API sign-in flow.
/// </summary>
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HomeController : Controller
{
    readonly IHttpClientFactory fClients;
    readonly WebSession fSession;
    readonly IWebHostEnvironment fEnvironment;

    /// <summary>
    /// Receives the API HTTP client factory and browser session accessor.
    /// </summary>
    public HomeController(IHttpClientFactory Clients, WebSession Session, IWebHostEnvironment Environment)
    {
        fClients = Clients;
        fSession = Session;
        fEnvironment = Environment;
    }
    /// <summary>
    /// Displays sign-in when the API reports that its database and accounts are ready.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Startup(CancellationToken Cancellation)
    {
        if (fSession.Find(HttpContext) != null)
        {
            return RedirectToAction(nameof(Workspace));
        }

        try
        {
            using (HttpClient Http = fClients.CreateClient("ApplicationApi"))
            {
                StartupInfo Info = await new WebApiClient(Http).GetStartupInfo(false, Cancellation);
                if (!CanRunSetup(Http.BaseAddress))
                {
                    Info = Info with { CanSetUpDatabase = false, CanCreateFirstAccount = false, DefaultDatabasePath = null };
                }
                return View(nameof(Startup), Info);
            }
        }
        catch (HttpRequestException)
        {
            ViewData["Message"] = "Could not connect to RemoteWebTemplateApp WebApi.";
            return View(nameof(Startup), new StartupInfo(StartupStep.PreparingDatabase));
        }
    }
    /// <summary>
    /// Authenticates with the API and starts a browser session after reading the remote profile.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string UserName, string Password, string CultureCode, CancellationToken Cancellation)
    {
        if (fSession.Find(HttpContext) != null)
        {
            return RedirectToAction(nameof(Workspace));
        }

        WebApiClient Api = new(fClients.CreateClient("ApplicationApi"));
        string Message = "Invalid user name or password.";
        try
        {
            if (await Api.SignInAsync(UserName, Password, Cancellation, CultureCode))
            {
                return await CompleteSignInAsync(Api, UserName, Cancellation);
            }
        }
        catch (Exception Error) when (Error is HttpRequestException or InvalidOperationException)
        {
            Message = "Could not start the RemoteWebTemplateApp session.";
        }

        IActionResult Result = await Startup(Cancellation);
        if (Result is ViewResult { Model: StartupInfo { Step: StartupStep.RequiresLogin } })
        {
            ViewData["UserName"] = UserName;
            ViewData["CultureCode"] = CultureCode;
            ViewData["Message"] = Message;
        }
        return Result;
    }
    /// <summary>
    /// Confirms preparation of the API's configured or suggested development database.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetUpDatabase(CancellationToken Cancellation)
    {
        using (HttpClient Http = fClients.CreateClient("ApplicationApi"))
        {
            if (!CanRunSetup(Http.BaseAddress))
            {
                return StatusCode(StatusCodes.Status403Forbidden);
            }

            try
            {
                WebApiClient Api = new(Http);
                StartupInfo Info = await Api.GetStartupInfo(false, Cancellation);
                if (Info.Step != StartupStep.RequiresConnectionSetup || !Info.CanSetUpDatabase)
                {
                    return RedirectToAction(nameof(Startup));
                }

                DbConnectionInfo Connection = null;
                if (!string.IsNullOrWhiteSpace(Info.DefaultDatabasePath))
                {
                    Connection = new DbConnectionInfo
                    {
                        DbServerType = DbServerType.Sqlite,
                        ConnectionString = new SqliteConnectionStringBuilder
                        {
                            DataSource = Info.DefaultDatabasePath,
                            ForeignKeys = true,
                        }.ConnectionString,
                    };
                }
                await Api.SetUpDatabase(Connection, Cancellation);
                return RedirectToAction(nameof(Startup));
            }
            catch (HttpRequestException)
            {
                return await ShowSetupErrorAsync("Could not prepare the API database.", Cancellation);
            }
        }
    }
    /// <summary>
    /// Creates the first administrator and uses the API session issued on success.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFirstAccount(string UserName, string FullName, string Password,
        string ConfirmPassword, CancellationToken Cancellation)
    {
        HttpClient Http = fClients.CreateClient("ApplicationApi");
        if (!CanRunSetup(Http.BaseAddress))
        {
            Http.Dispose();
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        bool Retained = false;
        try
        {
            WebApiClient Api = new(Http);
            StartupInfo Info = await Api.GetStartupInfo(false, Cancellation);
            if (Info.Step != StartupStep.RequiresFirstRun || !Info.CanCreateFirstAccount)
            {
                return RedirectToAction(nameof(Startup));
            }
            if (string.IsNullOrWhiteSpace(Password) || Password != ConfirmPassword)
            {
                return await ShowSetupErrorAsync("The passwords must match.", Cancellation);
            }
            if (!await Api.CreateFirstAccountAsync(UserName, FullName, Password, Cancellation))
            {
                return RedirectToAction(nameof(Startup));
            }

            IActionResult Result = await CompleteSignInAsync(Api, UserName, Cancellation);
            Retained = true;
            return Result;
        }
        catch (Exception Error) when (Error is HttpRequestException or InvalidOperationException)
        {
            return await ShowSetupErrorAsync("Could not finish the first-account setup.", Cancellation);
        }
        finally
        {
            if (!Retained)
            {
                Http.Dispose();
            }
        }
    }
    /// <summary>
    /// Permits development provisioning only for a local browser and local API over HTTPS.
    /// </summary>
    bool CanRunSetup(Uri ApiAddress)
    {
        IPAddress Address = HttpContext.Connection.RemoteIpAddress;
        return fEnvironment.IsDevelopment() && Request.IsHttps && ApiAddress.IsLoopback
            && Address != null && IPAddress.IsLoopback(Address.IsIPv4MappedToIPv6 ? Address.MapToIPv4() : Address);
    }
    /// <summary>
    /// Redisplays the API startup state with its setup error.
    /// </summary>
    async Task<IActionResult> ShowSetupErrorAsync(string Message, CancellationToken Cancellation)
    {
        IActionResult Result = await Startup(Cancellation);
        if (Result is ViewResult)
        {
            ViewData["Message"] = Message;
        }
        return Result;
    }
    /// <summary>
    /// Loads the remote session metadata before creating the browser session.
    /// </summary>
    async Task<IActionResult> CompleteSignInAsync(WebApiClient Api, string UserName, CancellationToken Cancellation)
    {
        try
        {
        JsonObject Profile = await Api.ExecuteAsync(new RemoteRequest
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = "App.GetStringResources",
            ClientType = RemoteClientType.Web,
        }, Cancellation);
        if (Profile["IsSuccess"]?.GetValue<bool>() != true ||
            !UserLevels.TryParse(Profile["UserLevel"]?.GetValue<string>(), out UserLevel Level))
        {
            throw new InvalidOperationException("The API returned no user profile.");
        }

        AppUser User = new()
        {
            UserName = UserName,
            UserLevel = Level,
            CultureCode = Profile["CultureCode"]?.GetValue<string>(),
            IsActive = true,
        };
        JsonObject Registry = await Api.ExecuteAsync(new RemoteRequest
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = "App.GetDesktopRegistry",
            ClientType = RemoteClientType.Web,
        }, Cancellation);
        if (Registry["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException("The API returned no workspace registry.");
        }

        JsonObject Preferences = await Api.ExecuteAsync(new RemoteRequest
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = "Settings.Load",
            ClientType = RemoteClientType.Web,
        }, Cancellation);
        string Theme = Preferences["Settings"]?["Scopes"]?["User"]?.AsArray()
            .FirstOrDefault(Item => Item["Definition"]?["Name"]?.GetValue<string>() == "Ui.Theme")?["Value"]?.GetValue<string>();
        await fSession.SignInAsync(HttpContext, Api, User, Registry, Theme);
        return RedirectToAction(nameof(Workspace));
        }
        catch
        {
            await RevokeAsync(Api);
            throw;
        }
    }
    /// <summary>
    /// Displays the workspace for the current browser session.
    /// </summary>
    [HttpGet]
    [Authorize]
    public IActionResult Workspace()
    {
        WebSession.Session Session = fSession.Find(HttpContext);
        if (Session == null)
        {
            return RedirectToAction(nameof(Startup));
        }

        ViewData["Theme"] = Session.Theme;
        ViewData["ApplicationVersion"] = Tripous.Sys.GetAssemblyReleaseVersion(typeof(HomeController).Assembly);
        ViewData["ConnectionDisplay"] = "Web API";
        ViewData["LogSql"] = false;
        return View(Session.User);
    }
    /// <summary>
    /// Closes the browser session and revokes its API tokens.
    /// </summary>
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        WebSession.Session Session = fSession.Find(HttpContext);
        await fSession.SignOutAsync(HttpContext);
        if (Session != null)
        {
            await RevokeAsync(Session.Api);
        }
        return RedirectToAction(nameof(Startup));
    }
    /// <summary>
    /// Revokes an API session with a bounded wait even if the browser disconnects.
    /// </summary>
    static async Task RevokeAsync(WebApiClient Api)
    {
        using (CancellationTokenSource Deadline = new(TimeSpan.FromSeconds(5)))
        {
            try
            {
                await Api.SignOutAsync(Deadline.Token);
            }
            catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException)
            {
                // The API applies its normal expiry when a logout request cannot reach it.
            }
        }
    }
}
