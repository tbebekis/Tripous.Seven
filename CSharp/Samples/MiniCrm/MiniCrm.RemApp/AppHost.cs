namespace MiniCrm.RemApp;

/// <summary>
/// Coordinates startup for the remote desktop client.
/// </summary>
static internal class AppHost
{
    // ● private fields
    static HttpClient fHttp;
    static bool fSignedIn;
    static bool fSigningOut;

    // ● private
    /// <summary>
    /// Prompts for credentials and signs in to the configured HTTPS endpoint.
    /// </summary>
    static async Task SignInAsync(Window Owner, CancellationToken Cancellation)
    {
        string Address = Environment.GetEnvironmentVariable("MINICRM_API_URL") ?? "https://localhost:7443/";
        if (!Uri.TryCreate(Address, UriKind.Absolute, out Uri ApiAddress) || ApiAddress.Scheme != Uri.UriSchemeHttps)
        {
            await MessageBox.Error("Configure an HTTPS API address in MINICRM_API_URL.", Owner);
            Owner.Close();
            return;
        }

        fHttp = new HttpClient { BaseAddress = new Uri(ApiAddress.AbsoluteUri.TrimEnd('/') + "/") };
        Api = new MiniCrmApiClient(fHttp);
        Owner.Title = "Mini CRM — Waiting for API";
        try
        {
            await Api.WaitUntilReadyAsync(TimeSpan.FromMinutes(1), Cancellation);
        }
        catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception Error) when (Error is HttpRequestException or TimeoutException)
        {
            if (!Cancellation.IsCancellationRequested)
            {
                await MessageBox.Error(Error.Message, Owner);
                Owner.Close();
            }

            return;
        }

        if (Cancellation.IsCancellationRequested)
        {
            return;
        }

        Owner.Title = "Mini CRM";
        LoginBoxData Login = new();
        while (true)
        {
            Login = await LoginDialog.ShowModal(Login, Owner);
            if (!Login.Result)
            {
                Owner.Close();
                return;
            }

            bool SignedIn = false;
            try
            {
                SignedIn = await Api.SignInAsync(Login.UserName, Login.Password, Cancellation);
                Login.Message = "Invalid user name or password.";
            }
            catch (Exception Error) when (Error is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException)
            {
                Login.Message = "Could not sign in to the Mini CRM API.";
            }
            finally
            {
                Login.Password = string.Empty;
            }

            if (Cancellation.IsCancellationRequested)
            {
                return;
            }

            if (SignedIn)
            {
                fSignedIn = true;
                Owner.Title = $"Mini CRM — {Login.UserName}";
                await OpenCustomerFormAsync(Owner);
                return;
            }
        }
    }

    /// <summary>
    /// Opens the shared Customer form with data supplied by the remote API.
    /// </summary>
    static async Task OpenCustomerFormAsync(Window Owner)
    {
        TypeStore.RegisterLoadedAssemblies();
        Registry.RegisterRemoteCustomer();
        DesktopRegistry.AddForm("Customer", TitleKey: "Customers", Module: "Customer", Group: "CRM");
        DataRegistry.Modules.Get("Customer").FactBoxes.Get("Structure").DesktopControlClassName = typeof(ItemStructureFactBoxControl).FullName;
        DesktopRegistry.AddForm("Contact", TitleKey: "Contacts", Module: "Contact", Group: "CRM");
        DesktopRegistry.AddForm("ActivityType", TitleKey: "Activity Types", Module: "ActivityType", Group: "Setup");
        DesktopRegistry.Forms.UpdateReferences();

        IDataModule Source = await CreateDataSourceAsync("Customer");
        DataFormContext Context = DataFormContext.CreateWithDataSource("Customer", Source, Owner);
        Context.ReferenceDataSourceFactory = CreateDataSourceAsync;

        TabControl Tabs = (TabControl)Owner.Content;
        AppFormPagerHandler Forms = new(Tabs);
        Forms.ShowDataForm(Context);
    }

    /// <summary>
    /// Creates a working data source for a registered remote desktop form.
    /// </summary>
    static async Task<IDataModule> CreateDataSourceAsync(string FormName)
    {
        FormDef Form = DesktopRegistry.Forms.Get(FormName);
        ModuleDef Definition = DataRegistry.Modules.Get(Form.Module);
        DataModuleRemClient Client = new(Api, Definition.Name);
        RemoteFormDataModule Source = new(Client, Definition);
        await Source.LoadLookupsAsync(Definition);
        return Source;
    }

    /// <summary>
    /// Gives the API a bounded opportunity to revoke the session before the main window closes.
    /// </summary>
    static async void MainWindowClosing(object Sender, WindowClosingEventArgs Args)
    {
        if (!fSignedIn || Args.Cancel || Args.CloseReason == WindowCloseReason.OSShutdown)
        {
            return;
        }

        Args.Cancel = true;
        if (fSigningOut)
        {
            return;
        }

        Window Owner = (Window)Sender;
        fSigningOut = true;
        Owner.IsEnabled = false;
        // Let Avalonia finish cancelling this close before closing the window again.
        await Task.Yield();
        using (CancellationTokenSource Timeout = new(TimeSpan.FromSeconds(3)))
        {
            try
            {
                await Api.SignOutAsync(Timeout.Token);
            }
            catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
            {
                Sys.LogWarn("The Mini CRM API did not confirm logout.");
            }
            finally
            {
                fSignedIn = false;
                fSigningOut = false;
                Owner.Close();
            }
        }
    }

    // ● static public
    /// <summary>
    /// Creates the main window for the Avalonia desktop lifetime.
    /// </summary>
    static public void Start(IClassicDesktopStyleApplicationLifetime Desktop)
    {
        Desktop.MainWindow = new Window
        {
            Title = "Mini CRM",
            Content = new TabControl(),
            Width = 1000,
            Height = 700,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        Ui.MainWindow = Desktop.MainWindow;
        DesktopExceptionHandler.Initialize();
        Desktop.MainWindow.Closing += MainWindowClosing;
        Desktop.MainWindow.Opened += async (Sender, Args) =>
        {
            Window Owner = Desktop.MainWindow;
            using (CancellationTokenSource Startup = new())
            {
                void CancelStartup(object Sender, EventArgs Args)
                {
                    Startup.Cancel();
                }

                Owner.Closed += CancelStartup;
                try
                {
                    await SignInAsync(Owner, Startup.Token);
                }
                finally
                {
                    Owner.Closed -= CancelStartup;
                }
            }
        };
        Desktop.Exit += (Sender, Args) =>
        {
            fHttp?.Dispose();
        };
    }

    // ● properties
    /// <summary>
    /// Gets the API client for the desktop session.
    /// </summary>
    static public MiniCrmApiClient Api { get; private set; }
}
