namespace MiniErp.WebApp;

/// <summary>
/// Loads session resources and restricts translation editing to administrators.
/// </summary>
[AjaxOperation("App.GetStringResources")]
[AjaxOperation("Translations.Load")]
[AjaxOperation("Translations.Save")]
[AjaxOperation("Translations.Delete")]
public sealed class TranslationOperation : AjaxOperation
{
    // ● private fields
    static readonly object fCatalogLock = new();
    static readonly string[] fWorkspaceResourceKeys =
    [
        "Workspace", "Application toolbar", "Application commands", "Command tree toolbar", "Open forms", "Application log",
        "SQL Statements Logging is now: ON", "SQL Statements Logging is now: OFF",
        "Mini ERP", "Commands", "General", "System", "Setup", "People", "Inventory",
        "Application Settings", "Change Password", "Connection Info", "String Resources", "Logout",
        "Log", "Clear Log", "Log SQL", "Expand", "Collapse", "Execute",
        "Home", "List", "Refresh List", "Find", "Toggle Ids", "Insert", "Edit", "Delete",
        "Refresh Item", "Save", "Cancel", "Close", "Show FactBox", "Copy FactBox", "OK", "Ready",
        "Scope", "User", "User Role", "Language", "Resource Key", "Refresh", "Delete Resource",
        "Current Password", "New Password", "Confirm Password", "Create User", "User Name", "Full Name", "Password", "Create",
        "About", "Theme", "ApplicationStarted",
        "Properties", "Name", "Provider",
        "Command timeout (sec)", "Info", "Data",
        "Clear Filter", "No filters", "Loading commands...",
        "Could not execute", "Delete this resource key and its translations?", "Create an active account with the User role.",
        "Toggle Filters", "Clear Filters", "Post Document",
        "Create Document", "User created.", "Enter a user name, full name and password.",
        "The passwords must match.", "Creating user…", "Could not create the user. Check the user name and try again.",
        "Loading settings…", "Saving settings…", "Application settings saved.",
        "Could not save application settings.", "No settings are available.", "Could not load application settings.",
        "The new passwords must match.", "Changing password…", "Password changed.",
        "Could not change the password. Check the current password and try again.", "Could not load connection information.", "Loading…",
        "String resources updated.", "Could not load commands.", "Could not save the theme.",
        "Drag a column header here to create a group",
        "Filters",
        "No results.",
        "Could not load data.",
        "Top Customers",
        "Top Suppliers",
        "Stock Snapshot",
        "Posted Invoice Totals by Currency",
        "Stock Value by Warehouse",
        "Finance Balances by Currency",
    ];

    // ● private
    /// <summary>
    /// Enumerates the resource keys used by the workspace and its registered forms.
    /// </summary>
    static IEnumerable<string> GetWorkspaceResourceKeys()
    {
        foreach (string Key in fWorkspaceResourceKeys)
        {
            yield return Key;
        }

        foreach (CommandDef Command in WebDeskRegistry.Commands)
        {
            yield return Command.TitleKey;
            yield return Command.Group;
        }

        foreach (WebFormDef Form in WebDeskRegistry.Forms)
        {
            yield return Form.TitleKey;
            ModuleDef Module = DataRegistry.Modules.Find(Form.Module);
            if (Module == null)
            {
                continue;
            }

            yield return Module.TitleKey;
            foreach (TableDef Table in Module.GetTables())
            {
                yield return Table.TitleKey;
                foreach (FieldDef Field in Table.GetBindableFields())
                {
                    yield return Field.TitleKey;
                    yield return Field.Group;
                }
            }

            foreach (SelectDef Select in Module.SelectList)
            {
                yield return Select.TitleKey;
                foreach (SqlFilterDef Filter in Select.FilterDefs)
                {
                    yield return Filter.TitleKey;
                }
                foreach (string Label in Select.DisplayLabels.Values)
                {
                    yield return Label;
                }
            }
        }

        foreach (ConfigPropertyDef Setting in DataRegistry.ConfigProperties)
        {
            yield return Setting.TitleKey;
        }
    }

