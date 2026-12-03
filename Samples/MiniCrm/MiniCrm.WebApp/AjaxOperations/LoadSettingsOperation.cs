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
