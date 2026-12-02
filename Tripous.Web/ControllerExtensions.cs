using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;

namespace Tripous.Web;

/// <summary>
/// Provides Razor rendering helpers for MVC controllers.
/// </summary>
static public class ControllerExtensions
{
    /// <summary>
    /// Renders a Razor partial without modifying the controller's view data.
    /// </summary>
    static public async Task<string> RenderPartialViewToStringAsync(this Controller Instance, string ViewName,
        object Model, IDictionary<string, object> AdditionalViewData = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ViewName);

        IServiceProvider Services = Instance.HttpContext.RequestServices;
        IRazorViewEngine Engine = Services.GetRequiredService<IRazorViewEngine>();
        ViewEngineResult Result = Engine.FindView(Instance.ControllerContext, ViewName, isMainPage: false);
        if (!Result.Success)
        {
            Result = Engine.GetView(null, ViewName, isMainPage: false);
        }
        if (!Result.Success)
        {
            throw new InvalidOperationException($"View not found: {ViewName}");
        }

        IModelMetadataProvider Metadata = Services.GetRequiredService<IModelMetadataProvider>();
        ViewDataDictionary ViewData = new(Metadata, Instance.ModelState) { Model = Model };
        if (AdditionalViewData != null)
        {
            foreach (KeyValuePair<string, object> Entry in AdditionalViewData)
            {
                ViewData[Entry.Key] = Entry.Value;
            }
        }

        using (StringWriter Writer = new())
        {
            ViewContext Context = new(Instance.ControllerContext, Result.View, ViewData, Instance.TempData, Writer,
                new HtmlHelperOptions());
            await Result.View.RenderAsync(Context);
            return Writer.ToString();
        }
    }
}
