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
    bool fRefreshPending;
    Button btnDeleteResource;
    Button btnEdit;
    ComboBox cboLanguage;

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
        string LanguageId = (cboLanguage.SelectedItem as DataColumn)?.ExtendedProperties["LanguageId"] as string;
        cboLanguage.ItemsSource = null;
        GroupGridBinder.UnBindGrid(GridTranslations);
        fTranslations?.Dispose();
        fTranslations = Table;
        GroupGridBinder.BindGrid(GridTranslations, fTranslations.DefaultView, GoToFirst: true);
        DataColumn[] Languages = Table.Columns.Cast<DataColumn>()
            .Where(Column => !Column.ReadOnly && Column.ExtendedProperties["LanguageId"] is string)
            .ToArray();
        cboLanguage.ItemsSource = Languages;
        cboLanguage.IsEnabled = Languages.Length > 0;
        cboLanguage.SelectedItem = Languages.FirstOrDefault(Column => Equals(Column.ExtendedProperties["LanguageId"], LanguageId))
            ?? Languages.FirstOrDefault();
        ApplyLanguageSelection();
    }
    /// <summary>
    /// Keeps the key, original and selected translation columns visible.
    /// </summary>
    void ApplyLanguageSelection()
    {
        if (fTranslations == null)
        {
            return;
        }

        foreach (GroupGridColumn GridColumn in GridTranslations.Columns)
        {
            DataColumn Column = fTranslations.FindColumn(GridColumn.Name);
            if (Column == null)
            {
                continue;
            }
            bool IsVisible = Column.ReadOnly || ReferenceEquals(Column, cboLanguage.SelectedItem);
            if (GridColumn.IsVisible != IsVisible)
            {
                GridTranslations.SetColumnVisible(GridColumn, IsVisible);
            }
        }
        GridTranslations.BestFitColumns();
        UpdateToolBarState();
    }
    /// <summary>
    /// Enables row commands when a suitable resource and language are selected.
    /// </summary>
    void UpdateToolBarState()
    {
        btnDeleteResource.IsEnabled = GridTranslations.CanDeleteCurrentRow();
        btnEdit.IsEnabled = cboLanguage.SelectedItem is DataColumn && GridTranslations.CurrentRow is DataRowView;
    }
    /// <summary>
    /// Opens a multiline editor for the current resource in the selected language.
    /// </summary>
    void EditTranslation()
    {
        if (GridTranslations.CurrentRow is DataRowView Row && cboLanguage.SelectedItem is DataColumn Column
            && Column.ExtendedProperties["LanguageId"] is string LanguageId)
        {
            RunGridOperation(() => ShowTranslationEditor(Row.Row, Column, LanguageId));
        }
    }
    /// <summary>
    /// Edits and saves one translation while keeping the source text available for reference.
    /// </summary>
    async Task ShowTranslationEditor(DataRow Row, DataColumn Column, string LanguageId)
    {
        string Key = Row.Field<string>("ResKey");
        string Original = fTranslations.Columns.Cast<DataColumn>()
            .Where(Item => Item.ReadOnly && Item.ExtendedProperties["LanguageId"] is string)
            .Select(Item => Row.Field<string>(Item))
            .FirstOrDefault(Text => !string.IsNullOrEmpty(Text));
        TextBox edtOriginal = new()
        {
            Text = Original,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalContentAlignment = VerticalAlignment.Top,
        };
        TextBox edtTranslation = new()
        {
            Text = Row.Field<string>(Column),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalContentAlignment = VerticalAlignment.Top,
        };
        ScrollViewer.SetVerticalScrollBarVisibility(edtOriginal, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(edtTranslation, ScrollBarVisibility.Auto);
        Avalonia.Automation.AutomationProperties.SetName(edtOriginal, "English");
        Avalonia.Automation.AutomationProperties.SetName(edtTranslation, Column.Caption);
        Button btnSave = new() { Content = "Save", MinWidth = 80 };
        Button btnCancel = new() { Content = "Cancel", MinWidth = 80, IsCancel = true };
        TextBlock lblOriginal = new() { Text = "English" };
        TextBlock lblTranslation = new()
        {
            Text = Column.Caption,
            Padding = new Thickness(8, 0, 0, 0),
        };
        GridSplitter Splitter = new()
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            ResizeDirection = GridResizeDirection.Columns,
            ResizeBehavior = GridResizeBehavior.PreviousAndNext,
        };
        Grid Editors = new()
        {
            ColumnDefinitions = new ColumnDefinitions("*,8,*"),
            RowDefinitions = new RowDefinitions("Auto,*"),
            RowSpacing = 6,
            Children = { lblOriginal, lblTranslation, edtOriginal, edtTranslation, Splitter },
        };
        Editors.ColumnDefinitions[0].MinWidth = 150;
        Editors.ColumnDefinitions[2].MinWidth = 150;
        Grid.SetColumn(lblTranslation, 2);
        Grid.SetColumn(edtTranslation, 2);
        Grid.SetRow(edtOriginal, 1);
        Grid.SetRow(edtTranslation, 1);
        Grid.SetColumn(Splitter, 1);
        Grid.SetRowSpan(Splitter, 2);
        Grid Content = new()
        {
            Margin = new Thickness(16),
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            RowSpacing = 8,
            Children =
            {
                new TextBlock { Text = Key, TextWrapping = TextWrapping.Wrap },
                Editors,
                new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Spacing = 8,
                    Children = { btnSave, btnCancel },
                },
            },
        };
        for (int Index = 1; Index < Content.Children.Count; Index++)
        {
            Grid.SetRow(Content.Children[Index], Index);
        }
        Window Dialog = new()
        {
            Title = "Edit Translation",
            Width = 820,
            Height = 520,
            MinWidth = 420,
            MinHeight = 360,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            Content = Content,
        };
        bool Saving = false;
        Dialog.Closing += (_, Args) => Args.Cancel = Saving;
        Dialog.Opened += (_, _) => edtTranslation.Focus();
        btnCancel.Click += (_, _) => Dialog.Close();
        btnSave.Click += async (_, _) =>
        {
            if (Saving)
            {
                return;
            }
            Saving = true;
            btnSave.IsEnabled = false;
            btnCancel.IsEnabled = false;
            edtTranslation.IsReadOnly = true;
            string Value = edtTranslation.Text;
            try
            {
                if (fSource != null)
                {
                    await fSource.Save(LanguageId, Key, Value);
                }
                else
                {
                    ResourceTranslationService.Save(fStore, LanguageId, Key, Value);
                }
                Row[Column] = string.IsNullOrWhiteSpace(Value) ? DBNull.Value : Value;
                Row.AcceptChanges();
                Sys.UiLog($"Resource translation saved: {Key}");
                Saving = false;
                Dialog.Close();
            }
            catch (Exception Error)
            {
                await MessageBox.Error(Error, Dialog);
            }
            finally
            {
                Saving = false;
                btnSave.IsEnabled = true;
                btnCancel.IsEnabled = true;
                edtTranslation.IsReadOnly = false;
            }
        };
        await Dialog.ShowDialog(this.GetOwnerWindow());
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
        if (!IsFormOpen || IsClosing || (fSource == null && fStore == null))
        {
            return;
        }
        if (!GridTranslations.IsEnabled)
        {
            fRefreshPending = true;
            return;
        }

        fRefreshPending = false;
        RunGridOperation(async () =>
        {
            if (fSource != null)
            {
                DataTable tblTranslations = await fSource.Load();
                if (!IsFormOpen || IsClosing)
                {
                    tblTranslations.Dispose();
                    return;
                }
                BindTranslations(tblTranslations);
            }
            else
            {
                LoadTranslations();
            }
        });
    }
    /// <summary>
    /// Adds translation editing, language selection and resource commands.
    /// </summary>
    void InitializeToolBar()
    {
        ToolBar ToolBar = new() { Panel = pnlToolBar };
        ToolBar.AddButton("table_refresh.png", "Refresh", RefreshTranslations);
        btnDeleteResource = ToolBar.AddButton("table_delete.png", "Delete Resource", () =>
        {
            GridTranslations.DeleteCurrentRow();
        });
        btnEdit = ToolBar.AddButton("table_edit.png", "Edit Translation", EditTranslation);
        Avalonia.Automation.AutomationProperties.SetName(btnEdit, "Edit Translation");
        cboLanguage = new ComboBox
        {
            MinWidth = 140,
            PlaceholderText = "Language",
            DisplayMemberBinding = new Avalonia.Data.Binding(nameof(DataColumn.Caption)),
        };
        Avalonia.Automation.AutomationProperties.SetName(cboLanguage, "Language");
        cboLanguage.SelectionChanged += (_, _) => ApplyLanguageSelection();
        pnlToolBar.Children.Add(cboLanguage);
        GridTranslations.CurrentRowChanged += (_, _) => UpdateToolBarState();
        UpdateToolBarState();
    }
    /// <summary>
    /// Waits until the current grid event ends, then performs one storage operation.
    /// </summary>
    void RunGridOperation(Func<Task> Action)
    {
        if (!IsFormOpen || IsClosing || !GridTranslations.IsEnabled)
        {
            return;
        }

        GridTranslations.IsEnabled = false;
        pnlToolBar.IsEnabled = false;
        Ui.Post(async () =>
        {
            if (!IsFormOpen || IsClosing)
            {
                return;
            }
            try
            {
                await Action();
            }
            catch (Exception Error)
            {
                if (IsFormOpen && !IsClosing)
                {
                    await MessageBox.Error(Error, this);
                }
            }
            finally
            {
                if (IsFormOpen && !IsClosing)
                {
                    GridTranslations.IsEnabled = true;
                    pnlToolBar.IsEnabled = true;
                    UpdateToolBarState();
                    if (fRefreshPending)
                    {
                        RefreshTranslations();
                    }
                }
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
