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
    ResourceTranslationSource fSource;

    // ● private
    void LoadTranslations()
    {
        BindTranslations(ResourceTranslationService.Load(fStore));
    }
    /// <summary>
    /// Replaces the translation rows with the table supplied by the source.
    /// </summary>
    void BindTranslations(DataTable Table)
    {
        GroupGridBinder.UnBindGrid(GridTranslations);
        fTranslations?.Dispose();
        fTranslations = Table;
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
        if (fSource != null)
        {
            Args.Cancel = true;
            string Value = Convert.ToString(Args.Value);
            RunRemote(async () =>
            {
                await fSource.Save(LanguageId, Key, Value);
                GridTranslations.CancelEdit();
                Row.Row[Column] = string.IsNullOrWhiteSpace(Value) ? DBNull.Value : Value;
                Row.Row.AcceptChanges();
            });
            return;
        }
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

    /// <summary>
    /// Deletes the row after confirmation and successful server execution.
    /// </summary>
    void DeletingRemoteRow(object Sender, GroupGridRowOperationEventArgs Args)
    {
        Args.Cancel = true;
        if (Args.Row is not DataRowView Row)
        {
            return;
        }

        string Key = Row.Row.Field<string>("ResKey");
        RunRemote(async () =>
        {
            if (await MessageBox.YesNo("Delete this resource key and its translations?", this))
            {
                await fSource.Delete(Key);
                Row.Row.Delete();
                Row.Row.AcceptChanges();
            }
        });
    }
    /// <summary>
    /// Waits until the current grid event ends, then performs one server operation.
    /// </summary>
    void RunRemote(Func<Task> Action)
    {
        if (!GridTranslations.IsEnabled)
        {
            return;
        }

        GridTranslations.IsEnabled = false;
        Ui.Post(async () =>
        {
            try
            {
                await Action();
            }
            catch (Exception Error)
            {
                await MessageBox.Error(Error, this);
            }
            finally
            {
                GridTranslations.IsEnabled = true;
            }
        });
    }

    // ● protected
    /// <summary>
    /// Binds translation rows and wires the grid actions used by the editor.
    /// </summary>
    protected override void FormInitialize()
    {
        GridTranslations.IsSettingsMenuItemsVisible = false;
        GridTranslations.CellValueCommitting += CellValueCommitting;
        if (Context.Tag is ResourceTranslationSource Source)
        {
            fSource = Source;
            GridTranslations.DeletingRow += DeletingRemoteRow;
            RunRemote(async () => BindTranslations(await fSource.Load()));
            return;
        }

        AppUser User = Context.UserContext?.CurrentUser;
        if (User == null || !User.IsAdmin && !User.IsGod)
            throw new UnauthorizedAccessException("Administrator access is required to edit translations.");

        fStore = SqlStores.CreateSqlStore((string)Context.Tag);
        GridTranslations.RowDeleted += RowDeleted;
        LoadTranslations();
    }
    /// <summary>
    /// Refreshes the translation columns when the Languages form saves a change.
    /// </summary>
    protected override void HandleBroadcasterEvent(string EventName, IDictionary<string, object> Args)
    {
        base.HandleBroadcasterEvent(EventName, Args);
        if (EventName.IsSameText("DataModule.Saved")
            && Args?.TryGetValue("ModuleName", out object Name) == true && (Name as string).IsSameText("SysLang"))
        {
            if (fSource != null)
            {
                RunRemote(async () => BindTranslations(await fSource.Load()));
            }
            else if (fStore != null)
            {
                LoadTranslations();
            }
        }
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
