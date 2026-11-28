/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Edits the translation for each active language in a separate grid column.
/// </summary>
public partial class ResourceTranslationsForm : AppForm
{
    // ● private fields
    DataTable fTranslations;
    SqlStore fStore;

    // ● private
    void LoadTranslations()
    {
        GroupGridBinder.UnBindGrid(GridTranslations);
        fTranslations?.Dispose();
        fTranslations = ResourceTranslationService.Load(fStore);
        GroupGridBinder.BindGrid(GridTranslations, fTranslations.DefaultView, GoToFirst: true);
        GridTranslations.BestFitColumns();
    }
    void CellValueCommitting(object Sender, GroupGridCellEditEventArgs Args)
    {
        DataColumn Column = fTranslations.FindColumn(Args.Cell.Column?.Name);
        if (Column?.ReadOnly != false || Column.ExtendedProperties["LanguageId"] is not string LanguageId)
            return;
        if (GridTranslations.DataAdapter.GetRow(Args.Cell.RowIndex) is not DataRowView Row)
            return;
        string Key = Row.Row.Field<string>("ResKey");
        try
        {
            ResourceTranslationService.Save(fStore, LanguageId, Key, Convert.ToString(Args.Value));
            Sys.UiLog($"Resource translation saved: {Key}");
        }
        catch (Exception Error)
        {
            Args.Cancel = true;
            Args.ErrorMessage = Error.Message;
        }
    }
    void RowDeleted(object Sender, GroupGridRowOperationEventArgs Args)
    {
        if (Args.Row is not DataRowView Row)
            return;
        DataRowVersion Version = Row.Row.RowState == DataRowState.Deleted ? DataRowVersion.Original : DataRowVersion.Current;
        string Key = Row.Row.Field<string>("ResKey", Version);
        ResourceTranslationService.DeleteResourceKey(fStore, Key);
        Sys.UiLog($"Resource translations deleted: {Key}");
    }

    // ● protected
    /// <summary>
    /// Binds translation rows and wires the grid actions used by the editor.
    /// </summary>
    protected override void FormInitialize()
    {
        AppUser User = Context.UserContext?.CurrentUser;
        if (User == null || !User.IsAdmin && !User.IsGod)
            throw new UnauthorizedAccessException("Administrator access is required to edit translations.");

        fStore = SqlStores.CreateSqlStore((string)Context.Tag);
        GridTranslations.IsSettingsMenuItemsVisible = false;
        GridTranslations.CellValueCommitting += CellValueCommitting;
        GridTranslations.RowDeleted += RowDeleted;
        LoadTranslations();
    }
    /// <summary>
    /// Refreshes the translation columns when the Languages form saves a change.
    /// </summary>
    protected override void HandleBroadcasterEvent(string EventName, IDictionary<string, object> Args)
    {
        base.HandleBroadcasterEvent(EventName, Args);
        if (fStore != null && EventName.IsSameText("DataModule.Saved")
            && Args?.TryGetValue("ModuleName", out object Name) == true && (Name as string).IsSameText("SysLang"))
            LoadTranslations();
    }

    // ● constructor
    /// <summary>
    /// Creates the resource translations form.
    /// </summary>
    public ResourceTranslationsForm()
    {
        InitializeComponent();
    }
}
