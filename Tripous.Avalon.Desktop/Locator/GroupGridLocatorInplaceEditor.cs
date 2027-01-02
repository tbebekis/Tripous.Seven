/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Provides a Tripous locator in-place editor for GroupGrid cells.
/// </summary>
public class GroupGridLocatorInplaceEditor: GroupGridDropDownInplaceEditorBase
{
    // ● private fields
    readonly LocatorDef fLocatorDef;
    readonly string fSearchField;
    readonly DataRowView fTargetRowView;
    readonly ReferenceContextMenu fReferenceContextMenu;
    DataTable fDropDownTable;
    GroupGrid fDropDownGrid;
    DataRow fSelectedRow;
    bool fIsSettingText;
    readonly Func<LocatorRequest, Task<LocatorResult>> fSearchAsync;
    int fSearchVersion;
    LocatorContext fResultContext;

    // ● private methods
    bool ContainsSearchTrigger(string Term) => !string.IsNullOrWhiteSpace(Term) && Term.TrimEnd().EndsWith("?");
    string GetSearchTerm(string Term) => !string.IsNullOrWhiteSpace(Term) ? Term.Trim().TrimEnd('?').Trim() : string.Empty;
    string GetDisplayText(DataRow Row)
    {
        if (Row == null || fLocatorDef == null)
            return string.Empty;

        List<string> Parts = [];
        foreach (string FieldName in fLocatorDef.GetResultFields())
        {
            if (FieldName.IsSameText(fLocatorDef.KeyField))
                continue;

            DataColumn Column = Row.Table.FindColumn(FieldName);
            if (Column != null && !Sys.IsNull(Row[Column]))
                Parts.Add(Row[Column].ToString());
        }

        return string.Join(" - ", Parts);
    }
    LocatorRequest CreateRequest(string SearchTerm)
    {
        return new LocatorRequest
        {
            Context = LocatorContext.FromRow(fLocatorDef, fTargetRowView?.Row),
            SearchField = fSearchField,
            SearchTerm = SearchTerm,
            IsMultiRow = true,
        };
    }
    void SetText(string Text)
    {
        fIsSettingText = true;
        try
        {
            TextBox.Text = Text ?? string.Empty;
        }
        finally
        {
            fIsSettingText = false;
        }
    }
    void SetSelectedRow(DataRow Row)
    {
        fSelectedRow = Row;
        SetText(GetDisplayText(Row));
        RaiseValueChanged();
    }
    void LoadDropDownTable(DataTable Table)
    {
        fDropDownTable = Table;
    }
    void ClearDropDownGrid()
    {
        if (fDropDownGrid == null)
            return;

        fDropDownGrid.DoubleTapped -= DropDownGrid_DoubleTapped;
        fDropDownGrid.KeyDown -= DropDownGrid_KeyDown;
        fDropDownGrid.ItemsSource = null;
        fDropDownGrid = null;
    }
    DataRow GetDropDownCurrentRow() => fDropDownGrid?.CurrentRow is DataRowView RowView ? RowView.Row : null;
    int FindCurrentDropDownRowIndex()
    {
        if (fDropDownTable == null || fDropDownTable.DefaultView.Count == 0)
            return -1;

        string Text = TextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(Text))
            return -1;

        List<string> CandidateFields = [];
        if (!string.IsNullOrWhiteSpace(fSearchField))
            CandidateFields.Add(fSearchField);
        CandidateFields.AddRange(fLocatorDef.GetResultFields().Where(FieldName => !CandidateFields.Any(x => x.IsSameText(FieldName))));

        for (int Index = 0; Index < fDropDownTable.DefaultView.Count; Index++)
        {
            DataRow Row = fDropDownTable.DefaultView[Index].Row;
            foreach (string FieldName in CandidateFields)
            {
                DataColumn Column = Row.Table.FindColumn(FieldName);
                if (Column != null && string.Equals(Convert.ToString(Row[Column], CultureInfo.CurrentCulture)?.Trim(), Text, StringComparison.OrdinalIgnoreCase))
                    return Index;
            }
        }

