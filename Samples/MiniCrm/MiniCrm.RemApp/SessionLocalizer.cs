namespace MiniCrm.RemApp;

/// <summary>
/// Resolves local text using the resources sent for the current API session.
/// </summary>
internal sealed class SessionLocalizer(Dictionary<string, string> Resources) : ILocalizer
{
    // ● private fields
    readonly Dictionary<string, string> fResources = new(Resources, StringComparer.OrdinalIgnoreCase);

    // ● public
    /// <inheritdoc />
    public string GetText(string Key)
    {
        return GetText(Key, null);
    }
    /// <inheritdoc />
    public string GetText(string Key, string Default)
    {
        return fResources.GetValueOrDefault(Key) ?? Default ?? Key;
    }
    /// <inheritdoc />
    public string GetText(string LangId, string Key, string Default)
    {
        return Default ?? Key;
    }
}
