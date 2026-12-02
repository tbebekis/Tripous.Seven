using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Tripous.RemoteOps;

namespace Tripous.WebDesk;

/// <summary>
/// Registers WebDesk Ajax operations and dispatches browser requests by name.
/// </summary>
public sealed class AjaxOperations
{
    readonly Dictionary<string, Type> fOperations = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Registers the attributed Ajax operations declared in an application assembly.
    /// </summary>
    public void Register(Assembly Assembly)
    {
        ArgumentNullException.ThrowIfNull(Assembly);
        foreach (Type OperationType in Assembly.GetTypes())
        {
            if (OperationType.IsAbstract || OperationType.ContainsGenericParameters
                || !typeof(AjaxOperation).IsAssignableFrom(OperationType))
            {
                continue;
            }

            foreach (AjaxOperationAttribute Attribute in OperationType.GetCustomAttributes<AjaxOperationAttribute>())
            {
                ArgumentException.ThrowIfNullOrWhiteSpace(Attribute.OperationName);
                if (!fOperations.TryAdd(Attribute.OperationName, OperationType))
                {
                    throw new InvalidOperationException($"Ajax operation '{Attribute.OperationName}' is already registered.");
                }
            }
        }
    }

    /// <summary>
    /// Creates and executes the operation named by the request.
    /// </summary>
    public async Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        if (!fOperations.TryGetValue(Request.OperationName, out Type OperationType))
        {
            return null;
        }

        IServiceProvider Services = Context.Controller.HttpContext.RequestServices;
        AjaxOperation Operation = (AjaxOperation)ActivatorUtilities.CreateInstance(Services, OperationType);
        return await Operation.ExecuteAsync(Request, Context);
    }
}