        return -1;
    }
    /// <summary>
    /// Rechecks the inputs when selecting from an already open list.
    /// </summary>
    protected override void CommitDropDownSelection()
    {
        if (fResultContext == null || !fResultContext.Matches(fLocatorDef, fTargetRowView?.Row))
        {
            CancelDropDown();
            return;
        }
        if (GetDropDownCurrentRow() != null)
        {
            base.CommitDropDownSelection();
        }
    }
    /// <summary>
    /// Searches for rows, discarding a result when the editor or search text changes.
    /// </summary>
    async Task SearchAsync(bool CommitSingleResult, string SearchTerm)
    {
        if (fLocatorDef == null)
            return;

        int Version = ++fSearchVersion;
        fResultContext = null;
        LogBox.AppendLine($"Grid Locator: Searching for term: {SearchTerm}");
        try
        {
            LocatorRequest Request = CreateRequest(SearchTerm);
            LocatorResult Result = fSearchAsync != null
                ? await fSearchAsync(Request)
                : Locators.Execute(fLocatorDef, Request);
            if (Version != fSearchVersion || !Request.Context.Matches(fLocatorDef, fTargetRowView?.Row))
            {
                Result.Table?.Dispose();
                return;
            }

            fResultContext = Request.Context;
            if (Result.HasError)
            {
                throw new InvalidOperationException(Result.Message);
            }

            if (Result.HasTooManyResults)
            {
                fDropDownTable = null;
                LogBox.AppendLine($"Grid Locator: Too many rows for term: {SearchTerm}");
                Ui.Post(async () => await MessageBox.Info(Result.Message, this));
            }
            else if (Result.Status == LocatorResultStatus.NoResult)
            {
                fDropDownTable = null;
                LogBox.AppendLine($"Grid Locator: No rows found for term: {SearchTerm}");
                Ui.Post(async () => await MessageBox.Info("No rows found.", this));
            }
            else if (Result.HasSingleResult)
            {
                fDropDownTable = null;
                LogBox.AppendLine($"Grid Locator: Found 1 row for term: {SearchTerm}");
                if (CommitSingleResult && DropDownHost != null)
                    DropDownHost.CommitDropDownValue(Result.Table.Rows[0]);
                else
                {
                    LoadDropDownTable(Result.Table);
                    OpenDropDown();
                }
            }
            else
            {
                LogBox.AppendLine($"Grid Locator: Found {Result.Count} rows for term: {SearchTerm}");
                LoadDropDownTable(Result.Table);
                OpenDropDown();
            }
        }
        catch (Exception e)
        {
            if (Version != fSearchVersion)
            {
                return;
            }

            fDropDownTable = null;
            LogBox.AppendLine($"Grid Locator: {e.Message}");
            Ui.Post(async () => await MessageBox.Error(e, this));
        }
    }
    void DropDownGrid_DoubleTapped(object Sender, TappedEventArgs Args)
    {
        CommitDropDownSelection();
        Args.Handled = true;
    }
    void DropDownGrid_KeyDown(object Sender, KeyEventArgs Args)
    {
        if (Args.Key == Key.Enter)
        {
            CommitDropDownSelection();
            Args.Handled = true;
        }
        else if (Args.Key == Key.Escape)
        {
            CancelDropDown();
            Args.Handled = true;
        }
    }
    GroupGrid CreateDropDownGrid()
    {
        GroupGrid Result = new()
        {
            AutoGenerateColumns = false,
            IsToolBarVisible = false,
            IsGroupPanelVisible = false,
            IsFilterPanelVisible = Ui.Settings.ShowLocatorGridFilterPanel,
            IsTotalsSummaryVisible = false,
            IsSettingsMenuItemsVisible = false,
            Width = DropDownWidth,
            Height = DropDownHeight,
            MinWidth = DropDownWidth,
            MinHeight = DropDownHeight,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            AreIdColumnsVisible = false,
        };

        if (fDropDownTable != null)
        {
            foreach (string FieldName in fLocatorDef.GetListVisibleFields())
            {
                DataColumn Column = fDropDownTable.FindColumn(FieldName);
                if (Column == null)
                {
                    continue;
                }

                Result.Columns.Add(GroupGridBinder.CreateGridColumn(Column, Format: Column.DataType.GetDefaultFormat(), Alignment: Column.DataType.GetTextAlignment(), IsReadOnly: true));
            }

            Result.ItemsSource = fDropDownTable.DefaultView;
        }

        Result.DoubleTapped += DropDownGrid_DoubleTapped;
        // Let the grid handle Enter and Escape first when editing a column filter.
        Result.KeyDown += DropDownGrid_KeyDown;
        return Result;
    }
    Control CreateDropDownHost()
    {
        Grid Panel = new()
        {
            Width = DropDownWidth,
            Height = DropDownHeight,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        fDropDownGrid = CreateDropDownGrid();
        Panel.Children.Add(fDropDownGrid);
        return Panel;
    }

    /// <summary>
    /// Opens the reference menu from a primary press on the locator button.
    /// </summary>
    void LocatorButtonPressed(object Sender, PointerPressedEventArgs Args)
    {
        if (Args.GetCurrentPoint(DropDownButton).Properties.IsLeftButtonPressed)
        {
            fReferenceContextMenu?.Open(DropDownButton);
        }
    }

    // ● protected methods
    /// <summary>
    /// Keeps the reference menu on the locator button instead of the generic drop-down gesture.
    /// </summary>
    protected override void ToggleDropDown()
    {
    }
    /// <inheritdoc />
    protected override object GetDropDownSelectedValue()
    {
        return GetDropDownCurrentRow();
    }

    // ● constructor
    /// <summary>
    /// Constructor.
    /// </summary>
    public GroupGridLocatorInplaceEditor(LocatorDef LocatorDef, string SearchField, DataRowView TargetRowView, ReferenceContextMenu ReferenceContextMenu = null)
        : this(LocatorDef, SearchField, TargetRowView, ReferenceContextMenu, null)
    {
    }
    /// <summary>
    /// Creates an editor with an optional asynchronous locator search.
    /// </summary>
    internal GroupGridLocatorInplaceEditor(LocatorDef LocatorDef, string SearchField, DataRowView TargetRowView,
        ReferenceContextMenu ReferenceContextMenu, Func<LocatorRequest, Task<LocatorResult>> SearchAsync)
    {
        fSearchAsync = SearchAsync;
        fLocatorDef = LocatorDef;
        fSearchField = SearchField;
        fTargetRowView = TargetRowView;
        fReferenceContextMenu = ReferenceContextMenu;
        DropDownButton.AddHandler(InputElement.PointerPressedEvent, LocatorButtonPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        TextBox.TextChanged += async (Sender, Args) =>
        {
            if (fIsSettingText)
            {
                return;
            }

            fSearchVersion++;
            if (ContainsSearchTrigger(TextBox.Text))
            {
                await this.SearchAsync(CommitSingleResult: true, GetSearchTerm(TextBox.Text));
            }
        };
    }

    // ● public methods
    /// <inheritdoc />
    public override void Cleanup()
    {
        fSearchVersion++;
        DropDownButton.RemoveHandler(InputElement.PointerPressedEvent, LocatorButtonPressed);
        fReferenceContextMenu?.Menu.Close();
        base.Cleanup();
        ClearDropDownGrid();
    }
    /// <inheritdoc />
    public override void SelectDropDownItem(object Item)
    {
        if (Item is DataRow Row)
            SetSelectedRow(Row);
    }
    /// <inheritdoc />
    public override Control CreateDropDownControl()
    {
        ClearDropDownGrid();
        return CreateDropDownHost();
    }
    /// <inheritdoc />
    public override void DropDownOpened(Control DropDownControl)
    {
        if (fDropDownGrid == null)
            return;

        Ui.Post(() =>
        {
            fDropDownGrid.BestFitColumns();
            if (fDropDownTable != null && fDropDownTable.DefaultView.Count > 0)
            {
                int RowIndex = FindCurrentDropDownRowIndex();
                GroupGridBinder.SelectRow(fDropDownGrid, RowIndex >= 0 ? RowIndex : 0);
            }
            fDropDownGrid.Focus(NavigationMethod.Pointer, KeyModifiers.None);
        });
    }

    // ● properties
    /// <inheritdoc />
    public override bool IsMenuOpen
    {
        get { return fReferenceContextMenu?.Menu.IsOpen == true; }
    }
    /// <inheritdoc />
    public override object Value
    {
        get => fSelectedRow;
        set
        {
            if (value is DataRow Row)
                SetSelectedRow(Row);
            else
            {
                fSelectedRow = null;
                SetText(Sys.IsNull(value) ? string.Empty : value.ToString());
            }
        }
    }
    /// <inheritdoc />
    public override double DropDownHeight => Ui.Settings.ShowLocatorGridFilterPanel ? 320 : 260;
    /// <inheritdoc />
    public override double DropDownWidth => 560;
}
