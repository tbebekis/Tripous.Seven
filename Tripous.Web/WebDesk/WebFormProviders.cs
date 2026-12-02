namespace Tripous.WebDesk;

/// <summary>
/// Resolves standard and custom providers for registered WebDesk forms.
/// </summary>
static public class WebFormProviders
{
    static readonly object fLock = new();
    static readonly Dictionary<string, WebFormProvider> fProviders = new(StringComparer.OrdinalIgnoreCase);
    static readonly StandardWebFormProvider fStandardProvider = new();

    /// <summary>
    /// Registers a custom provider for the form named by its provider attribute.
    /// </summary>
    static public void Register(WebFormProvider Provider)
    {
        ArgumentNullException.ThrowIfNull(Provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(Provider.Name);
        lock (fLock)
        {
            if (!fProviders.TryAdd(Provider.Name, Provider))
            {
                throw new InvalidOperationException($"A provider for web form '{Provider.Name}' is already registered.");
            }
        }
    }

    /// <summary>
    /// Executes the selected provider for a registered form.
    /// </summary>
    static public Task<WebFormProviderPacket> ExecuteAsync(WebFormProviderContext Context)
    {
        ArgumentNullException.ThrowIfNull(Context);
        WebFormProvider Provider;
        lock (fLock)
        {
            fProviders.TryGetValue(Context.Form.Name, out Provider);
        }

        Provider ??= fStandardProvider;
        return Provider.ExecuteAsync(Context);
    }
}
