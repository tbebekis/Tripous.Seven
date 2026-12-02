using System.Text.Json;
using Tripous.RemoteOps;

namespace Tripous.WebDesk;

/// <summary>
/// Handles a named browser operation.
/// </summary>
public abstract class AjaxOperation
{
    /// <summary>
    /// Executes the operation using the current web request context.
    /// </summary>
    public abstract Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context);

    /// <summary>
    /// Reads a text parameter from a browser or direct request.
    /// </summary>
    protected string GetStringParam(RemoteRequest Request, string Name)
    {
        object Value = Request[Name];
        if (Value is JsonElement { ValueKind: JsonValueKind.String } Element)
        {
            return Element.GetString();
        }

        return Value as string;
    }
}
