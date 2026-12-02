namespace Tripous.Web;

/// <summary>
/// Renders Razor views to HTML for use outside a normal MVC view response.
/// </summary>
public interface IViewToStringConverter
{
    /// <summary>
    /// Renders a Razor partial with its own view data.
    /// </summary>
    Task<string> ViewToStringAsync(string ViewName, object Model, IDictionary<string, object> AdditionalViewData = null);
}
