namespace TemplateWebApi;

/// <summary>
/// Provides the access check shared by translation editor operations.
/// </summary>
internal abstract class ResourceTranslationOperation : RemoteOperation
{
    /// <summary>
    /// Checks whether an active account may edit the translation table.
    /// </summary>
    static internal bool CanEdit(AppUser User)
    {
        return User?.IsActive == true && (User.IsAdmin || User.IsGod);
    }
    /// <summary>
    /// Rejects translation administration calls from other accounts.
    /// </summary>
    protected void CheckAccess()
    {
        if (!CanEdit(UserContext?.CurrentUser))
        {
            throw new UnauthorizedAccessException("Administrator access is required to edit translations.");
        }
    }
}

/// <summary>
/// Returns the signed-in user's string resources in a single packet.
/// </summary>
[RemoteOperation("App.GetStringResources")]
internal sealed class GetStringResourcesOperation : RemoteOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        AppUser User = UserContext?.CurrentUser;
        if (User?.IsActive != true)
        {
            throw new UnauthorizedAccessException("An active session is required.");
        }

        SysStrResLocalizer Localizer = new(SqlStores.CreateDefaultSqlStore());
        RemoteResponse Result = new();
        Result["StringResources"] = Localizer.GetResources(User.CultureCode);
        Result["CultureCode"] = User.CultureCode;
        Result["UserLevel"] = User.UserLevel.ToString();
        Result["CanEditTranslations"] = ResourceTranslationOperation.CanEdit(User);
        return Result;
    }
}

/// <summary>
/// Loads the translation grid and its language-column metadata.
/// </summary>
[RemoteOperation("App.ResourceTranslations.Load")]
internal sealed class LoadResourceTranslationsOperation : ResourceTranslationOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        CheckAccess();
        using (DataTable tblTranslations = ResourceTranslationService.Load(SqlStores.CreateDefaultSqlStore()))
        {
            RemoteResponse Result = new();
            Result["Table"] = new JsonDataTable(tblTranslations);
            Result["Languages"] = tblTranslations.Columns.Cast<DataColumn>()
                .Where(Column => Column.ExtendedProperties["LanguageId"] is string)
                .Select(Column => new
                {
                    Column.ColumnName,
                    LanguageId = (string)Column.ExtendedProperties["LanguageId"],
                    Column.ReadOnly,
                }).ToArray();
            return Result;
        }
    }
}

/// <summary>
/// Saves one editable translation.
/// </summary>
[RemoteOperation("App.ResourceTranslations.Save")]
internal sealed class SaveResourceTranslationOperation : ResourceTranslationOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        CheckAccess();
        string LanguageId = GetStringParam(Request, "LanguageId");
        SqlStore Store = SqlStores.CreateDefaultSqlStore();
        string SqlText = $@"
            select Code, CultureName
            from {DbConfig.SysLangTableName}
            where Id = :Id and (IsActive is not null and IsActive <> 0)";
        using (DataTable tblLanguages = Store.Select(SqlText, new SqlParams().Add("Id", LanguageId)))
        {
            if (tblLanguages.Rows.Count != 1)
            {
                throw new ArgumentException("An active language is required.");
            }

            DataRow Language = tblLanguages.Rows[0];
            string Culture = Language.Field<string>("CultureName");
            if (Language.Field<string>("Code").IsSameText("EN") || Culture.IsSameText("en")
                || Culture?.StartsWith("en-", StringComparison.OrdinalIgnoreCase) == true)
            {
                throw new InvalidOperationException("The English source column is read-only.");
            }
        }

        ResourceTranslationService.Save(Store, LanguageId, GetStringParam(Request, "ResKey"), GetStringParam(Request, "ResValue"));
        return new RemoteResponse();
    }
}

/// <summary>
/// Deletes a resource key and its translations.
/// </summary>
[RemoteOperation("App.ResourceTranslations.Delete")]
internal sealed class DeleteResourceTranslationOperation : ResourceTranslationOperation
{
    /// <inheritdoc />
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        CheckAccess();
        ResourceTranslationService.DeleteResourceKey(SqlStores.CreateDefaultSqlStore(), GetStringParam(Request, "ResKey"));
        return new RemoteResponse();
    }
}
