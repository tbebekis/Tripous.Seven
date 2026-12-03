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
    Button btnDeleteResource;

    // ● private
    /// <summary>
    /// Loads translations from the direct database connection.
    /// </summary>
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
    /// <summary>
    /// Persists an edited translation through the configured source.
    /// </summary>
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
            RunGridOperation(async () =>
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
    /// <summary>
    /// Confirms deletion and removes the resource from the grid after it has been deleted from storage.
    /// </summary>
    void DeletingResourceRow(object Sender, GroupGridRowOperationEventArgs Args)
    {
        Args.Cancel = true;
        if (Args.Row is not DataRowView Row)
        {
            return;
        }

        string Key = Row.Row.Field<string>("ResKey");
        RunGridOperation(async () =>
        {
            if (!await MessageBox.YesNo("Delete this resource key and its translations?", this))
            {
                return;
            }

            if (fSource != null)
            {
                await fSource.Delete(Key);
            }
            else
            {
                ResourceTranslationService.DeleteResourceKey(fStore, Key);
            }
            Row.Row.Delete();
            Row.Row.AcceptChanges();
            Sys.UiLog($"Resource translations deleted: {Key}");
        });
    }
    /// <summary>
    /// Loads the latest resource rows from the configured source.
    /// </summary>
    void RefreshTranslations()
    {
        RunGridOperation(async () =>
        {
            if (fSource != null)
            {
                BindTranslations(await fSource.Load());
            }
            else
            {
                LoadTranslations();
            }
        });
    }
    /// <summary>
    /// Adds the Refresh and Delete Resource commands used by the translation editor.
    /// </summary>
    void InitializeToolBar()
    {
        ToolBar ToolBar = new() { Panel = pnlToolBar };
        ToolBar.AddButton("table_refresh.png", "Refresh", RefreshTranslations);
        btnDeleteResource = ToolBar.AddButton("table_delete.png", "Delete Resource", () =>
        {
            GridTranslations.DeleteCurrentRow();
        });
        btnDeleteResource.IsEnabled = GridTranslations.CanDeleteCurrentRow();
        GridTranslations.CurrentRowChanged += (_, _) => btnDeleteResource.IsEnabled = GridTranslations.CanDeleteCurrentRow();
    }
    /// <summary>
    /// Waits until the current grid event ends, then performs one storage operation.
    /// </summary>
    void RunGridOperation(Func<Task> Action)
    {
        if (!GridTranslations.IsEnabled)
        {
            return;
        }

        GridTranslations.IsEnabled = false;
        pnlToolBar.IsEnabled = false;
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
                pnlToolBar.IsEnabled = true;
                btnDeleteResource.IsEnabled = GridTranslations.CanDeleteCurrentRow();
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
        GridTranslations.DeletingRow += DeletingResourceRow;
        InitializeToolBar();
        if (Context.Tag is ResourceTranslationSource Source)
        {
            fSource = Source;
            RefreshTranslations();
            return;
        }

        AppUser User = Context.UserContext?.CurrentUser;
        if (User == null || !User.IsAdmin && !User.IsGod)
            throw new UnauthorizedAccessException("Administrator access is required to edit translations.");

        fStore = SqlStores.CreateSqlStore((string)Context.Tag);
        RefreshTranslations();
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
            RefreshTranslations();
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
