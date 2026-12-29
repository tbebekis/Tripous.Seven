namespace MiniCrm.RemApp;

/// <summary>
/// Coordinates startup for the remote desktop client.
/// </summary>
static internal class AppHost
{

    // ● private fields
    static HttpClient fHttp;
    static DesktopSessionRegistry fRegistryFinder;
    static AppFormPagerHandler fContentHandler;
    static readonly HashSet<string> fOpeningForms = new(StringComparer.OrdinalIgnoreCase);
    static string fTheme;
    static bool fSavingTheme;
    static DefList<CommandDef> fCommandDefs;

    static bool fSignedIn;
    static bool fSigningOut;

    // ● private
    static readonly RemoteConnectionSettings ConnectionSettings = new("https://localhost:7443/");

    /// <summary>
    /// Connects to the selected API and loads its startup state.
    /// </summary>
    static async Task<StartupInfo> ConnectAsync(StartupMainWindow Owner, Uri Address, CancellationToken Cancellation)
    {
        Owner.SetStatus("Waiting to connect to the Mini CRM API…");
        fHttp?.Dispose();
        fHttp = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = Address };
        Api = new WebApiClient(fHttp, Statement => LogBox.AppendLine(Statement));
        using (CancellationTokenSource Attempt = CancellationTokenSource.CreateLinkedTokenSource(Cancellation))
        {
            Attempt.CancelAfter(TimeSpan.FromSeconds(10));
            await Api.WaitUntilReadyAsync(TimeSpan.FromSeconds(10), Attempt.Token);
            StartupInfo Info = await Api.GetStartupInfo(false, Attempt.Token);
            Owner.SetStatus("Connected to the Mini CRM API.");
            return Info;
        }
    }

    /// <summary>
    /// Signs in or returns a different address selected before login.
    /// </summary>
    static async Task<Uri> SignInAsync(IClassicDesktopStyleApplicationLifetime Desktop, StartupMainWindow Owner,
        CancellationToken Cancellation, Uri SelectedAddress)
    {
        (Uri ApiAddress, StartupInfo Info) = await ConnectionSettings.ConnectAsync(Owner,
            Address => ConnectAsync(Owner, Address, Cancellation), SelectedAddress, Cancellation);
        if (Info == null || Cancellation.IsCancellationRequested)
        {
            Owner.Close();
            return null;
        }

        while (Info.Step == StartupStep.RequiresConnectionSetup && Info.CanSetUpDatabase && ApiAddress.IsLoopback)
        {
            if (!await ConfirmDatabaseSetup(Owner, Info, Cancellation))
            {
                Owner.Close();
                return null;
            }

            try
            {
                Info = await Api.GetStartupInfo(false, Cancellation);
            }
            catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
            {
                return null;
            }
            catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
            {
                await MessageBox.Error("Could not load startup information from the Mini CRM API.", Owner);
                Owner.Close();
                return null;
            }
        }

        LoginBoxData Login = new() { CanChangeServer = true };
        bool SignedIn = false;
        if (Info.Step == StartupStep.RequiresFirstRun && Info.CanCreateFirstAccount && ApiAddress.IsLoopback)
        {
            Owner.SetStatus("First-run setup is required.");
            FirstRunBoxData FirstRun = await FirstRunDialog.ShowModal(Owner);
            if (!FirstRun.Result)
            {
                Owner.Close();
                return null;
            }

            try
            {
                SignedIn = await Api.CreateFirstAccountAsync(FirstRun.UserName, FirstRun.FullName, FirstRun.Password,
                    Cancellation);
                Login.UserName = FirstRun.UserName.Trim();
                if (!SignedIn)
                {
                    Info = await Api.GetStartupInfo(false, Cancellation);
                }
            }
            catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
            {
                return null;
            }
            catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
            {
                await MessageBox.Error("Could not complete first-run setup on the Mini CRM API.", Owner);
                Owner.Close();
                return null;
            }
            finally
            {
                FirstRun.Password = null;
            }
        }

        if (!SignedIn && Info.Step != StartupStep.RequiresLogin)
        {
            await MessageBox.Error("Complete first-run setup on the Mini CRM API host.", Owner);
            Owner.Close();
            return null;
        }

        if (!SignedIn)
        {
            Login.SupportedCultures = Info.SupportedCultures;
            Login.CultureCode = ReadLastLoginCulture(Info.SupportedCultures);
            SignedIn = await TryDevelopmentSignInAsync(ApiAddress, Login, Cancellation);
        }
        while (SignedIn || !Cancellation.IsCancellationRequested)
        {
            if (!SignedIn)
            {
                Login = await LoginDialog.ShowModal(Login, Owner);
                if (Login.ChangeServerRequested)
                {
                    Uri Address = await ConnectionSettings.PromptAsync(Owner, ApiAddress);
                    if (Address != null)
                    {
                        return Address;
                    }
                    continue;
                }

                if (!Login.Result)
                {
                    Owner.Close();
                    return null;
                }

                try
                {
                    SignedIn = await Api.SignInAsync(Login.UserName, Login.Password, Cancellation, Login.CultureCode);
                    if (SignedIn)
                    {
                        SaveLastLoginCulture(Login.CultureCode);
                    }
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
            }

            if (SignedIn)
            {
                try
                {
                    Cancellation.ThrowIfCancellationRequested();
                    string UserLevel;
                    Info = await Api.GetStartupInfo(true, Cancellation);
                    if (Info.Step != StartupStep.Ready)
                    {
                        throw new InvalidOperationException("The API did not accept the signed-in session.");
                    }

                    string Settings = await LoadSettingsJsonAsync(Cancellation);
                    ApplyStartupSettings(Settings);
                    (Login.CultureCode, UserLevel) = await LoadStringResourcesAsync(Cancellation);
                    await LoadRegistryAsync(Cancellation);

                    ConnectionSettings.Remember(ApiAddress);
                    MainWindow Main = new()
                    {
                        Title = $"Mini CRM — {Login.UserName}",
                    };
                    Main.UpdateSessionStatus(Sys.GetAssemblyReleaseVersion(typeof(AppHost).Assembly),
                        ApiAddress.GetLeftPart(UriPartial.Authority), Login.UserName, UserLevel, Login.CultureCode);
                    RegisterCommands(Main, Login.UserName, UserLevel);
                    Main.Closing += MainWindowClosing;
                    Desktop.MainWindow = Main;
                    Ui.MainWindow = Main;
                    Main.Show();
                    fSignedIn = true;
                }
                catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
                {
                    await SignOutAfterStartupFailureAsync(Api);
                    return null;
                }
                catch (Exception Error)
                {
                    await SignOutAfterStartupFailureAsync(Api);
                    await MessageBox.Error(Error, Owner);
                }

                Owner.Close();
                return null;
            }
        }
        return null;
    }

    /// <summary>
    /// Attempts to revoke the session without hiding the startup failure.
    /// </summary>
    static async Task SignOutAfterStartupFailureAsync(WebApiClient Api)
    {
        try
        {
            using (CancellationTokenSource Timeout = new(TimeSpan.FromSeconds(3)))
            {
                await Api.SignOutAsync(Timeout.Token);
            }
        }
        catch (Exception Error)
        {
            Sys.LogError(Error);
        }
    }

    /// <summary>
    /// Collects database settings and sends them to the host for preparation.
    /// </summary>
    static async Task<bool> ConfirmDatabaseSetup(StartupMainWindow Owner, StartupInfo Info, CancellationToken Cancellation)
    {
        Owner.SetStatus("Database setup is required.");
        DbConnectionInfo Connection = null;
        if (Info.DefaultDatabasePath != null)
        {
            Connection = new()
            {
                Name = DbConfig.DefaultConnectionName,
                DbServerType = DbServerType.Sqlite,
                ConnectionString = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
                {
                    DataSource = Info.DefaultDatabasePath,
                    ForeignKeys = true,
                }.ConnectionString,
            };
            if (!await DbConnectionEditDialog.ShowModal(Connection, Owner, AllowConnectionTest: false))
            {
                return false;
            }
        }
        else if (!await MessageBox.YesNo("Do you want to set up the configured database?", Owner))
        {
            return false;
        }

        try
        {
            Owner.SetStatus("Preparing the demo database and schemas.");
            await Api.SetUpDatabase(Connection, Cancellation);
        }
        catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException)
        {
            await MessageBox.Error("Could not prepare the Mini CRM database on the API host.", Owner);
        }

        return true;
    }

    /// <summary>
    /// Reads the last selected login culture if the API still offers it.
    /// </summary>
    static string ReadLastLoginCulture(string[] SupportedCultures)
    {
        try
        {
            string SavedCulture = File.ReadAllText(Sys.GetAppFilePath("LoginCulture.txt")).Trim();
            return SupportedCultures.FirstOrDefault(Culture => Culture.IsSameText(SavedCulture));
        }
        catch (Exception Error) when (Error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// Remembers the culture selected during a successful manual sign-in.
    /// </summary>
    static void SaveLastLoginCulture(string Culture)
    {
        try
        {
            Directory.CreateDirectory(SysConfig.AppFolderPath);
            File.WriteAllText(Sys.GetAppFilePath("LoginCulture.txt"), Culture);
        }
        catch (Exception Error) when (Error is IOException or UnauthorizedAccessException)
        {
            Sys.LogWarn("Could not save the selected login language.");
        }
    }

    /// <summary>
    /// Uses the local development credentials for the normal HTTPS sign-in.
    /// </summary>
    static Task<bool> TryDevelopmentSignInAsync(Uri ApiAddress, LoginBoxData Login, CancellationToken Cancellation)
    {
#if DEBUG
        if (ApiAddress.IsLoopback && Environment.GetEnvironmentVariable("MINICRM_RIDER_SIGN_IN") == "true")
        {
            return SignInWithDevelopmentCredentialsAsync(Login, Cancellation);
        }
#endif
        return Task.FromResult(false);
    }
#if DEBUG
    /// <summary>
    /// Reads the API's development account settings from the current user's secrets file.
    /// </summary>
    static async Task<bool> SignInWithDevelopmentCredentialsAsync(LoginBoxData Login, CancellationToken Cancellation)
    {
        string Root = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft", "UserSecrets")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".microsoft", "usersecrets");
        string FileName = Path.Combine(Root, "Tripous.Seven.MiniCrm.WebApi", "secrets.json");
        try
        {
            JsonNode Secrets = JsonNode.Parse(await File.ReadAllTextAsync(FileName, Cancellation));
            JsonNode Bootstrap = Secrets?["MiniCrm"]?["Bootstrap"];
            string UserName = (Secrets?["MiniCrm:Bootstrap:UserName"] ?? Bootstrap?["UserName"])?.GetValue<string>();
            string Password = (Secrets?["MiniCrm:Bootstrap:Password"] ?? Bootstrap?["Password"])?.GetValue<string>();
            if (!string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrEmpty(Password))
            {
                Login.UserName = UserName;
                if (await Api.SignInAsync(UserName, Password, Cancellation))
                {
                    return true;
                }
            }
        }
        catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception Error) when (Error is IOException or UnauthorizedAccessException or HttpRequestException
            or OperationCanceledException or JsonException or InvalidOperationException)
        {
            Login.Message = "Automatic sign-in was unavailable. Please enter your credentials.";
        }
        return false;
    }
#endif

    /// <summary>
    /// Loads the API's form definitions and configures the local FactBox renderer.
    /// </summary>
    static async Task LoadRegistryAsync(CancellationToken Cancellation)
    {
        RemoteRequest Request = new()
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = "App.GetDesktopRegistry",
            ClientType = RemoteClientType.Desktop,
        };
        JsonObject Response = await Api.ExecuteAsync(Request, Cancellation);
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "Could not load the desktop registry.");
        }

        string Text = Response["Registry"]?.ToJsonString()
            ?? throw new InvalidOperationException("The API returned no desktop registry.");
        TypeStore.RegisterLoadedAssemblies();
        fRegistryFinder = DesktopSessionRegistry.LoadJson(Text);
        string CommandsText = Response["Commands"]?.ToJsonString()
            ?? throw new InvalidOperationException("The API returned no desktop commands.");
        fCommandDefs = new DefList<CommandDef>();
        foreach (CommandDef Definition in Json.Deserialize<CommandDef[]>(CommandsText))
        {
            fCommandDefs.Add(Definition);
        }
        FormDef Users = fRegistryFinder.FindForm("SysAppUsers");
        if (Users != null)
        {
            Users.ClassName = typeof(RemoteAppUsersForm).FullName;
        }
        ItemFactBoxDef Structure = fRegistryFinder.FindModule("Customer")?.FactBoxes.Find("Structure");
        if (Structure != null)
        {
            Structure.DesktopControlClassName = typeof(ItemStructureFactBoxControl).FullName;
        }
    }

    /// <summary>
    /// Registers navigation and toolbar commands for the signed-in window.
    /// </summary>
    static void RegisterCommands(MainWindow Main, string UserName, string Level)
    {
        UserLevel CurrentLevel = UserLevels.Parse(Level);
        RemAppCommandRegistry Commands = new(CurrentLevel);
        Commands.RegisterLocal(fCommandDefs.Get("ShowAppFolder"), Main.ShowAppFolder);
        Commands.RegisterLocal(fCommandDefs.Get("ApplicationSettings"), _ => ShowApplicationSettingsAsync(Main));
        Commands.RegisterLocal(fCommandDefs.Get("ChangePassword"), _ => ChangePasswordAsync(Main, UserName));
        Commands.RegisterLocal(fCommandDefs.Get("ToggleLog"), Main.ToggleLog);
        Commands.RegisterLocal(fCommandDefs.Get("ClearLog"), LogBox.Clear);
        Commands.RegisterLocal(fCommandDefs.Get("ToggleCommands"), Main.ToggleLeftSidebar);
        Commands.RegisterLocal(fCommandDefs.Get("Logout"), Main.Close);
        if (fCommandDefs.Find("StringResources") is CommandDef Resources)
        {
            Commands.RegisterLocal(Resources, () => OpenTranslations(Main));
        }
        if (fCommandDefs.Find("ConnectionInfo") is CommandDef ConnectionInfo)
        {
            Commands.RegisterLocal(ConnectionInfo, _ => ShowConnectionInfoAsync(Main));
        }
        if (fCommandDefs.Find("LogSql") is CommandDef LogSql)
        {
            Commands.RegisterLocal(LogSql, _ => ToggleServerSqlLogAsync(Main));
        }

        List<CommandDef> Definitions = [.. fCommandDefs];
        CommandDef About = new()
        {
            Name = "About", TitleKey = "About", Group = "General", ImageFileName = "emotion_question.png",
            PlaceIn = CommandPlace.ToolBar, IsAsync = true
        };
        Commands.RegisterLocal(About, _ => TripousAboutDialog.ShowAsync(Main, "Mini CRM Remote", "Manage customers, contacts and activities."));
        Definitions.Insert(Definitions.FindIndex(Definition => Definition.Name == "Logout"), About);
        foreach (FormDef Form in fRegistryFinder.Forms)
        {
            CommandDef Definition = Commands.RegisterForm(Form, "book_open.png", _ => OpenFormAsync(Form.Name, Main));
            Definition.Group = string.IsNullOrWhiteSpace(Form.Group) ? "CRM" : Form.Group;
            Definitions.Add(Definition);
        }

        CommandDef[] Available = Definitions.Where(Definition => Commands.CanExecute(Definition.Name)).ToArray();
        CommandDef[] SidebarGroups = Available.Where(Definition => Definition.PlaceIn.HasFlag(CommandPlace.TreeView))
            .GroupBy(Definition => Definition.Group, StringComparer.OrdinalIgnoreCase)
            .OrderBy(Group => Group.Key.IsSameText("CRM"))
            .Select(Group => Commands.CreateGroup(Group.Key, Group.ToArray()))
            .ToArray();
        CommandDef[] ToolbarCommands = Available.Where(Definition => Definition.PlaceIn.HasFlag(CommandPlace.ToolBar)).ToArray();
        Main.ConfigureUi(ToolbarCommands, Commands.CanExecute, Commands.ExecuteAsync, InitializeThemeSelector,
            (Sidebar, Content) =>
            {
                fContentHandler = Content;
                Sidebar.ShowAppForm(CommandTreeViewForm.CreateFormContext(SidebarGroups, Commands.CanExecute, Commands.ExecuteAsync));
            });
    }

    /// <summary>
    /// Displays read-only metadata for the database connection used by the API.
    /// </summary>
    static async Task ShowConnectionInfoAsync(MainWindow Main)
    {
        try
        {
            RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "App.ConnectionInfo" };
            JsonObject Response = await Api.ExecuteAsync(Request);
            CheckOperationResponse(Response, "Could not read the API connection information.");
            string Name = Response["Name"].GetValue<string>();
            DbServerType Provider = Enum.Parse<DbServerType>(Response["Provider"].GetValue<string>());
            int CommandTimeout = Response["CommandTimeout"].GetValue<int>();
            await DbConnectionEditDialog.ShowInfo(Name, Provider, CommandTimeout, Main);
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Main);
        }
    }

    /// <summary>
    /// Toggles statement logging on the API and displays the actual server state.
    /// </summary>
    static async Task ToggleServerSqlLogAsync(MainWindow Main)
    {
        try
        {
            RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "App.ToggleLogSql" };
            JsonObject Response = await Api.ExecuteAsync(Request);
            CheckOperationResponse(Response, "Could not change API SQL logging.");
            Api.IncludeSqlLog = Response["Enabled"].GetValue<bool>();
            string State = Api.IncludeSqlLog ? "ON" : "OFF";
            LogBox.AppendLine($"API SQL statement logging is now: {State}.");
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Main);
        }
    }

    /// <summary>
    /// Downloads all effective string resources for the current session.
    /// </summary>
    static async Task<(string CultureCode, string UserLevel)> LoadStringResourcesAsync(CancellationToken Cancellation = default)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "App.GetStringResources" };
        JsonObject Response = await Api.ExecuteAsync(Request, Cancellation);
        CheckOperationResponse(Response, "Could not load the string resources.");
        Dictionary<string, string> Resources = Json.Deserialize<Dictionary<string, string>>(Response["StringResources"].ToJsonString());
        string CultureCode = Response["CultureCode"]?.GetValue<string>();
        string UserLevel = Response["UserLevel"]?.GetValue<string>();
        Texts.Current = new SessionLocalizer(Resources);
        return (CultureCode, UserLevel);
    }

    /// <summary>
    /// Keeps a committed change successful if reloading the session dictionary fails.
    /// </summary>
    static async Task RefreshAfterTranslationChangeAsync()
    {
        try
        {
            await LoadStringResourcesAsync();
        }
        catch (Exception Error)
        {
            Sys.LogError(Error);
            // Let the grid accept the change and the editor close before showing the warning.
            Window Owner = Ui.MainWindow;
            Ui.Post(async () =>
            {
                if (Owner?.IsVisible == true)
                {
                    await MessageBox.Info("The translation change was saved, but the session could not reload the translations. Sign in again to refresh them.", Owner);
                }
            });
        }
    }

    /// <summary>
    /// Opens the shared translations form with server operations as its data source.
    /// </summary>
    static void OpenTranslations(MainWindow Main)
    {
        ResourceTranslationSource Source = new(LoadTranslationsAsync, SaveTranslationAsync, DeleteTranslationsAsync);
        FormContext Context = FormContext.Create(typeof(ResourceTranslationsForm), FormDisplayMode.TabItem, Caller: Main, Tag: Source);
        Context.Title = Texts.L("String Resources");
        fContentHandler.ShowAppForm(Context);
    }

    /// <summary>
    /// Reconstructs the translations grid and restores language-column metadata.
    /// </summary>
    static async Task<DataTable> LoadTranslationsAsync()
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "App.ResourceTranslations.Load" };
        JsonObject Response = await Api.ExecuteAsync(Request);
        CheckOperationResponse(Response, "Could not load translations.");
        JsonDataTable Packet = Json.Deserialize<JsonDataTable>(Response["Table"].ToJsonString());
        DataTable tblTranslations = new("ResourceTranslations");
        DataModuleRemClient.BuildPacketColumns(tblTranslations, Packet);
        Packet.RowsTo(tblTranslations);
        foreach (JsonDataColumn Definition in Packet.Columns)
        {
            tblTranslations.Columns[Definition.Name].Caption = Definition.Title;
        }
        tblTranslations.Columns["ResKey"].ReadOnly = true;
        foreach (JsonNode Language in Response["Languages"].AsArray())
        {
            DataColumn Column = tblTranslations.Columns[Language["ColumnName"].GetValue<string>()];
            Column.ExtendedProperties["LanguageId"] = Language["LanguageId"].GetValue<string>();
            Column.ReadOnly = Language["ReadOnly"].GetValue<bool>();
        }
        tblTranslations.AcceptChanges();
        return tblTranslations;
    }

    /// <summary>
    /// Saves the selected language value and refreshes the session dictionary.
    /// </summary>
    static async Task SaveTranslationAsync(string LanguageId, string Key, string Value)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "App.ResourceTranslations.Save" };
        Request["LanguageId"] = LanguageId;
        Request["ResKey"] = Key;
        Request["ResValue"] = Value;
        CheckOperationResponse(await Api.ExecuteAsync(Request), "Could not save the translation.");
        await RefreshAfterTranslationChangeAsync();
    }

    /// <summary>
    /// Deletes the selected resource key and refreshes the session dictionary.
    /// </summary>
    static async Task DeleteTranslationsAsync(string Key)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "App.ResourceTranslations.Delete" };
        Request["ResKey"] = Key;
        CheckOperationResponse(await Api.ExecuteAsync(Request), "Could not delete the translations.");
        await RefreshAfterTranslationChangeAsync();
    }

    /// <summary>
    /// Reports an unsuccessful operation.
    /// </summary>
    static void CheckOperationResponse(JsonObject Response, string Fallback)
    {
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? Fallback);
        }
    }

    /// <summary>
    /// Opens the shared password dialog and submits the change for the current API session.
    /// </summary>
    static async Task ChangePasswordAsync(MainWindow Main, string UserName)
    {
        ChangePasswordDialog Dialog = await ChangePasswordDialog.ShowModal(UserName, Main);
        if (!Dialog.Result)
        {
            return;
        }

        JsonObject Response;
        try
        {
            RemoteRequest Request = new()
            {
                Id = Guid.NewGuid().ToString(),
                OperationName = "AppUser.ChangePassword",
                ClientType = RemoteClientType.Desktop,
            };
            Request["CurrentPassword"] = Dialog.CurrentPassword;
            Request["NewPassword"] = Dialog.NewPassword;
            Response = await Api.ExecuteAsync(Request);
        }
        catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException)
        {
            await MessageBox.Error("Could not change the password through the Mini CRM API.", Main);
            return;
        }

        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            await MessageBox.Error(Response["ErrorText"]?.GetValue<string>() ?? "The password change failed.", Main);
            return;
        }

        await MessageBox.Info("Password changed.", Main);
    }

    /// <summary>
    /// Initializes the theme selector for the remote desktop session.
    /// </summary>
    static void InitializeThemeSelector(ComboBox Selector)
    {
        Ui.SupportedThemes = Ui.StandardThemes;
        Selector.ItemsSource = Ui.SupportedThemes;
        Selector.SelectedItem = fTheme;
        Selector.SelectionChanged += async (Sender, Args) =>
        {
            if (fSavingTheme || Selector.SelectedItem is not string Theme || Theme == fTheme)
            {
                return;
            }

            fSavingTheme = true;
            Selector.IsEnabled = false;
            try
            {
                ConfigDialogChanges Changes = new(ConfigScope.User, new() { [Ui.STheme] = Theme });
                await SaveSettingsJsonAsync(Json.Serialize(Changes));
                fTheme = Theme;
                Ui.ApplyTheme(Theme);
            }
            catch (Exception Error)
            {
                Selector.SelectedItem = fTheme;
                await MessageBox.Error(Error, Selector);
            }
            finally
            {
                Selector.IsEnabled = true;
                fSavingTheme = false;
            }
        };
    }

    /// <summary>
    /// Loads the common dialog and refreshes the effective preferences after saving.
    /// </summary>
    static async Task ShowApplicationSettingsAsync(MainWindow Main)
    {
        string Text = await LoadSettingsJsonAsync();
        bool Saved = false;
        await ConfigDialog.ShowJsonModal(Text, async Changes =>
        {
            await SaveSettingsJsonAsync(Changes);
            Saved = true;
        }, Main, Dialog => ConnectionSettings.EditAsync(Dialog, fHttp.BaseAddress));
        if (!Saved)
        {
            return;
        }

        try
        {
            ApplyStartupSettings(await LoadSettingsJsonAsync());
            Main.SetThemeSelection(fTheme);
        }
        catch (Exception Error)
        {
            Sys.LogError(Error);
            await MessageBox.Info("Settings were saved, but could not be refreshed. Sign in again to reload them.", Main);
        }
    }

    /// <summary>
    /// Applies the effective preferences for the authenticated user.
    /// </summary>
    static void ApplyStartupSettings(string Text)
    {
        ConfigDialogPacket Packet = Json.Deserialize<ConfigDialogPacket>(Text);
        ConfigDialogEntry[] Settings = Packet.Scopes[ConfigScope.User];
        string Theme = Settings.First(Entry => Entry.Definition.Name == Ui.STheme).Value;
        fTheme = Ui.StandardThemes.FirstOrDefault(Item => Item.IsSameText(Theme)) ?? Ui.SDarkTheme;
        Ui.SupportedThemes = Ui.StandardThemes;
        Ui.ApplyTheme(fTheme);
    }

    /// <summary>
    /// Requests the settings packet using the current API session.
    /// </summary>
    static async Task<string> LoadSettingsJsonAsync(CancellationToken Cancellation = default)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "Settings.Load" };
        JsonObject Response = await Api.ExecuteAsync(Request, Cancellation);
        CheckSettingsResponse(Response);
        return Response["Settings"]?.ToJsonString() ?? throw new InvalidOperationException("The API returned no settings.");
    }

    /// <summary>
    /// Sends the edited settings to the API.
    /// </summary>
    static async Task SaveSettingsJsonAsync(string Text)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "Settings.Save" };
        Request["Changes"] = JsonNode.Parse(Text);
        JsonObject Response = await Api.ExecuteAsync(Request);
        CheckSettingsResponse(Response);
    }

    /// <summary>
    /// Reports errors returned by the settings operations.
    /// </summary>
    static void CheckSettingsResponse(JsonObject Response)
    {
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "The settings operation failed.");
        }
    }

    /// <summary>
    /// Opens a registered form or selects its existing tab.
    /// </summary>
    static async Task OpenFormAsync(string FormName, MainWindow Main)
    {
        AppForm Existing = fContentHandler.FindAppForm(FormName);
        if (Existing != null)
        {
            Existing.SetAsSelectedForm();
            return;
        }

        if (!fOpeningForms.Add(FormName))
        {
            return;
        }

        try
        {
            IDataModule Source = await CreateDataSourceAsync(FormName);
            DataFormContext Context = DataFormContext.CreateWithDataSource(FormName, Source, Main, fRegistryFinder);
            Context.ReferenceDataSourceFactory = CreateDataSourceAsync;
            if (Main.IsVisible && Main.IsEnabled)
            {
                fContentHandler.ShowDataForm(Context);
            }
        }
        catch (Exception Error)
        {
            if (Main.IsVisible && Main.IsEnabled)
            {
                await MessageBox.Error(Error, Main);
            }
        }
        finally
        {
            fOpeningForms.Remove(FormName);
        }
    }

    /// <summary>
    /// Creates a working data source for a registered remote desktop form.
    /// </summary>
    static async Task<IDataModule> CreateDataSourceAsync(string FormName)
    {
        FormDef Form = fRegistryFinder.FindForm(FormName)
            ?? throw new KeyNotFoundException($"Form '{FormName}' was not found.");
        ModuleDef Definition = fRegistryFinder.FindModule(Form.Module)
            ?? throw new KeyNotFoundException($"Module '{Form.Module}' was not found.");
        DataModuleRemClient Client = new(Api, Definition.Name, fRegistryFinder);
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
        // Let Avalonia finish cancelling this close before closing the window again.
        await Task.Yield();
        try
        {
            if (fContentHandler != null && !await fContentHandler.ConfirmDiscardChangesAsync("Close Mini CRM Remote and discard unsaved changes?"))
            {
                return;
            }

            Owner.IsEnabled = false;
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
            }
        }
        finally
        {
            fSigningOut = false;
        }
        fSignedIn = false;
        Owner.Close();
    }

    // ● static public
    /// <summary>
    /// Creates the main window for the Avalonia desktop lifetime.
    /// </summary>
    static public void Start(IClassicDesktopStyleApplicationLifetime Desktop)
    {
        StartupMainWindow Owner = new();
        Desktop.MainWindow = Owner;
        Ui.MainWindow = Owner;
        DesktopExceptionHandler.Initialize();
        Owner.Opened += async (Sender, Args) =>
        {
            using (CancellationTokenSource Startup = new())
            {
                void CancelStartup(object Sender, EventArgs Args)
                {
                    Startup.Cancel();
                }

                Owner.Closed += CancelStartup;
                try
                {
                    Uri Address = null;
                    do
                    {
                        Address = await SignInAsync(Desktop, Owner, Startup.Token, Address);
                    }
                    while (Address != null && !Startup.IsCancellationRequested);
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
    static public WebApiClient Api { get; private set; }
}
