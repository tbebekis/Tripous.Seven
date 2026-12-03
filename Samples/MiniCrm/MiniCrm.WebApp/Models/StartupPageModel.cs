namespace MiniCrm.WebApp;

/// <summary>
/// Supplies the display data for the first page.
/// </summary>
public sealed record StartupPageModel
{
    // ● constructor
    /// <summary>
    /// Initializes a new StartupPageModel instance.
    /// </summary>
    /// <param name="Info">The next startup step for this browser.</param>
    /// <param name="UserName">The submitted user name, when redisplaying the sign-in form.</param>
    /// <param name="Message">The sign-in error, if any.</param>
    public StartupPageModel(StartupInfo Info, string UserName = null, string Message = null)
    {
        this.Info = Info;
        this.UserName = UserName;
        this.Message = Message;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(out StartupInfo Info, out string UserName, out string Message)
    {
        Info = this.Info;
        UserName = this.UserName;
        Message = this.Message;
    }

    // ● properties
    /// <summary>
    /// The next startup step for this browser.
    /// </summary>
    public StartupInfo Info { get; init; }
    /// <summary>
    /// The submitted user name, when redisplaying the sign-in form.
    /// </summary>
    public string UserName { get; init; }
    /// <summary>
    /// The sign-in error, if any.
    /// </summary>
    public string Message { get; init; }
}
