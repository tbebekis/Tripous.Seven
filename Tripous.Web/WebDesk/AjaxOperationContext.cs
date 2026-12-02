using Tripous.Web;

namespace Tripous.WebDesk;

/// <summary>
/// Carries the request services available to an Ajax operation.
/// </summary>
public sealed record AjaxOperationContext
{
    // ● constructor
    /// <summary>
    /// Initializes a new AjaxOperationContext instance.
    /// </summary>
    /// <param name="Controller">The controller that received the request.</param>
    /// <param name="UserContext">The authenticated user context for the request.</param>
    public AjaxOperationContext(WebController Controller, UserContext UserContext)
    {
        this.Controller = Controller;
        this.UserContext = UserContext;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(out WebController Controller, out UserContext UserContext)
    {
        Controller = this.Controller;
        UserContext = this.UserContext;
    }

    // ● properties
    /// <summary>
    /// The controller that received the request.
    /// </summary>
    public WebController Controller { get; init; }
    /// <summary>
    /// The authenticated user context for the request.
    /// </summary>
    public UserContext UserContext { get; init; }
}
