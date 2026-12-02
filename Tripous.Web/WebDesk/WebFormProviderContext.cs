using Tripous.Web;

namespace Tripous.WebDesk;

/// <summary>
/// Carries the request services used to render a WebDesk form.
/// </summary>
public sealed record WebFormProviderContext
{
    // ● constructor
    /// <summary>
    /// Initializes a new WebFormProviderContext instance.
    /// </summary>
    /// <param name="Form">The registered form being opened.</param>
    /// <param name="ViewToStringConverter">The Razor renderer for the current request.</param>
    /// <param name="UserContext">The authenticated context for the current request.</param>
    public WebFormProviderContext(
        WebFormDef Form,
        IViewToStringConverter ViewToStringConverter,
        UserContext UserContext)
    {
        this.Form = Form;
        this.ViewToStringConverter = ViewToStringConverter;
        this.UserContext = UserContext;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(
        out WebFormDef Form,
        out IViewToStringConverter ViewToStringConverter,
        out UserContext UserContext)
    {
        Form = this.Form;
        ViewToStringConverter = this.ViewToStringConverter;
        UserContext = this.UserContext;
    }

    // ● properties
    /// <summary>
    /// The registered form being opened.
    /// </summary>
    public WebFormDef Form { get; init; }
    /// <summary>
    /// The Razor renderer for the current request.
    /// </summary>
    public IViewToStringConverter ViewToStringConverter { get; init; }
    /// <summary>
    /// The authenticated context for the current request.
    /// </summary>
    public UserContext UserContext { get; init; }
}
