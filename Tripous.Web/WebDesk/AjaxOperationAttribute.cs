namespace Tripous.WebDesk;

/// <summary>
/// Registers a name under which a WebDesk Ajax operation can be called.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class AjaxOperationAttribute : Attribute
{
    // ● constructor
    /// <summary>
    /// Sets the browser operation name.
    /// </summary>
    public AjaxOperationAttribute(string OperationName)
    {
        this.OperationName = OperationName;
    }

    /// <summary>
    /// Gets the operation name used by the browser.
    /// </summary>
    public string OperationName { get; }
}
