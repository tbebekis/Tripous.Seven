using System.Text.Json;

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Manages a desktop client's local Web API address and its connection prompt.
/// </summary>
public sealed class RemoteConnectionSettings
{
    readonly string fFileName;
    readonly string fDefaultAddress;

    /// <summary>
    /// Uses the application's own settings directory and sample endpoint.
    /// </summary>
    public RemoteConnectionSettings(string DefaultAddress)
    {
        if (!TryParse(DefaultAddress, out Uri Address))
        {
            throw new ArgumentException("A default HTTPS API address is required.", nameof(DefaultAddress));
        }

        fDefaultAddress = Address.AbsoluteUri;
        string Folder = SysConfig.AppFolderPath;
        if (!Path.IsPathFullyQualified(Folder))
        {
            string ApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(ApplicationData))
            {
                ApplicationData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            }
            Folder = Path.Combine(ApplicationData, Folder);
        }
        fFileName = Path.Combine(Folder, "connection.json");
    }

    /// <summary>
    /// Reads the local address if the user has configured one.
    /// </summary>
    public Uri Load()
    {
        try
        {
            if (File.Exists(fFileName))
            {
                JsonElement Settings = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(fFileName));
                if (Settings.ValueKind == JsonValueKind.Object
                    && Settings.TryGetProperty("BaseUrl", out JsonElement Value)
                    && Value.ValueKind == JsonValueKind.String
                    && TryParse(Value.GetString(), out Uri Address))
                {
                    return Address;
                }
            }
            else
            {
                string LegacyName = Path.Combine(Path.GetDirectoryName(fFileName), "api-address.txt");
                if (File.Exists(LegacyName) && TryParse(File.ReadAllText(LegacyName), out Uri Address))
                {
                    return Address;
                }
            }
        }
        catch (Exception Error) when (Error is IOException or UnauthorizedAccessException or JsonException)
        {
            Sys.LogWarn("Could not read the local API connection settings.");
        }

        return null;
    }

    /// <summary>
    /// Validates and saves the normalized HTTPS base address in the per-user settings directory.
    /// </summary>
    public void Save(Uri Address)
    {
        ArgumentNullException.ThrowIfNull(Address);
        if (!Address.IsAbsoluteUri || !TryParse(Address.AbsoluteUri, out Uri ValidatedAddress))
        {
            throw new ArgumentException("A valid HTTPS API address is required.", nameof(Address));
        }

        Directory.CreateDirectory(Path.GetDirectoryName(fFileName));
        string TemporaryName = fFileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            string Text = JsonSerializer.Serialize(new { BaseUrl = ValidatedAddress.AbsoluteUri }, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(TemporaryName, Text);
            File.Move(TemporaryName, fFileName, overwrite: true);
        }
        finally
        {
            File.Delete(TemporaryName);
        }
    }

    /// <summary>
    /// Remembers a confirmed connection without preventing sign-in if local storage is unavailable.
    /// </summary>
    public void Remember(Uri Address)
    {
        try
        {
            Save(Address);
        }
        catch (Exception Error) when (Error is IOException or UnauthorizedAccessException)
        {
            Sys.LogWarn("Could not save the local API connection settings.");
        }
    }

    /// <summary>
    /// Opens the shared prompt and validates the address before accepting it.
    /// </summary>
    public async Task<Uri> PromptAsync(Window Owner, Uri Current = null, string Message = "Enter the Web API HTTPS address.")
    {
        string Text = Current?.AbsoluteUri ?? fDefaultAddress;
        while (Owner.IsVisible)
        {
            InputBoxData Input = await InputBox.ShowModal(Message, Text, Owner);
            if (!Input.Result)
            {
                break;
            }

            Text = Input.Value;
            if (TryParse(Text, out Uri Address))
            {
                return Address;
            }
            Message = "Enter a complete HTTPS address for the Web API.";
        }

        return null;
    }

    /// <summary>
    /// Shows the client connection preference from Application Settings.
    /// </summary>
    public async Task EditAsync(Window Owner, Uri Current)
    {
        Uri Previous = Load() ?? Current;
        Uri Address = await PromptAsync(Owner, Previous, "Web API address for the next sign-in.");
        if (Address == null || Address == Previous)
        {
            return;
        }

        try
        {
            Save(Address);
            await MessageBox.Info("The API address will be used the next time you open the application.", Owner);
        }
        catch (Exception Error) when (Error is IOException or UnauthorizedAccessException)
        {
            await MessageBox.Error("Could not save the local API connection settings.", Owner);
        }
    }

    /// <summary>
    /// Starts with the saved address and offers retry or editing if the connection fails.
    /// </summary>
    public async Task<(Uri Address, T Result)> ConnectAsync<T>(Window Owner, Func<Uri, Task<T>> Connect,
        Uri SelectedAddress = null, CancellationToken Cancellation = default) where T : class
    {
        Uri Address = SelectedAddress ?? Load();
        if (Address == null)
        {
            Address = await PromptAsync(Owner);
        }

        while (Address != null && !Cancellation.IsCancellationRequested && Owner.IsVisible)
        {
            try
            {
                return (Address, await Connect(Address));
            }
            catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
            {
                return default;
            }
            catch (Exception Error) when (Error is HttpRequestException or TimeoutException or OperationCanceledException
                or JsonException or InvalidOperationException)
            {
                if (!Owner.IsVisible)
                {
                    return default;
                }

                await MessageBox.Error($"Could not connect to the Web API at {Address}. {Error.Message}", Owner);
                Address = await PromptAsync(Owner, Address, "Check that the Web API is running, then retry or change the address.");
            }
        }

        return default;
    }

    /// <summary>
    /// Accepts an HTTPS base URL without credentials, query, or fragment.
    /// </summary>
    static bool TryParse(string Text, out Uri Address)
    {
        if (Uri.TryCreate(Text?.Trim(), UriKind.Absolute, out Uri Candidate)
            && Candidate.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(Candidate.Host)
            && string.IsNullOrEmpty(Candidate.UserInfo) && string.IsNullOrEmpty(Candidate.Query)
            && string.IsNullOrEmpty(Candidate.Fragment))
        {
            Address = new Uri(Candidate.AbsoluteUri.TrimEnd('/') + "/");
            return true;
        }

        Address = null;
        return false;
    }
}
