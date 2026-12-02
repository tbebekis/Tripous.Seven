using Tripous.WebDesk;

namespace MiniCrm.WebApp;

/// <summary>
/// Supplies the MiniCrm user context to the shared WebDesk Ajax endpoint.
/// </summary>
public sealed class AjaxController : WebDeskAjaxController
{
    /// <inheritdoc />
    protected override UserContext GetUserContext()
    {
        return HttpContext.RequestServices.GetRequiredService<WebSession>().UserContext;
    }
}
