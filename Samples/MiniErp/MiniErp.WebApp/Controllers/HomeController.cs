namespace MiniErp.WebApp;

/// <summary>
/// Serves the startup page, sign-in flow and signed-in workspace.
/// </summary>
public sealed class HomeController : Controller
{
    // ● private
    /// <summary>
    /// Builds the startup view for the current installation state.
    /// </summary>
    IActionResult ShowStartup(string UserName = null, string Message = null)
    {
        StartupInfo Info = AppHost.GetStartupInfo(Database, User.Identity?.IsAuthenticated == true);
        return ShowStartup(Info, UserName, Message);
    }
    /// <summary>
    /// Renders the startup page using the resolved step.
    /// </summary>
    IActionResult ShowStartup(StartupInfo Info, string UserName = null, string Message = null)
    {
        ViewData["PublicDemo"] = Database.IsPublicDemo;
        return View(nameof(Startup), new StartupPageModel(Database.GetSetupInfo(Info, HttpContext), UserName, Message));
    }
    /// <summary>
    /// Issues the browser authentication cookie for a validated account.
    /// </summary>
    async Task<IActionResult> CompleteSignInAsync(AppUser Account)
    {
        ClaimsIdentity Identity = new(
            [
                new Claim(ClaimTypes.NameIdentifier, Account.Id),
                new Claim("CultureCode", Account.CultureCode ?? string.Empty)
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(Identity));
        return RedirectToAction(nameof(Startup));
    }

    // ● public
    /// <summary>
    /// Displays the startup page that precedes the signed-in workspace.
    /// </summary>
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Startup()
    {
        StartupInfo Info = AppHost.GetStartupInfo(Database, User.Identity?.IsAuthenticated == true);
        if (Info.Step == StartupStep.Ready)
        {
            return RedirectToAction(nameof(Workspace));
        }

        return ShowStartup(Info);
    }
    /// <summary>
    /// Returns the next startup step as PascalCase JSON.
    /// </summary>
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult GetStartupInfo()
    {
        StartupInfo Info = AppHost.GetStartupInfo(Database, User.Identity?.IsAuthenticated == true);
        return new JsonResult(Database.GetSetupInfo(Info, HttpContext), Tripous.Json.CreateJsonOptions(Formatted: false));
    }
    /// <summary>
    /// Prepares the database after the local operator confirms setup.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult SetUpDatabase(DatabaseConnectionForm Form)
    {
        if (!Database.CanRunSetup(HttpContext))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            DbConnectionInfo Connection = null;
            if (Database.GetConfiguredConnection() == null)
            {
                if (!ModelState.IsValid)
                {
                    return ShowStartup(Message: "Check the database connection fields and try again.");
                }
                Connection = Form.BuildConnection();
            }

            Database.CreateDatabase(Connection?.DbServerType, Connection?.ConnectionString, Connection?.CommandTimeoutSeconds);
        }
        catch (Exception)
        {
            return ShowStartup(Message: "Could not prepare the Mini ERP database. Check the server connection settings and try again.");
        }

        return RedirectToAction(nameof(Startup));
    }
    /// <summary>
    /// Builds a masked preview of the connection string entered into the dialog.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult PreviewDatabaseConnection(DatabaseConnectionForm Form)
    {
        if (!Database.CanRunSetup(HttpContext) || Database.GetAccounts() != null)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            return Content(Form.BuildConnection(ForPreview: true).ConnectionString, "text/plain");
        }
        catch (Exception)
        {
            return BadRequest("Could not build the connection string.");
        }
    }
    /// <summary>
    /// Tests the connection on the host without creating a missing database.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> TestDatabaseConnection(DatabaseConnectionForm Form, CancellationToken Cancellation)
    {
        if (!Database.CanRunSetup(HttpContext) || Database.GetAccounts() != null)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            DbConnectionInfo Connection = Database.GetConfiguredConnection() ?? Form.BuildConnection();
            string ConnectionString = Connection.NativeConnectionString;
            if (Connection.DbServerType == DbServerType.Sqlite)
            {
                SqliteConnectionStringBuilder Settings = new(ConnectionString);
                if (Settings.Mode == SqliteOpenMode.ReadWriteCreate)
                {
                    Settings.Mode = SqliteOpenMode.ReadWrite;
                }
                ConnectionString = Settings.ConnectionString;
            }

            using (System.Data.Common.DbConnection TestConnection = Connection.GetSqlProvider().CreateConnection(ConnectionString))
            {
                await TestConnection.OpenAsync(Cancellation);
            }
            return Content("Connection succeeded.", "text/plain");
        }
        catch (Exception) when (!Cancellation.IsCancellationRequested)
        {
            return BadRequest("Could not connect to the database. If it is a new database, use OK to create it.");
        }
    }
    /// <summary>
    /// Creates and signs in the first account for an empty database.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateFirstAccount(string UserName, string FullName, string Password, string ConfirmPassword)
    {
        if (!Database.CanRunSetup(HttpContext))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (string.IsNullOrWhiteSpace(UserName) || UserName.Trim().Length > 64
            || string.IsNullOrWhiteSpace(FullName) || FullName.Trim().Length > 96
            || string.IsNullOrWhiteSpace(Password) || Password != ConfirmPassword)
        {
            return ShowStartup(UserName, "Enter a name, a user name and matching passwords.");
        }

        AppUser Account = Database.CreateFirstAccount(UserName, FullName, Password);
        if (Account == null)
        {
            return RedirectToAction(nameof(Startup));
        }

        return await CompleteSignInAsync(Account);
    }
    /// <summary>
    /// Verifies an active account and signs this browser in.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> SignIn(string UserName, string Password, string CultureCode)
    {
        AppUserAccounts Accounts = Database.GetAccounts();
        string Culture = null;
        if (Accounts != null && !string.IsNullOrWhiteSpace(CultureCode))
        {
            Culture = AppDb.LoadLoginCultures().FirstOrDefault(Item => Item.IsSameText(CultureCode));
        }
        AppUser Account = Database.IsPublicDemo && !string.Equals(UserName, PublicDemo.UserName, StringComparison.OrdinalIgnoreCase)
            ? null : Accounts?.Authenticate(UserName, Password, Database.IsPublicDemo ? null : Culture);
        if (Account == null || (Database.IsPublicDemo && !PublicDemo.IsDemoUser(Account)))
        {
            return ShowStartup(UserName, "Invalid user name or password.");
        }

        return await CompleteSignInAsync(Account);
    }
    /// <summary>
    /// Displays the workspace for the current validated account.
    /// </summary>
    [Authorize]
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Workspace()
    {
        UserContext Context = HttpContext.RequestServices.GetRequiredService<WebSession>().UserContext;
        string Theme = Config.GetValue(AppSettings.Theme, Context);
        ViewData["ApplicationVersion"] = Sys.GetAssemblyReleaseVersion(typeof(HomeController).Assembly);
        ViewData["OpenDashboard"] = bool.TryParse(Config.GetValue(AppSettings.OpenDashboardOnStartup, Context),
            out bool OpenDashboard) && OpenDashboard;
        ViewData["Theme"] = AppSettings.Themes.FirstOrDefault(Item => Item.IsSameText(Theme)) ?? "Dark";
        DbConnectionInfo Connection = Database.GetReadyConnection();
        ViewData["ConnectionDisplay"] = Connection == null ? null : $"{Connection.Name} · {Connection.DbServerType}";
        ViewData["LogSql"] = (Context.CurrentUser.IsAdmin || Context.CurrentUser.IsGod) && Db.Settings.LogSqlStatements;
        return View(Context.CurrentUser);
    }
    /// <summary>
    /// Clears the authentication cookie and returns to the startup page.
    /// </summary>
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Startup));
    }

    // ● properties
    /// <summary>
    /// Gets the database setup state shared by the web host.
    /// </summary>
    AppDb Database => HttpContext.RequestServices.GetRequiredService<AppDb>();
}
