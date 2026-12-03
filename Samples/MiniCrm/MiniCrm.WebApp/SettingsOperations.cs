namespace MiniCrm.WebApp;

/// <summary>
/// Returns the application settings available to the signed-in user.
/// </summary>
[AjaxOperation("Settings.Load")]
public sealed class LoadSettingsOperation : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        RemoteResponse Response = new();
        Response["Settings"] = JsonSerializer.Deserialize<JsonElement>(MiniCrmSettings.LoadJson(Context.UserContext));
        return Task.FromResult(Response);
    }
}

/// <summary>
/// Saves settings in a scope available to the signed-in user.
/// </summary>
[AjaxOperation("Settings.Save")]
public sealed class SaveSettingsOperation : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        if (Request["Changes"] is not JsonElement Changes || Changes.ValueKind != JsonValueKind.Object)
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false, ErrorText = "Settings changes are required." });
        }

        try
        {
            MiniCrmSettings.SaveJson(Changes.GetRawText(), Context.UserContext);
            return Task.FromResult(new RemoteResponse());
        }
        catch (Exception Error) when (Error is UnauthorizedAccessException or ArgumentException or JsonException)
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false, ErrorText = Error.Message });
        }
    }
}
