using Microsoft.AspNetCore.Mvc;

namespace Tripous.Web;

/// <summary>
/// Provides Razor partial rendering to MVC controllers that return HTML fragments.
/// </summary>
public abstract class WebController : Controller, IViewToStringConverter
{
    /// <inheritdoc />
    [NonAction]
    public Task<string> ViewToStringAsync(string ViewName, object Model, IDictionary<string, object> AdditionalViewData = null)
    {
        return this.RenderPartialViewToStringAsync(ViewName, Model, AdditionalViewData);
    }
}
