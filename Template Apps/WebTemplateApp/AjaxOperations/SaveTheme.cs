namespace WebTemplateApp;

/// <summary>
/// Saves the signed-in user's theme preference.
/// </summary>
[AjaxOperation("App.SaveTheme")]
public sealed class SaveTheme : AjaxOperation
{
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        string Theme = GetStringParam(Request, "Theme");
        if (!AppSettings.Themes.Contains(Theme))
        {
            return Task.FromResult(new RemoteResponse { IsSuccess = false, ErrorText = "Invalid theme." });
        }

        Config.SetValue(AppSettings.Theme, Theme, ConfigScope.User, Context.UserContext);
        return Task.FromResult(new RemoteResponse());
    }
}
