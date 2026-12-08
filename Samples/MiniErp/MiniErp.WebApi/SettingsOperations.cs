namespace MiniErp.WebApi;

/// <summary>
/// Returns the editable settings for the authenticated session.
/// </summary>
[RemoteOperation("Settings.Load")]
internal sealed class LoadSettingsOperation : RemoteOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        RemoteResponse Result = new();
        Result["Settings"] = JsonSerializer.Deserialize<JsonElement>(AppSettings.LoadJson(UserContext));
        return Result;
    }
}

/// <summary>
/// Saves settings for the authenticated session.
/// </summary>
[RemoteOperation("Settings.Save")]
internal sealed class SaveSettingsOperation : RemoteOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        if (Request["Changes"] is not JsonElement Changes || Changes.ValueKind != JsonValueKind.Object)
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = "Settings changes are required." };
        }

        try
        {
            AppSettings.SaveJson(Changes.GetRawText(), UserContext);
            return new RemoteResponse();
        }
        catch (Exception Error) when (Error is UnauthorizedAccessException or ArgumentException or JsonException)
        {
            return new RemoteResponse { IsSuccess = false, ErrorText = Error.Message };
        }
    }
}
