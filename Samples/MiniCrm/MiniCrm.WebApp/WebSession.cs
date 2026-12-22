namespace MiniCrm.WebApp;

/// <summary>
/// Holds the user context validated for the current browser request.
/// </summary>
internal sealed class WebSession
{
    // ● static public
    /// <summary>
    /// Checks the cookie account against the database and resolves its current permissions.
    /// </summary>
    static public async Task ValidatePrincipalAsync(CookieValidatePrincipalContext Context)
    {
        IServiceProvider Services = Context.HttpContext.RequestServices;
        AppDb Database = Services.GetRequiredService<AppDb>();
        AppUserAccounts Accounts = Database.GetAccounts();
        AppUser Account = Accounts?.FindActiveProfile(
            Context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier),
            Context.Principal?.FindFirstValue("CultureCode"));
        if (Account == null || (Database.IsPublicDemo && !PublicDemo.IsDemoUser(Account)))
        {
            Context.RejectPrincipal();
            await Context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        WebSession Session = Services.GetRequiredService<WebSession>();
        Session.UserContext = new UserContext(Account) { CompanyId = SystemSchema.DefaultCompanyId };
    }

    // ● properties
    /// <summary>
    /// Gets the active account and company for this request.
    /// </summary>
    public UserContext UserContext { get; private set; }
}