    /// <summary>
    /// Registers missing English source text using the same fallback as the desktop localizer.
    /// </summary>
    static void RegisterEnglishResources(SqlStore Store)
    {
        using (DataTable tblExisting = ResourceTranslationService.Load(Store))
        {
            DataColumn English = tblExisting.Columns.Cast<DataColumn>()
                .FirstOrDefault(Column => Column.ExtendedProperties["IsEnglish"] is true);
            if (English == null)
            {
                return;
            }

            string EnglishId = (string)English.ExtendedProperties["LanguageId"];
            IEnumerable<string> Keys = GetWorkspaceResourceKeys()
                .Concat(tblExisting.Rows.Cast<DataRow>().Select(Row => Row.Field<string>("ResKey")))
                .Where(Key => !string.IsNullOrWhiteSpace(Key) && Key.Length <= 96)
                .Distinct(StringComparer.OrdinalIgnoreCase);
            SysStrResLocalizer Localizer = new(Store);
            foreach (string Key in Keys)
            {
                Localizer.GetText(EnglishId, Key, Texts.L(Key));
            }
        }
    }

    /// <summary>
    /// Projects resource keys and language columns for the editor.
    /// </summary>
    static RemoteResponse LoadTranslations(DataTable tblTranslations)
    {
        RemoteResponse Response = new();
        Response["Table"] = new JsonDataTable(tblTranslations);
        Response["Columns"] = tblTranslations.Columns.Cast<DataColumn>().Select(Column => new
        {
            Id = Column.ExtendedProperties["LanguageId"] as string,
            Name = Column.ColumnName,
            Column.Caption,
            Column.ReadOnly,
        }).ToArray();
        return Response;
    }

    // ● public
    /// <inheritdoc />
    public override Task<RemoteResponse> ExecuteAsync(RemoteRequest Request, AjaxOperationContext Context)
    {
        AppUser User = Context.UserContext.CurrentUser;
        if (User?.IsActive != true)
        {
            throw new UnauthorizedAccessException();
        }

        if (Request.OperationName.IsSameText("App.GetStringResources"))
        {
            SysStrResLocalizer Localizer = new(SqlStores.CreateDefaultSqlStore());
            RemoteResponse Result = new();
            Result["CultureCode"] = User.CultureCode;
            Result["StringResources"] = Localizer.GetResources(User.CultureCode);
            return Task.FromResult(Result);
        }

        if (!(User.IsAdmin || User.IsGod))
        {
            throw new UnauthorizedAccessException();
        }

        SqlStore Store = SqlStores.CreateDefaultSqlStore();
        if (Request.OperationName.IsSameText("Translations.Load"))
        {
            lock (fCatalogLock)
            {
                RegisterEnglishResources(Store);
                using (DataTable tblTranslations = ResourceTranslationService.Load(Store))
                {
                    return Task.FromResult(LoadTranslations(tblTranslations));
                }
            }
        }

        using (DataTable tblTranslations = ResourceTranslationService.Load(Store))
        {
            string Key = GetStringParam(Request, "Key");
            if (string.IsNullOrWhiteSpace(Key) || !tblTranslations.Rows.Cast<DataRow>().Any(Row => Row.Field<string>("ResKey") == Key))
            {
                return Task.FromResult(new RemoteResponse { IsSuccess = false });
            }

            if (Request.OperationName.IsSameText("Translations.Delete"))
            {
                ResourceTranslationService.DeleteResourceKey(Store, Key);
            }
            else
            {
                string LanguageId = GetStringParam(Request, "LanguageId");
                if (!tblTranslations.Columns.Cast<DataColumn>().Any(Column => !Column.ReadOnly &&
                    Column.ExtendedProperties["LanguageId"] is string Id && Id == LanguageId))
                {
                    return Task.FromResult(new RemoteResponse { IsSuccess = false });
                }
                ResourceTranslationService.Save(Store, LanguageId, Key, GetStringParam(Request, "Value"));
            }
        }

        return Task.FromResult(new RemoteResponse());
    }
}
