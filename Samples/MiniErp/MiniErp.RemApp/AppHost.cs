using MiniErp.App;

namespace MiniErp.RemApp;

/// <summary>
/// Signs in and opens the remote desktop forms exposed by MiniErp.WebApi.
/// </summary>
static internal partial class AppHost
{
    /// <summary>
    /// Hosts the connection and sign-in dialogs during startup.
    /// </summary>
    static public StartupMainWindow StartupMainWindow { get; } = new();

    /// <summary>
    /// Starts the desktop session over the configured HTTPS connection.
    /// </summary>
    static public async Task Start(IClassicDesktopStyleApplicationLifetime Desktop)
    {
        StartupMainWindow Owner = StartupMainWindow;
        Ui.MainWindow = Owner;
        DesktopExceptionHandler.Initialize();
        Desktop.Exit += (_, _) => fHttp?.Dispose();

        try
        {
            Uri SelectedAddress = null;
            while (Owner.IsVisible)
            {
                Owner.SetStatus("Select the Mini ERP Web API address.");
                (Uri Address, StartupInfo Info) = await ConnectionSettings.ConnectAsync(Owner,
                    Address => ConnectAsync(Owner, Address), SelectedAddress);
                if (Info == null)
                {
                    Owner.Close();
                    return;
                }

                Uri NextAddress = await SignInAsync(Desktop, Owner, Address, Info);
                if (NextAddress == null)
                {
                    return;
                }

                SelectedAddress = NextAddress;
            }
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error.Message, Owner);
            Owner.Close();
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
            await fApi.SetUpDatabase(Connection, Cancellation);
        }
        catch (OperationCanceledException) when (Cancellation.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException)
        {
            await MessageBox.Error("Could not prepare the Mini ERP database on the API host.", Owner);
        }

