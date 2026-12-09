namespace RemoteWebTemplateApp;

/// <summary>
/// Supplies the browser session to the common WebDesk Ajax endpoint.
/// </summary>
public sealed class AjaxController : WebDeskAjaxController
{
    /// <inheritdoc />
    protected override UserContext GetUserContext()
    {
        AppUser User = HttpContext.RequestServices.GetRequiredService<WebSession>().Find(HttpContext)?.User;
        return User == null ? null : new UserContext(User);
    }
}
