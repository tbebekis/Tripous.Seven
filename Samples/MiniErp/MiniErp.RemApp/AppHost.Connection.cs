namespace MiniErp.RemApp;

static internal partial class AppHost
{
    static readonly RemoteConnectionSettings ConnectionSettings = new("https://localhost:7543/");
    static HttpClient fHttp;
    static WebApiClient fApi;

    /// <summary>
    /// Opens an HTTPS client for the selected MiniErp API and loads its startup information.
    /// </summary>
    static async Task<StartupInfo> ConnectAsync(StartupMainWindow Owner, Uri Address)
    {
        Owner.SetStatus("Waiting to connect to the Mini ERP Web API…");
        fHttp?.Dispose();
        fHttp = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            BaseAddress = Address,
            Timeout = TimeSpan.FromSeconds(20),
        };
        fApi = new WebApiClient(fHttp, Statement => LogBox.AppendLine(Statement));
        using (CancellationTokenSource Startup = new(TimeSpan.FromSeconds(20)))
        {
            await fApi.WaitUntilReadyAsync(TimeSpan.FromSeconds(20), Startup.Token);
            return await fApi.GetStartupInfo(false, Startup.Token);
        }
    }
}
