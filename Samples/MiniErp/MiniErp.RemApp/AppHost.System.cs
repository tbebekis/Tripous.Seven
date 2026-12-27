namespace MiniErp.RemApp;

static internal partial class AppHost
{
    /// <summary>
    /// Executes a protected system operation and checks its response.
    /// </summary>
    static async Task<JsonObject> ExecuteSystemAsync(WebApiClient Api, string Operation, Action<RemoteRequest> BuildRequest = null)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = Operation };
        BuildRequest?.Invoke(Request);
        JsonObject Response = await Api.ExecuteAsync(Request);
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "The API operation failed.");
        }
        return Response;
    }

    /// <summary>
    /// Loads the settings allowed for the current account.
    /// </summary>
    static async Task<string> LoadSettingsAsync(WebApiClient Api)
    {
        JsonObject Response = await ExecuteSystemAsync(Api, "Settings.Load");
        return Response["Settings"].ToJsonString();
    }

    /// <summary>
    /// Applies the effective theme from the settings packet.
    /// </summary>
    static string ApplyTheme(string Text)
    {
        ConfigDialogPacket Packet = Json.Deserialize<ConfigDialogPacket>(Text);
        Packet.Scopes.TryGetValue(ConfigScope.User, out ConfigDialogEntry[] Settings);
        string Theme = Settings?.FirstOrDefault(Entry => Entry.Definition.Name == Ui.STheme)?.Value;
        Ui.SupportedThemes = Ui.StandardThemes;
        Theme = Ui.StandardThemes.FirstOrDefault(Item => Item.IsSameText(Theme)) ?? Ui.SDarkTheme;
        Ui.ApplyTheme(Theme);
        return Theme;
    }

    /// <summary>
    /// Opens the shared Application Settings dialog.
    /// </summary>
    static async Task ShowSettingsAsync(Window Owner, WebApiClient Api, Action<string> SelectTheme, Uri Address)
    {
        bool Saved = false;
        await ConfigDialog.ShowJsonModal(await LoadSettingsAsync(Api), async Changes =>
        {
            await SaveSettingsAsync(Api, Changes);
            Saved = true;
        }, Owner, Dialog => ConnectionSettings.EditAsync(Dialog, Address));
        if (!Saved)
        {
            return;
        }

        try
        {
            SelectTheme(ApplyTheme(await LoadSettingsAsync(Api)));
        }
        catch (Exception Error)
        {
            Sys.LogError(Error);
            await MessageBox.Info("Settings were saved, but could not be refreshed. Sign in again to reload them.", Owner);
        }
    }

    /// <summary>
    /// Saves settings changes via the authenticated session.
    /// </summary>
    static Task SaveSettingsAsync(WebApiClient Api, string Changes)
    {
        return ExecuteSystemAsync(Api, "Settings.Save", Request =>
        {
            Request["Changes"] = JsonSerializer.Deserialize<JsonElement>(Changes);
        });
    }

    /// <summary>
    /// Toggles server SQL diagnostics and reflects the resulting state in the shell.
    /// </summary>
    static async Task ToggleSqlLogAsync(WebApiClient Api)
    {
        JsonObject Response = await ExecuteSystemAsync(Api, "App.ToggleLogSql");
        Api.IncludeSqlLog = Response["Enabled"].GetValue<bool>();
        LogBox.AppendLine($"API SQL statement logging is now: {(Api.IncludeSqlLog ? "ON" : "OFF")}.");
    }

    /// <summary>
    /// Shows the API's read-only connection metadata.
    /// </summary>
    static async Task ShowConnectionInfoAsync(Window Owner, WebApiClient Api)
    {
        JsonObject Response = await ExecuteSystemAsync(Api, "App.ConnectionInfo");
        DbServerType Provider = Enum.Parse<DbServerType>(Response["Provider"].GetValue<string>());
        await DbConnectionEditDialog.ShowInfo(Response["Name"].GetValue<string>(), Provider,
            Response["CommandTimeout"].GetValue<int>(), Owner);
    }

    /// <summary>
    /// Changes the signed-in account password.
    /// </summary>
    static async Task ChangePasswordAsync(Window Owner, WebApiClient Api, string UserName)
    {
        ChangePasswordDialog Dialog = await ChangePasswordDialog.ShowModal(UserName, Owner);
        if (Dialog.Result)
        {
            await ExecuteSystemAsync(Api, "AppUser.ChangePassword", Request =>
            {
                Request["CurrentPassword"] = Dialog.CurrentPassword;
                Request["NewPassword"] = Dialog.NewPassword;
            });
            await MessageBox.Info("Password changed.", Owner);
        }
    }

    /// <summary>
    /// Loads effective string resources for the current session.
    /// </summary>
    static async Task LoadStringResourcesAsync(WebApiClient Api)
    {
        JsonObject Response = await ExecuteSystemAsync(Api, "App.GetStringResources");
        Texts.Current = new SessionLocalizer(Json.Deserialize<Dictionary<string, string>>(Response["StringResources"].ToJsonString()));
    }

    /// <summary>
    /// Keeps a committed change successful if reloading the session dictionary fails.
    /// </summary>
    static async Task RefreshAfterTranslationChangeAsync(WebApiClient Api)
    {
        try
        {
            await LoadStringResourcesAsync(Api);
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
    /// Opens the shared translations form with the API as its source.
    /// </summary>
    static void OpenTranslations(Window Owner, AppFormPagerHandler Pager, WebApiClient Api)
    {
        ResourceTranslationSource Source = new(() => LoadTranslationsAsync(Api), async (LanguageId, Key, Value) =>
        {
            await ExecuteSystemAsync(Api, "App.ResourceTranslations.Save", Request =>
            {
                Request["LanguageId"] = LanguageId;
                Request["ResKey"] = Key;
                Request["ResValue"] = Value;
            });
            await RefreshAfterTranslationChangeAsync(Api);
        }, async Key =>
        {
            await ExecuteSystemAsync(Api, "App.ResourceTranslations.Delete", Request => Request["ResKey"] = Key);
            await RefreshAfterTranslationChangeAsync(Api);
        });

        FormContext Context = FormContext.Create(typeof(ResourceTranslationsForm), FormDisplayMode.TabItem, Caller: Owner, Tag: Source);
        Context.Title = Texts.L("String Resources");
        Pager.ShowAppForm(Context);
    }

    /// <summary>
    /// Restores the translation table and language metadata for its editor.
    /// </summary>
    static async Task<DataTable> LoadTranslationsAsync(WebApiClient Api)
    {
        JsonObject Response = await ExecuteSystemAsync(Api, "App.ResourceTranslations.Load");
        JsonDataTable Packet = Json.Deserialize<JsonDataTable>(Response["Table"].ToJsonString());
        DataTable tblTranslations = new("ResourceTranslations");
        try
        {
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
        catch
        {
            tblTranslations.Dispose();
            throw;
        }
    }
}
