using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Tripous.RemoteOps;
using Tripous.Web;

namespace Tripous.WebDesk;

/// <summary>
/// Receives authenticated WebDesk Ajax requests and returns the TripousJS response envelope.
/// </summary>
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class WebDeskAjaxController : WebController
{
    /// <summary>
    /// Gets the user context supplied by the application for this request.
    /// </summary>
    protected abstract UserContext GetUserContext();

    /// <summary>
    /// Dispatches a validated browser request to the registered Ajax operation.
    /// </summary>
    [HttpPost("/Ajax/Execute")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Execute([FromBody] RemoteRequest Request)
    {
        if (string.IsNullOrWhiteSpace(Request?.OperationName))
        {
            return BadRequest();
        }

        UserContext UserContext = GetUserContext();
        if (UserContext?.CurrentUser == null)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (!Guid.TryParse(Request.Id, out _))
        {
            Request.Id = Guid.NewGuid().ToString();
        }
        Request.ClientType = RemoteClientType.Web;

        AjaxOperations Operations = HttpContext.RequestServices.GetRequiredService<AjaxOperations>();
        RemoteResponse Response;
        try
        {
            Response = await Operations.ExecuteAsync(Request, new AjaxOperationContext(this, UserContext));
        }
        catch (UnauthorizedAccessException)
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        if (Response == null)
        {
            return NotFound();
        }

        return new JsonResult(new
        {
            Response.IsSuccess,
            ErrorText = Response.IsSuccess ? null : "The data operation could not be completed.",
            Packet = Response.IsSuccess ? Response.ToJsonObject() : null,
        }, Tripous.Json.CreateJsonOptions(Formatted: false));
    }
}