        return true;
    }

    /// <summary>
    /// Signs in to the selected API or returns a different address selected before login.
    /// </summary>
    static async Task<Uri> SignInAsync(IClassicDesktopStyleApplicationLifetime Desktop, StartupMainWindow Owner,
        Uri Address, StartupInfo Info)
    {
        WebApiClient Api = fApi;
        while (Info.Step == StartupStep.RequiresConnectionSetup && Info.CanSetUpDatabase && Address.IsLoopback)
        {
            if (!await ConfirmDatabaseSetup(Owner, Info, CancellationToken.None))
            {
                Owner.Close();
                return null;
            }
            Info = await Api.GetStartupInfo(false, CancellationToken.None);
        }

        LoginBoxData Login = new() { CanChangeServer = true };
        bool SignedIn = false;
        if (Info.Step == StartupStep.RequiresFirstRun && Info.CanCreateFirstAccount && Address.IsLoopback)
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
                SignedIn = await Api.CreateFirstAccountAsync(FirstRun.UserName, FirstRun.FullName, FirstRun.Password);
                Login.UserName = FirstRun.UserName.Trim();
            }
            finally
            {
                FirstRun.Password = null;
            }
            if (!SignedIn)
            {
                Info = await Api.GetStartupInfo(false, CancellationToken.None);
            }
        }

        if (!SignedIn && Info.Step != StartupStep.RequiresLogin)
        {
            throw new InvalidOperationException("Complete first-account setup on the MiniErp Web API host.");
        }

        Login.SupportedCultures = Info.SupportedCultures ?? ["en-US"];
        if (!SignedIn)
        {
            Owner.SetStatus("Connected to the Mini ERP Web API. Sign in to continue.");
        }
        while (!SignedIn)
        {
            Login = await LoginDialog.ShowModal(Login, Owner);
            if (Login.ChangeServerRequested)
            {
                Uri Selected = await ConnectionSettings.PromptAsync(Owner, Address);
                if (Selected != null)
                {
                    return Selected;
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
                SignedIn = await Api.SignInAsync(Login.UserName, Login.Password, CultureCode: Login.CultureCode);
            }
            finally
            {
                Login.Password = string.Empty;
            }

            if (SignedIn)
            {
                break;
            }
            Login.Message = "Invalid user name or password.";
        }

        try
        {
            Owner.SetStatus("Loading the Mini ERP workspace…");
            ConnectionSettings.Remember(Address);
            await LoadStringResourcesAsync(Api);
            string Theme = ApplyTheme(await LoadSettingsAsync(Api));
            var (Registry, Commands, Level, Culture, Views, OpenDashboard) = await LoadRegistryAsync(Api);
            MainWindow Main = new() { Title = "Mini ERP Remote" };
            Main.UpdateSessionStatus(Sys.GetAssemblyReleaseVersion(typeof(AppHost).Assembly),
                Address.Authority, Login.UserName, Level.ToString(), Culture);
            ConfigureWorkspace(Main, Api, Registry, Commands, Level, Login.UserName, Theme, Address, Views, OpenDashboard);
            Ui.MainWindow = Main;
            Desktop.MainWindow = Main;
            Main.Show();
        }
        catch
        {
            await SignOutAfterStartupFailureAsync(Api);
            throw;
        }

        Owner.Close();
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
    /// Loads the forms and reference definitions allowed for the current session.
    /// </summary>
    static async Task<(DesktopSessionRegistry Registry, CommandDef[] Commands, UserLevel Level, string Culture, SelectViewDef[] Views, bool OpenDashboard)>
        LoadRegistryAsync(WebApiClient Api)
    {
        RemoteRequest Request = new()
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = "App.GetDesktopRegistry",
            ClientType = RemoteClientType.Desktop,
        };
        JsonObject Response = await Api.ExecuteAsync(Request);
        if (Response["IsSuccess"]?.GetValue<bool>() != true || Response["Registry"] == null)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "Could not load the desktop registry.");
        }

        TypeStore.RegisterLoadedAssemblies();
        TypeStore.Register(typeof(MiniErp.Desktop.SelectViewForm));
        TypeStore.Register(typeof(MiniErp.Desktop.AppDashboardForm));
        TypeStore.Register(typeof(RemoteDocumentForm));
        TypeStore.Register(typeof(RemoteDataForm));
        TypeStore.Register(typeof(RemoteProductForm));
        TypeStore.Register(typeof(RemoteAppUsersForm));
        TypeStore.Register(typeof(SysLanguagesForm));
        TypeStore.Register(typeof(ResourceTranslationsForm));
        DesktopSessionRegistry Registry = DesktopSessionRegistry.LoadJson(Response["Registry"].ToJsonString());
        foreach (FormDef Definition in Registry.Forms)
        {
            ModuleDef Module = Registry.FindModule(Definition.Module);
            ItemFactBoxDef Structure = Module.FactBoxes.Find("Structure");
            if (Structure != null)
            {
                // The API omits provider class names. Avalonia renders Structure inside its standard Info tab.
                Structure.ProviderClassName = typeof(DataModuleStructureFactBoxProvider).FullName;
            }

            string TableName = Module.Table.Name;
            bool IsDocument = TableName is "Trade" or "Payment" or "StockTrade" or "StockCount" or "JournalEntry";
            Type FormType = Definition.Module switch
            {
                "Product" => typeof(RemoteProductForm),
                "SysAppUsers" => typeof(RemoteAppUsersForm),
                "SysLang" => typeof(SysLanguagesForm),
                _ when IsDocument => typeof(RemoteDocumentForm),
                _ => typeof(RemoteDataForm),
            };
            Definition.ClassName = FormType.FullName;
        }
        CommandDef[] Commands = Json.Deserialize<CommandDef[]>(Response["Commands"].ToJsonString());
        UserLevel Level = UserLevels.Parse(Response["UserLevel"].GetValue<string>());
        SelectViewDef[] Views = Response["SelectViews"] == null ? [] : Json.Deserialize<SelectViewDef[]>(Response["SelectViews"].ToJsonString());
        return (Registry, Commands, Level, Response["CultureCode"]?.GetValue<string>(), Views,
            Response["OpenDashboard"]?.GetValue<bool>() == true);
    }

    /// <summary>
    /// Binds the shared shell to commands and data supplied by the remote session.
    /// </summary>
    static void ConfigureWorkspace(MainWindow Owner, WebApiClient Api, DesktopSessionRegistry Registry,
        CommandDef[] Definitions, UserLevel Level, string UserName, string Theme, Uri Address, SelectViewDef[] Views, bool OpenDashboard)
    {
        CommandRegistry Commands = new();
        UserContext Session = new(new AppUser { UserLevel = Level, IsActive = true });
        Dictionary<string, CommandDef> Catalog = Definitions.ToDictionary(Definition => Definition.Name);
        AppFormPagerHandler Pager = null;
        HashSet<string> Opening = new(StringComparer.OrdinalIgnoreCase);

        async Task<IDataModule> CreateSourceAsync(string Name)
        {
            FormDef Form = Registry.FindForm(Name) ?? throw new KeyNotFoundException($"Form '{Name}' was not found.");
            ModuleDef Module = Registry.FindModule(Form.Module);
            RemoteFormDataModule Source = new(new DataModuleRemClient(Api, Module.Name, Registry), Module);
            await Source.LoadLookupsAsync(Module);
            return Source;
        }

        async Task OpenFormAsync(FormDef Definition)
        {
            if (Pager.FindAppForm(Definition.Name) is AppForm Existing)
            {
                Existing.SetAsSelectedForm();
                return;
            }
            if (!Opening.Add(Definition.Name))
            {
                return;
            }
            try
            {
                IDataModule Source = await CreateSourceAsync(Definition.Name);
                DataFormContext Context = DataFormContext.CreateWithDataSource(Definition.Name, Source, Owner, Registry);
                Context.UserContext = Session;
                Context.ReferenceDataSourceFactory = CreateSourceAsync;
                Context.Tag = Api;
                if (Owner.IsVisible)
                {
                    Pager.ShowDataForm(Context);
                }
            }
            finally
            {
                Opening.Remove(Definition.Name);
            }
        }

        void SetTheme(string Value)
        {
            Theme = Value;
            Owner.SetThemeSelection(Theme);
        }

        Commands.Register(Catalog["ShowAppFolder"], Owner.ShowAppFolder);
        Commands.Register(Catalog["ApplicationSettings"], _ => ShowSettingsAsync(Owner, Api, SetTheme, Address));
        Commands.Register(Catalog["ChangePassword"], _ => ChangePasswordAsync(Owner, Api, UserName));
        Commands.Register(Catalog["ToggleLog"], Owner.ToggleLog);
        Commands.Register(Catalog["ClearLog"], LogBox.Clear);
        Commands.Register(Catalog["ToggleCommands"], Owner.ToggleLeftSidebar);
        if (Catalog.TryGetValue("LogSql", out CommandDef LogSql))
        {
            Commands.Register(LogSql, _ => ToggleSqlLogAsync(Api));
        }
        Commands.Register(Catalog["Logout"], Owner.Close);
        if (Catalog.TryGetValue("StringResources", out CommandDef Resources))
        {
            Commands.Register(Resources, () => OpenTranslations(Owner, Pager, Api));
        }
        if (Catalog.TryGetValue("ConnectionInfo", out CommandDef ConnectionInfo))
        {
            Commands.Register(ConnectionInfo, _ => ShowConnectionInfoAsync(Owner, Api));
        }

        List<CommandDef> Available = Definitions.Where(Definition => Commands.CanAccess(Definition.Name, Session.CurrentUser)).ToList();
        CommandDef About = Commands.Register("About", "About", "emotion_question.png", CommandPlace.ToolBar,
            _ => TripousAboutDialog.ShowAsync(Owner, "Mini ERP Remote", "Explore sales, purchases, inventory and accounting workflows."));
        About.Group = "General";
        Available.Insert(Available.FindIndex(Definition => Definition.Name == "Logout"), About);
        Func<Task<IReadOnlyList<DataTable>>> LoadDashboard = () => RemoteReadModels.LoadAsync(Api, "Dashboard.Load");
        CommandDef Dashboard = Commands.Register("Dashboard", "Dashboard", "book_open.png", CommandPlace.TreeView,
            () => ShowReadModel("Dashboard", "Dashboard", typeof(MiniErp.Desktop.AppDashboardForm), LoadDashboard));
        Dashboard.Group = "General";
        Available.Add(Dashboard);
        foreach (SelectViewDef View in Views.Where(View => View.CanAccess(Session.CurrentUser)))
        {
            Func<JsonSelectFilters, Task<DataTable>> Load = async Values =>
                (await RemoteReadModels.LoadAsync(Api, "SelectView.Execute", View.Name, Values)).Single();
            CommandDef Command = Commands.Register(View.Name, View.TitleKey, "book_open.png", CommandPlace.TreeView,
                () => ShowReadModel(View.Name, View.Title, typeof(MiniErp.Desktop.SelectViewForm), (View, Load)));
            Command.Group = "Views";
            Available.Add(Command);
        }

        void ShowReadModel(string Name, string Title, Type FormType, object Tag)
        {
            FormContext Form = FormContext.Create(Name, FormType.FullName, FormDisplayMode.TabItem, Owner, Tag);
            Form.Title = Title;
            Form.UserContext = Session;
            Pager.ShowAppForm(Form);
        }

        foreach (FormDef Form in Registry.Forms)
        {
            CommandDef Definition = Form.CreateShowCommand("book_open.png");
            Definition.Group = Form.Group;
            Definition.PlaceIn = CommandPlace.TreeView;
            Definition.IsSync = false;
            Definition.IsAsync = true;
            Commands.Register(Definition, _ => OpenFormAsync(Form));
            Available.Add(Definition);
        }

        CommandDef[] Sidebar = Available.Where(Definition => Definition.PlaceIn.HasFlag(CommandPlace.TreeView))
            .GroupBy(Definition => Definition.Group, StringComparer.OrdinalIgnoreCase)
            .OrderBy(Group => Group.Key.ToUpperInvariant() switch
            {
                "GENERAL" => 0,
                "SYSTEM" => 1,
                "SETUP" => 2,
                _ => 3,
            })
            .ThenBy(Group => Group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(Group => Commands.CreateGroup(Group.Key, Group.Key, CommandPlace.TreeView, Session,
                Group.OrderBy(Definition => Definition.Name == "Logout" ? 0 : 1).ToArray()))
            .ToArray();

        async Task ExecuteAsync(string Name)
        {
            try
            {
                await Commands.ExecuteAsync(Name, Session);
            }
            catch (Exception Error)
            {
                if (Owner.IsVisible)
                {
                    await MessageBox.Error(Error.Message, Owner);
                }
            }
        }

        Owner.ConfigureUi(Available.Where(Definition => Definition.PlaceIn.HasFlag(CommandPlace.ToolBar)),
            Name => Commands.CanExecute(Name, Session), ExecuteAsync, Selector =>
            {
                Selector.ItemsSource = Ui.StandardThemes;
                Selector.SelectedItem = Theme;
                Selector.SelectionChanged += async (_, _) =>
                {
                    if (Selector.SelectedItem is not string Value || Value == Theme)
                    {
                        return;
                    }

                    Selector.IsEnabled = false;
                    try
                    {
                        ConfigDialogChanges Changes = new(ConfigScope.User, new() { [Ui.STheme] = Value });
                        await SaveSettingsAsync(Api, Json.Serialize(Changes));
                        SetTheme(Value);
                    }
                    catch (Exception Error)
                    {
                        Selector.SelectedItem = Theme;
                        await MessageBox.Error(Error.Message, Owner);
                    }
                    finally
                    {
                        Selector.IsEnabled = true;
                    }
                };
            }, (SideBar, Content) =>
            {
                Pager = Content;
                SideBar.ShowAppForm(CommandTreeViewForm.CreateFormContext(Sidebar,
                    Name => Commands.CanExecute(Name, Session), ExecuteAsync));
                if (OpenDashboard)
                {
                    Avalonia.Threading.Dispatcher.UIThread.Post(async () => await ExecuteAsync("Dashboard"));
                }
            });

        bool Closing = false;
        bool SignedOut = false;
        Owner.Closing += async (_, Args) =>
        {
            if (Args.Cancel || SignedOut || Args.CloseReason == WindowCloseReason.OSShutdown)
            {
                return;
            }

            Args.Cancel = true;
            if (Closing)
            {
                return;
            }
            Closing = true;
            await Task.Yield();
            try
            {
                if (Pager?.Pager.Items.OfType<TabItem>().Any(Tab =>
                    Tab.Tag is DataForm Form && Form.DataFormContext.DataSource.HasChanges()) == true &&
                    !await MessageBox.YesNo("Close MiniErp Remote and discard unsaved changes?", Owner))
                {
                    return;
                }

                using (CancellationTokenSource Timeout = new(TimeSpan.FromSeconds(3)))
                {
                    await Api.SignOutAsync(Timeout.Token);
                }
            }
            catch (Exception Error) when (Error is HttpRequestException or OperationCanceledException or InvalidOperationException)
            {
                Sys.LogWarn("The MiniErp API did not confirm logout.");
            }
            finally
            {
                Closing = false;
            }
            SignedOut = true;
            Owner.Close();
        };
    }
}
