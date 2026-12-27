/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;
 
/// <summary>
/// The item part of a <see cref="DataForm"/>
/// </summary>
[TypeStore]
public class ItemPage : UserControl, IReferenceContextMenuHost, IGridHandler
{
    // ● protected fields
    /// <summary>
    /// The item UI context.
    /// </summary>
    protected UiItemContext Context;
    /// <summary>
    /// The parent data form.
    /// </summary>
    protected DataForm fDataForm;
    /// <summary>
    /// True when this item page is read-only.
    /// </summary>
    protected bool fIsReadOnly;
    /// <summary>
    /// Stores the original read-only state of detail grids.
    /// </summary>
    protected Dictionary<GroupGrid, bool> fGridReadOnlyStates = new();
    /// <summary>
    /// Stores the original read-only state of detail grid columns.
    /// </summary>
    protected Dictionary<GroupGridColumn, bool> fGridColumnReadOnlyStates = new();
    /// <summary>
    /// The splitter between the main item page content and the FactBox pane.
    /// </summary>
    protected GridSplitter fFactBoxSplitter;
    /// <summary>
    /// The right-side FactBox pane.
    /// </summary>
    protected Border fFactBoxPane;
    /// <summary>
    /// The tab control hosting FactBoxes.
    /// </summary>
    protected TabControl fFactBoxTabs;
    /// <summary>
    /// The built-in item information FactBox control.
    /// </summary>
    protected ItemInfoFactBoxControl fStandardInfoFactBoxControl;
    /// <summary>
    /// The table list of the built-in item data FactBox.
    /// </summary>
    protected ListBox fDataFactBoxTableList;
    /// <summary>
    /// The grid of the built-in item data FactBox.
    /// </summary>
    protected GroupGrid fDataFactBoxGrid;
    int fRemoteFactBoxVersion;
    /// <summary>
    /// The created FactBox controls by definition.
    /// </summary>
    protected List<Tuple<ItemFactBoxDef, ItemFactBoxControl>> fFactBoxControls = [];
    /// <summary>
    /// The splitter column of the FactBox pane.
    /// </summary>
    protected ColumnDefinition fFactBoxSplitterColumn;
    /// <summary>
    /// The column of the FactBox pane.
    /// </summary>
    protected ColumnDefinition fFactBoxColumn;
    /// <summary>
    /// The default width of the FactBox pane.
    /// </summary>
    protected double fFactBoxPaneWidth = 280;
    /// <summary>
    /// True when the FactBox pane is visible.
    /// </summary>
    protected bool fFactBoxPaneVisible;
 
    // ● protected methods
    /// <summary>
    /// Returns true when a binding should be read-only.
    /// </summary>
    /// <param name="Binding">The binding to check.</param>
    /// <returns>True if the binding should be read-only; otherwise, false.</returns>
    protected virtual bool IsBindingReadOnly(TripousBinding Binding)
    {
        if (!DataForm.IsEditableForm)
            return true;
        if (Binding == null)
            return false;
        if (Binding.DataColumn != null && Binding.DataColumn.ReadOnly)
            return true;

        FieldDef Field = Binding.FieldDef;
        if (Field == null)
            return false;

        return Field.IsReadOnly
               || Field.IsReadOnlyUI
               || (Field.IsReadOnlyEdit && DataForm.FormState != DataFormState.Insert);
    }
    /// <summary>
    /// Sets a bound control to read-only or restores its field-defined state.
    /// </summary>
    /// <param name="Binding">The control binding.</param>
    /// <param name="Value">True to force read-only.</param>
    protected virtual void SetControlReadOnly(ControlBinding Binding, bool Value)
    {
        if (Binding == null || Binding.Control == null)
            return;

        bool IsReadOnly = Value || IsBindingReadOnly(Binding);
        switch (Binding.Control)
        {
            case LocatorBox Box:
                Box.IsReadOnly = IsReadOnly;
                break;
            case TextBox Box:
                Box.IsReadOnly = IsReadOnly;
                break;
            case Image:
                break;
            default:
                Binding.Control.IsEnabled = !IsReadOnly;
                break;
        }
    }
    /// <summary>
    /// Sets a detail grid to read-only or restores its field-defined state.
    /// </summary>
    /// <param name="DetailInfo">The detail table information.</param>
    /// <param name="Value">True to force read-only.</param>
    protected virtual void SetGridReadOnly(UiDetailTableInfo DetailInfo, bool Value)
    {
        if (DetailInfo == null || DetailInfo.Grid == null)
            return;

        if (!fGridReadOnlyStates.ContainsKey(DetailInfo.Grid))
            fGridReadOnlyStates[DetailInfo.Grid] = DetailInfo.Grid.IsReadOnly;
        DetailInfo.Grid.IsReadOnly = Value || !DataForm.IsEditableForm || fGridReadOnlyStates[DetailInfo.Grid];
        DetailInfo.Grid.IsToolBarVisible = !DetailInfo.Grid.IsReadOnly;
        foreach (GroupGridColumnBinding Binding in DetailInfo.Grid.GetInfoList())
        {
            if (!fGridColumnReadOnlyStates.ContainsKey(Binding.GridColumn))
                fGridColumnReadOnlyStates[Binding.GridColumn] = Binding.GridColumn.IsReadOnly;

            bool IsReadOnly = Value
                              || !DataForm.IsEditableForm
                              || fGridColumnReadOnlyStates[Binding.GridColumn]
                              || (Binding.FieldDef != null
                                  && Binding.FieldDef.IsReadOnlyEdit
                                  && DataForm.FormState != DataFormState.Insert);
            Binding.GridColumn.IsReadOnly = IsReadOnly;
        }
    }
    /// <summary>
    /// Returns the visible FactBox definitions of the current form.
    /// </summary>
    /// <returns>The visible FactBox definitions.</returns>
    protected virtual List<ItemFactBoxDef> GetVisibleFactBoxes()
    {
        List<ItemFactBoxDef> Result = [];
        ModuleDef ModuleDef = DataForm?.DataFormContext?.ModuleDef;
        FormDef FormDef = DataForm?.DataFormContext?.FormDef;

        void AddRange(DefList<ItemFactBoxDef> List)
        {
            if (List == null)
                return;

            foreach (ItemFactBoxDef Def in List)
            {
                if (Def.IsVisible && !Result.Any(Item => Sys.IsSameText(Item.Name, Def.Name)))
                    Result.Add(Def);
            }
        }

        if (ModuleDef != null)
            AddRange(ModuleDef.FactBoxes);
        if (FormDef != null)
            AddRange(FormDef.FactBoxes);

        return Result;
    }
    /// <summary>
    /// Creates a placeholder control for a FactBox tab.
    /// </summary>
    /// <param name="Def">The FactBox definition.</param>
    /// <returns>The created placeholder control.</returns>
    protected virtual Control CreateFactBoxPlaceholder(ItemFactBoxDef Def)
    {
        return new TextBlock
        {
            Text = Def != null ? Def.Title : string.Empty,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(8)
        };
    }
    /// <summary>
    /// Creates the context passed to a FactBox provider and control.
    /// </summary>
    /// <param name="Def">The FactBox definition.</param>
    /// <returns>The created context.</returns>
    protected virtual ItemFactBoxContext CreateFactBoxContext(ItemFactBoxDef Def)
    {
        return new()
        {
            FactBoxDef = Def,
            Module = Module,
            ModuleDef = ModuleDef,
            Row = CurrentRow,
        };
    }
    /// <summary>
    /// Creates the control that renders a FactBox.
    /// </summary>
    /// <param name="Def">The FactBox definition.</param>
    /// <returns>The created control.</returns>
    protected virtual Control CreateFactBoxControl(ItemFactBoxDef Def)
    {
        try
        {
            ItemFactBoxContext FactBoxContext = CreateFactBoxContext(Def);
            object Data = DataFormContext.DataSource is IFactBoxDataSource
                ? null
                : GetFactBoxData(Def, FactBoxContext);
            ItemFactBoxControl Control = string.IsNullOrWhiteSpace(Def.DesktopControlClassName)
                ? null
                : TypeStore.CreateInstance<ItemFactBoxControl>(Def.DesktopControlClassName);

            if (Control == null)
                return CreateFactBoxMessage("No FactBox control is defined.");

            Control.BindFactBox(FactBoxContext, Data);
            fFactBoxControls.Add(Tuple.Create(Def, Control));
            return Control;
        }
        catch (Exception Ex)
        {
            return CreateFactBoxMessage(Ex.Message);
        }
    }
    /// <summary>
    /// Creates a FactBox message control.
    /// </summary>
    /// <param name="Message">The message text.</param>
    /// <returns>The created message control.</returns>
    protected virtual Control CreateFactBoxMessage(string Message)
    {
        return new TextBlock
        {
            Text = Message ?? string.Empty,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(8)
        };
    }
    /// <summary>
    /// Returns the data produced by a FactBox provider.
    /// </summary>
    /// <param name="Def">The FactBox definition.</param>
    /// <param name="Context">The FactBox context.</param>
    /// <returns>The FactBox data.</returns>
    protected virtual object GetFactBoxData(ItemFactBoxDef Def, ItemFactBoxContext Context)
    {
        ItemFactBoxProvider Provider = Def.CreateProvider();
        return Provider != null ? Provider.GetData(Context) : null;
    }
    /// <summary>
    /// Creates the data for the built-in item information FactBox.
    /// </summary>
    /// <param name="Context">The FactBox context.</param>
    /// <returns>The created data.</returns>
    protected virtual ItemStandardInfoFactBoxData CreateStandardInfoFactBoxData(ItemFactBoxContext Context)
    {
        return new()
        {
            ItemInfo = new ItemInfoFactBoxProvider().GetData(Context) as Dictionary<string, object> ?? new(),
            Structure = new DataModuleStructureFactBoxProvider().GetData(Context) as DataModuleStructureFactBoxData
        };
    }
    /// <summary>
    /// Returns true when the current user may see the built-in item data FactBox.
    /// </summary>
    /// <returns>True when the current user is an administrator.</returns>
    protected virtual bool CanShowDataFactBox()
    {
        AppUser User = Module?.UserContext?.CurrentUser ?? DataFormContext.UserContext?.CurrentUser;
        return User != null && (User.IsAdmin || User.IsGod);
    }
    /// <summary>
    /// Returns the tables displayed by the built-in item data FactBox.
    /// </summary>
    /// <returns>The item tables.</returns>
    protected virtual List<MemTable> GetDataFactBoxTables()
    {
        return DataFormContext.DataSource.ItemTable.GetTreeAsFlatList() ?? [];
    }
    /// <summary>
    /// Binds the item data FactBox grid to a table.
    /// </summary>
    /// <param name="Table">The table.</param>
    protected virtual void BindDataFactBoxGrid(MemTable Table)
    {
        if (fDataFactBoxGrid == null)
            return;

        if (Table == null)
        {
            GroupGridBinder.UnBindGrid(fDataFactBoxGrid);
            return;
        }

        GroupGridBinder.BindGrid(fDataFactBoxGrid, Table.DefaultView, true);
        fDataFactBoxGrid.IsReadOnly = true;
        fDataFactBoxGrid.IsToolBarVisible = false;
        fDataFactBoxGrid.IsGroupPanelVisible = false;
        fDataFactBoxGrid.IsFilterPanelVisible = false;
        fDataFactBoxGrid.IsTotalsSummaryVisible = false;
        fDataFactBoxGrid.AreIdColumnsVisible = true;
    }
    /// <summary>
    /// Refreshes the built-in item data FactBox.
    /// </summary>
    protected virtual void RefreshDataFactBox()
    {
        if (fDataFactBoxTableList == null || fDataFactBoxGrid == null)
            return;

        string TableName = fDataFactBoxTableList.SelectedItem as string;
        MemTable Table = !string.IsNullOrWhiteSpace(TableName) ? GetDataFactBoxTables().FirstOrDefault(Table => Table.TableName.IsSameText(TableName)) : null;
        BindDataFactBoxGrid(Table);
    }
    /// <summary>
    /// Creates the built-in item data FactBox control.
    /// </summary>
    /// <returns>The created control.</returns>
    protected virtual Control CreateDataFactBoxControl()
    {
        List<MemTable> Tables = GetDataFactBoxTables();
        Grid Result = new();
        Result.RowDefinitions.Add(new RowDefinition(new GridLength(120)));
        Result.RowDefinitions.Add(new RowDefinition(new GridLength(1, GridUnitType.Star)));

        fDataFactBoxTableList = new()
        {
            ItemsSource = Tables.Select(Table => Table.TableName).ToList(),
            Margin = new Thickness(4)
        };
        fDataFactBoxTableList.SelectionChanged += (Sender, Args) => RefreshDataFactBox();
        Grid.SetRow(fDataFactBoxTableList, 0);
        Result.Children.Add(fDataFactBoxTableList);

        fDataFactBoxGrid = new()
        {
            AutoGenerateColumns = false,
            IsReadOnly = true,
            IsToolBarVisible = false,
            IsGroupPanelVisible = false,
            IsFilterPanelVisible = false,
            IsTotalsSummaryVisible = false,
            AreIdColumnsVisible = true,
            Margin = new Thickness(4, 0, 4, 4)
        };
        Grid.SetRow(fDataFactBoxGrid, 1);
        Result.Children.Add(fDataFactBoxGrid);

        if (Tables.Count > 0)
            fDataFactBoxTableList.SelectedIndex = 0;

        return Result;
    }
    /// <summary>
    /// Creates the built-in item information FactBox control.
    /// </summary>
    /// <returns>The created control.</returns>
    protected virtual Control CreateStandardInfoFactBoxControl()
    {
        try
        {
            ItemFactBoxContext FactBoxContext = CreateFactBoxContext(null);
            fStandardInfoFactBoxControl = new();
            fStandardInfoFactBoxControl.BindFactBox(FactBoxContext, CreateStandardInfoFactBoxData(FactBoxContext));
            return fStandardInfoFactBoxControl;
        }
        catch (Exception Ex)
        {
            return CreateFactBoxMessage(Ex.Message);
        }
    }
    /// <summary>
    /// Refreshes the built-in item information FactBox.
    /// </summary>
    protected virtual void RefreshStandardInfoFactBox()
    {
        if (fStandardInfoFactBoxControl == null)
            return;

        RefreshLocalFactBox(fStandardInfoFactBoxControl, null);
    }
    /// <summary>
    /// Refreshes one FactBox and restores its control after a successful retry.
    /// </summary>
    void RefreshLocalFactBox(ItemFactBoxControl FactBox, ItemFactBoxDef Def)
    {
        TabItem Tab = fFactBoxTabs?.Items.OfType<TabItem>().FirstOrDefault(Item =>
            Item.Content == FactBox || Item.Content is Control Message && Message.Tag == FactBox);

        try
        {
            ItemFactBoxContext FactBoxContext = CreateFactBoxContext(Def);
            object Data = Def == null
                ? CreateStandardInfoFactBoxData(FactBoxContext)
                : GetFactBoxData(Def, FactBoxContext);
            FactBox.BindFactBox(FactBoxContext, Data);
        }
        catch (Exception Ex)
        {
            if (Tab != null)
            {
                // Keep the original control available for retry without exposing it to Copy FactBox.
                Control Message = CreateFactBoxMessage(Ex.Message);
                Message.Tag = FactBox;
                Tab.Content = Message;
            }
            return;
        }

        if (Tab != null && Tab.Content != FactBox)
        {
            Tab.Content = FactBox;
        }
    }
    /// <summary>
    /// Refreshes all created FactBoxes.
    /// </summary>
    protected virtual void RefreshFactBoxes()
    {
        RefreshStandardInfoFactBox();
        RefreshDataFactBox();
        if (DataFormContext.DataSource is IFactBoxDataSource Source)
        {
            QueueRemoteFactBoxes(Source);
            return;
        }

        foreach (Tuple<ItemFactBoxDef, ItemFactBoxControl> Pair in fFactBoxControls)
        {
            RefreshLocalFactBox(Pair.Item2, Pair.Item1);
        }
    }
    /// <summary>
    /// Loads the remote FactBoxes for the current saved row when the pane is visible.
    /// </summary>
    void QueueRemoteFactBoxes(IFactBoxDataSource Source)
    {
        int Version = ++fRemoteFactBoxVersion;
        DataRow Row = CurrentRow;
        if (Row == null || Row.RowState == DataRowState.Added || Row.RowState == DataRowState.Deleted)
        {
            foreach (Tuple<ItemFactBoxDef, ItemFactBoxControl> Pair in fFactBoxControls)
            {
                Pair.Item2.BindFactBox(CreateFactBoxContext(Pair.Item1), null);
            }

            return;
        }

        // Copy FactBox is available even when the pane is hidden.
        foreach (Tuple<ItemFactBoxDef, ItemFactBoxControl> Pair in fFactBoxControls)
        {
            if (!ReferenceEquals(Pair.Item2.Context?.Row, Row))
            {
                Pair.Item2.BindFactBox(CreateFactBoxContext(Pair.Item1), null);
            }
        }

        if (!FactBoxPaneVisible || fFactBoxControls.Count == 0)
        {
            return;
        }

        object Id = Row[ModuleDef.Table.KeyField];
        Ui.Post(async () =>
        {
            if (Version != fRemoteFactBoxVersion)
            {
                return;
            }

            try
            {
                List<JsonItemFactBox> Packets = await Source.LoadFactBoxesAsync(Id);
                if (Version != fRemoteFactBoxVersion || !FactBoxPaneVisible || !ReferenceEquals(Row, CurrentRow))
                {
                    return;
                }

                foreach (Tuple<ItemFactBoxDef, ItemFactBoxControl> Pair in fFactBoxControls)
                {
                    JsonItemFactBox Packet = Packets.Find(Value => Value.Name.IsSameText(Pair.Item1.Name));
                    ItemFactBoxContext FactBoxContext = CreateFactBoxContext(Pair.Item1);
                    if (Packet?.Data is JsonElement Element)
                    {
                        Pair.Item2.BindRemoteFactBox(FactBoxContext, Element);
                    }
                    else
                    {
                        Pair.Item2.BindFactBox(FactBoxContext, null);
                    }
                }
            }
            catch (Exception Error)
            {
                if (Version == fRemoteFactBoxVersion)
                {
                    LogBox.AppendLine($"FactBox: {Error.Message}");
                }
            }
        });
    }
    /// <summary>
    /// Creates a tab for a FactBox definition.
    /// </summary>
    /// <param name="Def">The FactBox definition.</param>
    /// <returns>The created tab item.</returns>
    protected virtual TabItem CreateFactBoxTab(ItemFactBoxDef Def)
    {
        return new TabItem
        {
            Header = Def.Title,
            Content = CreateFactBoxControl(Def)
        };
    }
    /// <summary>
    /// Creates the tab control hosting the FactBoxes.
    /// </summary>
    /// <param name="FactBoxes">The FactBox definitions.</param>
    /// <returns>The created tab control.</returns>
    protected virtual TabControl CreateFactBoxTabs(List<ItemFactBoxDef> FactBoxes)
    {
        fFactBoxTabs = new();
        fFactBoxTabs.Items.Add(new TabItem
        {
            Header = "Info",
            Content = CreateStandardInfoFactBoxControl()
        });
        if (CanShowDataFactBox())
        {
            fFactBoxTabs.Items.Add(new TabItem
            {
                Header = "Data",
                Content = CreateDataFactBoxControl()
            });
        }
        if (FactBoxes != null)
        {
            foreach (ItemFactBoxDef Def in FactBoxes)
            {
                if (Def.Name.IsSameText("Structure")
                    && Def.ProviderClassName.IsSameText(typeof(DataModuleStructureFactBoxProvider).FullName))
                {
                    continue;
                }

                fFactBoxTabs.Items.Add(CreateFactBoxTab(Def));
            }
        }
        return fFactBoxTabs;
    }
    /// <summary>
    /// Creates the right-side FactBox pane.
    /// </summary>
    /// <param name="FactBoxes">The FactBox definitions.</param>
    /// <returns>The created pane.</returns>
    protected virtual Border CreateFactBoxPane(List<ItemFactBoxDef> FactBoxes)
    {
        fFactBoxPane = new()
        {
            MinWidth = 220,
            BorderThickness = new Thickness(1, 0, 0, 0),
            Child = CreateFactBoxTabs(FactBoxes)
        };
        fFactBoxPane.Bind(Border.BorderBrushProperty, new Avalonia.Markup.Xaml.MarkupExtensions.DynamicResourceExtension("SystemControlForegroundBaseMediumLowBrush"));
        return fFactBoxPane;
    }
    /// <summary>
    /// Creates the item page root content.
    /// </summary>
    /// <param name="MainContent">The main item page content.</param>
    /// <param name="FactBoxes">The visible FactBox definitions.</param>
    /// <returns>The created root content.</returns>
    protected virtual Control CreateItemPageRoot(Control MainContent, List<ItemFactBoxDef> FactBoxes)
    {
        Grid Result = new();
        Result.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        fFactBoxSplitterColumn = new ColumnDefinition(new GridLength(0));
        fFactBoxColumn = new ColumnDefinition(new GridLength(0));
        Result.ColumnDefinitions.Add(fFactBoxSplitterColumn);
        Result.ColumnDefinitions.Add(fFactBoxColumn);

        Grid.SetColumn(MainContent, 0);
        Result.Children.Add(MainContent);

        fFactBoxSplitter = new()
        {
            Width = 4,
            ResizeDirection = GridResizeDirection.Columns
        };
        Grid.SetColumn(fFactBoxSplitter, 1);
        Result.Children.Add(fFactBoxSplitter);

        Border Pane = CreateFactBoxPane(FactBoxes);
        Grid.SetColumn(Pane, 2);
        Result.Children.Add(Pane);
        FactBoxPaneVisible = false;
        return Result;
    }

    /// <summary>
    /// Creates a field editor.
    /// </summary>
    /// <param name="Field">The field definition.</param>
    /// <param name="Binder">The item binder.</param>
    /// <returns>The created editor control.</returns>
    protected virtual Control CreateEditor(FieldDef Field, ItemBinder Binder)
    {
        Control Result;
        DataColumn DataColumn = Binder.TableInfo.Table.FindColumn(Field.Name);
        
        if (!string.IsNullOrWhiteSpace(Field.Locator))
        {
            LocatorBox LocatorBox = new();
            if (Context.DetailReferences != null)
            {
                LocatorBox.RemoteSearchAsync = Request => Context.DetailReferences.SearchLocatorAsync(Field, Request);
            }

            ControlBinding Binding = Binder.Bind(LocatorBox, Field);
            if (!Field.IsReadOnly && !Field.IsReadOnlyUI)
            {
                // context menu for lookup combo boxes and locator box controls.
                ReferenceContextMenu RefMenu = FormDef.CreateReferenceContextMenu();
                RefMenu.Initialize(this, Binding);
            }
            Result = LocatorBox;
        }
        else if (Field.IsLookup)
        {
            ComboBox Box = new();
            ControlBinding Binding;
            if (Context.DetailReferences == null)
            {
                Binding = Binder.BindLookup(Box, Field.Name, DataColumn, Field);
            }
            else
            {
                LookupSource Source = Context.DetailReferences.GetLookup(Field);
                Binding = ControlBindingHelper.BindLookup(Binder.RowProvider, Box, Field.Name, DataColumn,
                    Field.LookupSource, Field, Context.RegistryFinder, Source);
                Binder.Bindings.Add(Binding);
            }
            if (!Field.IsReadOnly && !Field.IsReadOnlyUI)
            {
                // context menu for lookup combo boxes and locator box controls.
                ReferenceContextMenu RefMenu = FormDef.CreateReferenceContextMenu();
                RefMenu.Initialize(this, Binding);
            }
   
            Result = Box;
        }
        else if (Field.IsDateTime && Field.DateTimeDisplayMode != DateTimeDisplayMode.Default)
        {
            bool IsReadOnly = DataForm.IsReadOnlyForm || Field.IsReadOnly || Field.IsReadOnlyUI || DataColumn?.ReadOnly == true;
            ControlBinding Binding = ControlBindingHelper.BindDateParts(Binder.RowProvider, Field, DataColumn, IsReadOnly);
            Binder.Bindings.Add(Binding);
            Result = Binding.Control;
        }
        else if (Field.IsDateTime && (DataForm.IsReadOnlyForm || Field.IsReadOnly || Field.IsReadOnlyUI || DataColumn?.ReadOnly == true))
        {
            TextBox Box = new() { Classes = { "ReadOnlyDate" } };
            Binder.Bind(Box, Field.Name, DataColumn, Field);
            Box.IsReadOnly = true;
            Result = Box;
        }
        else if (Field.DataType == DataFieldType.DateTime)
        {
            ControlBinding Binding = ControlBindingHelper.BindDateTime(Binder.RowProvider, Field, DataColumn);
            Binder.Bindings.Add(Binding);
            Result = Binding.Control;
        }
        else if (Field.IsDateTime)
        {
            CalendarDatePicker Box = new()
            {
                SelectedDateFormat = CalendarDatePickerFormat.Custom,
                CustomDateFormatString = "yyyy-MM-dd"
            };
            Binder.Bind(Box, Field.Name, DataColumn, Field);
            Result = Box;
        }
        else
        {
            TextBox Box = new();
            if (Field.IsNumeric)
            {
                Box.TextAlignment = TextAlignment.Right;
                Binder.Bind(Box, Field.Name, DataColumn, Field);
            }
            else if (Field.IsMemo)
            {
                Binder.BindMemo(Box, Field.Name, DataColumn, Field);
                Box.AcceptsReturn = true;
                Box.TextWrapping = TextWrapping.Wrap;
                Box.MinHeight = Ui.Settings.FormMemoRowCount * 24;
            }
            else
            {
                Binder.Bind(Box, Field.Name, DataColumn, Field);
            }
            Result = Box;
        }
        if (Module?.ModuleDef is ModuleDef Definition
            && ReferenceEquals(Field.TableDef, Definition.Table)
            && !string.IsNullOrWhiteSpace(Definition.CodeProvider)
            && Field.Name.IsSameText(Definition.CodeFieldName))
            Result.Classes.Add("CodeProvider");
        Result.HorizontalAlignment = HorizontalAlignment.Stretch;
        Result.Margin = new Thickness(0, 0, 0, 6);
        return Result;
    }
    
    // ● IReferenceContextMenuHost related
    /// <summary>
    /// Returns true when a reference command produced a successful form result.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>True if the reference command succeeded; otherwise, false.</returns>
    protected virtual bool IsSuccessfulReferenceResult(ReferenceMenuCommandContext Context) => Context?.FormContext != null && Context.FormContext.Result;
    /// <summary>
    /// Reloads a reference lookup source.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    protected virtual void ReloadReferenceLookup(ReferenceMenuCommandContext Context)
    {
        if (Context.Binding.LookupSource == null)
            return;

        LookupSource LookupSource = Context.Binding.LookupSource.LookupDef.Create();
        List<LookupItem> List = LookupSource.GetList();
        Context.Binding.LookupSource = LookupSource;
        if (Context.Binding is GroupGridColumnBinding)
        {
            RefreshReferenceBinding(Context);
            return;
        }

        if (Context.Binding is ControlBinding ControlBinding && ControlBinding.Control is ComboBox ComboBox)
        {
            ControlBinding.IsRefreshing = true;
            try
            {
                ComboBox.SelectedItem = null;
                ComboBox.SelectedIndex = -1;
                ComboBox.ItemsSource = List;
            }
            finally
            {
                ControlBinding.IsRefreshing = false;
            }
        }
    }
    /// <summary>
    /// Refreshes a reference binding.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    protected virtual void RefreshReferenceBinding(ReferenceMenuCommandContext Context)
    {
        if (Context.Binding is ControlBinding ControlBinding)
        {
            ControlBindingHelper.Refresh(Context.Binding.Table, ControlBinding);
            return;
        }

        if (Context.Caller is not GroupGrid Grid || Context.Binding is not GroupGridColumnBinding || Context.Binding.Table == null)
            return;

        Grid.InvalidateVisual();
    }
    /// <summary>
    /// Sets a reference value to the bound row.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <param name="Value">The reference value.</param>
    protected virtual void SetReferenceValue(ReferenceMenuCommandContext Context, object Value)
    {
        if (Context.Binding?.Table?.CurrentRow == null || string.IsNullOrWhiteSpace(Context.Binding.FieldName))
            return;

        if (ControlBindingHelper.IsEmpty(Value) && !ControlBindingHelper.CanClear(Context.Binding.DataColumn, Context.Binding.FieldDef))
        {
            return;
        }

        if (Context.Binding.LocatorDef != null)
        {
            LocatorMapper Mapper = new();
            if (Sys.IsNull(Value))
            {
                Mapper.Apply(Context.Binding.LocatorMapPlan, null, Context.Binding.Table.CurrentRow);
            }
            else
            {
                LocatorRequest Request = new()
                {
                    Context = LocatorContext.FromRow(Context.Binding.LocatorDef, Context.Binding.Table.CurrentRow),
                    KeyValue = Value,
                    IsMultiRow = false,
                };
                LocatorResult Result = Locators.Execute(Context.Binding.LocatorDef, Request);
                using (MemTable tblMatches = Result.Table)
                {
                    if (Result.HasSingleResult)
                    {
                        Mapper.Apply(Context.Binding.LocatorMapPlan, tblMatches.Rows[0], Context.Binding.Table.CurrentRow);
                    }
                    else if (Context.Binding.LocatorDef.Parameters.Count == 0)
                    {
                        Context.Binding.Table.CurrentRow[Context.Binding.FieldName] = Value;
                    }
                    else
                    {
                        throw new InvalidOperationException(Result.Message ?? "The selected reference was not found.");
                    }
                }
            }

            RefreshReferenceBinding(Context);
            return;
        }

        if (Context.Binding is GroupGridColumnBinding && Context.Binding.Table.CurrentRowView != null)
        {
            Context.Binding.Table.CurrentRowView.BeginEdit();
            Context.Binding.Table.CurrentRowView[Context.Binding.FieldName] = Sys.IsNull(Value) ? DBNull.Value : Value;
        }
        else
        {
            Context.Binding.Table.CurrentRow[Context.Binding.FieldName] = Sys.IsNull(Value) ? DBNull.Value : Value;
        }
        RefreshReferenceBinding(Context);
    }
 
    // ● binding
    /// <summary>
    /// Refreshes all binders.
    /// </summary>
    public virtual void Refresh()
    {
        foreach (ItemBinder Binder in Binders)
            Binder.Refresh();
        RefreshFactBoxes();
    }
    /// <summary>
    /// Captures the current selection of all detail grids.
    /// </summary>
    /// <returns>The captured detail grid selections.</returns>
    public virtual Dictionary<GroupGrid, Tuple<int, GroupGridColumn>> CaptureDetailGridSelection()
    {
        Dictionary<GroupGrid, Tuple<int, GroupGridColumn>> Result = new();

        foreach (UiDetailTableInfo DetailInfo in Context.TopTableUiInfo.DetailList)
        {
            if (DetailInfo.Grid == null || DetailInfo.Grid.CurrentRowIndex < 0)
                continue;

            Result[DetailInfo.Grid] = Tuple.Create(DetailInfo.Grid.CurrentRowIndex, DetailInfo.Grid.CurrentCell.Column);
        }

        return Result;
    }
    /// <summary>
    /// Restores the selection of all detail grids.
    /// </summary>
    /// <param name="Selections">The captured detail grid selections.</param>
    public virtual void RestoreDetailGridSelection(Dictionary<GroupGrid, Tuple<int, GroupGridColumn>> Selections)
    {
        if (Selections == null || Selections.Count == 0)
            return;

        Ui.Post(() => Ui.Post(() =>
        {
            foreach (KeyValuePair<GroupGrid, Tuple<int, GroupGridColumn>> Pair in Selections)
            {
                GroupGrid Grid = Pair.Key;
                int Index = Pair.Value.Item1;
                GroupGridColumn Column = Pair.Value.Item2;
                if (Grid == null || Index < 0)
                    continue;

                GroupGridColumn TargetColumn = Column ?? Grid.GetVisibleValueColumns().FirstOrDefault();
                if (TargetColumn != null)
                    Grid.SetCurrentCell(Index, TargetColumn);
                Grid.SelectCurrentCell();
                Grid.ScrollToRow(Index);
            }
        }));
    }
    /// <summary>
    /// Applies the visibility of detail grid columns ending with ID.
    /// </summary>
    /// <param name="Value">True to show ID columns; otherwise, false.</param>
    public virtual void ApplyIdColumnsVisible(bool Value)
    {
        foreach (UiDetailTableInfo DetailInfo in Context.TopTableUiInfo.DetailList)
        {
            if (DetailInfo.Grid == null)
                continue;

            List<GroupGridColumnBinding> List = DetailInfo.Grid.GetInfoList();
            foreach (GroupGridColumnBinding CI in List)
            {
                if (CI.IsPlainId)
                    DetailInfo.Grid.SetColumnVisible(CI.GridColumn, Value);
            }
        }
    }
    /// <summary>
    /// Returns the text of the current item's FactBox tabs and the tables available in the Data tab.
    /// </summary>
    public virtual string GetFactBoxText()
    {
        if (fFactBoxTabs == null)
            return string.Empty;

        StringBuilder Text = new();
        foreach (TabItem Tab in fFactBoxTabs.Items.OfType<TabItem>())
        {
            if (!Tab.IsVisible || Tab.Content is not Control Content)
                continue;

            if (Content is ItemFactBoxControl FactBox)
            {
                // CurrentRowChanged handlers can copy before RefreshFactBoxes runs.
                if (!ReferenceEquals(FactBox.Context?.Row, CurrentRow))
                {
                    continue;
                }

                string Section = FactBox.GetClipboardText();
                if (!string.IsNullOrWhiteSpace(Section))
                    Text.AppendLine(Convert.ToString(Tab.Header)).AppendLine(Section).AppendLine();
            }
            else if (Equals(Tab.Header, "Data") && fDataFactBoxGrid != null && CanShowDataFactBox())
            {
                Text.AppendLine("Data");
                foreach (MemTable Table in GetDataFactBoxTables())
                    Text.AppendLine(Table.TableName).AppendLine(FactBoxText.FormatTable(Table)).AppendLine();
            }
        }
        return Text.ToString().TrimEnd();
    }
    /// <summary>
    /// Toggles the FactBox pane.
    /// </summary>
    public virtual void ToggleFactBoxPane()
    {
        FactBoxPaneVisible = Ui.Settings.ShowDataFormFactBoxPane && !FactBoxPaneVisible;
    }
    /// <summary>
    /// Sets the data-bound controls and detail grids to read-only or restores their field-defined state.
    /// </summary>
    /// <param name="Value">True to force read-only.</param>
    public virtual void SetReadOnly(bool Value)
    {
        fIsReadOnly = Value;

        foreach (ItemBinder Binder in Binders)
        {
            foreach (ControlBinding Binding in Binder.Bindings)
                SetControlReadOnly(Binding, Value);
        }

        foreach (UiDetailTableInfo DetailInfo in Context.TopTableUiInfo.DetailList)
            SetGridReadOnly(DetailInfo, Value);
    }

    // ● constructors
    /// <summary>
    /// Constructor.
    /// </summary>
    public ItemPage()
    {
        Context = new();
        Context.GridHandler = this;
    }

    // ● public methods
    /// <summary>
    /// Binds this instance.
    /// </summary>
    public virtual void Bind() => Bind(Ui.Settings.FormColumnCount);
    /// <summary>
    /// Binds this instance.
    /// </summary>
    /// <param name="ColumnCount">The editor column count.</param>
    public virtual void Bind(int ColumnCount)
    {
        if (IsBindingDone)
            throw new TripousDesktopException($"{this.GetType().FullName} data binding is already done.");
        
        Context.RegistryFinder = DataFormContext.RegistryFinder;
        ItemBinder.RegistryFinder = Context.RegistryFinder;
        Context.CreateEditorFunc = CreateEditor;
 
        ItemBinder.CurrentRowChanging += (s, ea) => CurrentRowChanging?.Invoke(this, EventArgs.Empty);
        ItemBinder.CurrentRowChanged += (s, ea) =>
        {
            CurrentRowChanged?.Invoke(this, EventArgs.Empty);
            RefreshFactBoxes();
        };
 
        Context.ColumnCount = ColumnCount;
        if (Context.TopTableUiInfo.DetailList.Count == 0)
        {
            ScrollViewer ScrollViewer = UiFactory.CreateScrollViewer();
            StackPanel Root = UiFactory.CreateStackPanel();
            ScrollViewer.Content = Root;
            Content = CreateItemPageRoot(ScrollViewer, GetVisibleFactBoxes());
            Context.ParentControl = Root;
            UiItemPage.CreateSinglePageLayout(Context);
        }
        else
        {
            Grid Root = new()
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            Content = CreateItemPageRoot(Root, GetVisibleFactBoxes());
            Context.ParentControl = Root;
            UiItemPage.CreateTabbedTopLayout(Context);
        }

        if (DataForm.IsReadOnlyForm)
            SetReadOnly(true);

        IsBindingDone = true;
    }

    // ● IReferenceContextMenuHost implementation
    /// <summary>
    /// Returns true when a reference context menu can open.
    /// </summary>
    /// <param name="RefContextMenu">The reference context menu.</param>
    /// <returns>True if the context menu can open; otherwise, false.</returns>
    public virtual bool CanOpenRefContextMenu(ReferenceContextMenu RefContextMenu)
    {
        if (IsReadOnly)
            return false;

        bool Result = RefContextMenu.Binding.FieldDef.IsReadOnlyEdit? DataForm.FormState == DataFormState.Insert : true;
        return Result;
    }
    /// <summary>
    /// Resolves the reference module only when the session user may access both target definitions.
    /// </summary>
    ModuleDef FindAccessibleReferenceModule(ReferenceMenuCommandContext Command)
    {
        if (string.IsNullOrWhiteSpace(Command.FormName))
        {
            return null;
        }

        IRegistryItemFinder Finder = DataFormContext.RegistryFinder;
        FormDef Form = Finder.FindForm(Command.FormName);
        UserContext Session = Module != null ? Module.UserContext : DataFormContext.UserContext;
        AppUser User = Session?.CurrentUser;
        if (Form == null || !Form.CanAccess(User)
            || (Form.IsReadOnly && Command.ActionType is ReferenceMenuActionType.Add or ReferenceMenuActionType.Edit))
        {
            return null;
        }

        ModuleDef Target = Finder.FindModule(Form.Module);
        return Target?.CanAccess(User) == true ? Target : null;
    }
    /// <summary>
    /// Returns true when a reference menu command can execute.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>True if the command can execute; otherwise, false.</returns>
    public virtual bool CanExecute(ReferenceMenuCommandContext Context)
    {
        if (IsReadOnly || Context?.Binding == null ||
            !ReferenceMenuCommandContext.IsAllowed(Context.Binding.LocatorDef, Context.ActionType))
        {
            return false;
        }

        if (Context.ActionType == ReferenceMenuActionType.Clear
            && !ControlBindingHelper.CanClear(Context.Binding.DataColumn, Context.Binding.FieldDef))
        {
            return false;
        }

        if (Context.ActionType is ReferenceMenuActionType.ShowList or ReferenceMenuActionType.View
            or ReferenceMenuActionType.Edit or ReferenceMenuActionType.Add)
        {
            if (FindAccessibleReferenceModule(Context) == null)
            {
                return false;
            }
        }

        if (this.Context.DetailReferences != null)
        {
            if (!DataForm.IsEnabled || !DataForm.FormState.In(DataFormState.Insert | DataFormState.Edit))
            {
                return false;
            }

            if (Context.ActionType == ReferenceMenuActionType.Reload)
            {
                return Context.Binding.LookupSource != null
                    && (Context.Binding is GroupGridColumnBinding { GridColumn: GroupGridLookupColumn }
                        || Context.Binding is ControlBinding { Control: ComboBox });
            }

            if (Context.ActionType is ReferenceMenuActionType.ShowList or ReferenceMenuActionType.View or ReferenceMenuActionType.Edit or ReferenceMenuActionType.Add)
            {
                return (Context.Binding.LookupSource != null || Context.Binding.LocatorDef != null)
                    && DataFormContext.ReferenceDataSourceFactory != null
                    && (Context.ActionType is not (ReferenceMenuActionType.Edit or ReferenceMenuActionType.View) || !Sys.IsNull(Context.RowId));
            }

            return Context.ActionType == ReferenceMenuActionType.Clear
                && Context.Binding.FieldDef?.IsRequired == false
                && Context.Binding.Table?.CurrentRow != null;
        }

        switch (Context.ActionType)
        {
            case ReferenceMenuActionType.ShowList:
            case ReferenceMenuActionType.Add:
                return true;
            case ReferenceMenuActionType.Reload:
                return Context.Binding.LookupSource != null;
            case ReferenceMenuActionType.View:
            case ReferenceMenuActionType.Edit:
                return !Sys.IsNull(Context.RowId);
            case ReferenceMenuActionType.Clear:
                return DataForm.FormState.In(DataFormState.Insert | DataFormState.Edit);
        }

        return false;
    }
    /// <summary>
    /// Executes a reference menu command.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>The command result.</returns>
    public virtual object Execute(ReferenceMenuCommandContext Context)
    {
        if (!CanExecute(Context))
            return null;

        switch (Context.ActionType)
        {
            case ReferenceMenuActionType.ShowList:
                return ExecuteReferenceShowList(Context);
            case ReferenceMenuActionType.Reload:
                return ExecuteReferenceReload(Context);
            case ReferenceMenuActionType.View:
                return ExecuteReferenceView(Context);
            case ReferenceMenuActionType.Edit:
                return ExecuteReferenceEdit(Context);
            case ReferenceMenuActionType.Add:
                return ExecuteReferenceAdd(Context);
            case ReferenceMenuActionType.Clear:
                return ExecuteReferenceClear(Context);
        }

        return null;
    }

    // ● IReferenceContextMenuHost related
    /// <summary>
    /// Captures the destination before a dialog or remote request yields to the UI thread.
    /// </summary>
    Func<bool> CaptureReferenceTarget(ReferenceMenuCommandContext Command)
    {
        TripousBinding Binding = Command.Binding;
        MemTable Table = Binding.Table;
        DataRow Row = Table?.CurrentRow;
        DataColumn Column = Binding.DataColumn;
        string FieldName = Binding.FieldName;
        FieldDef Field = Binding.FieldDef;
        var Source = Context.DetailReferences;
        var Form = DataForm;
        Control Editor = (Binding as ControlBinding)?.Control;
        ItemBinder Binder = Binding is ControlBinding ControlBinding
            ? Binders.FirstOrDefault(Item => Item.Bindings.Contains(ControlBinding))
            : null;

        // A grid menu can be opened by the in-place editor's button.
        GroupGrid Grid = Binding is GroupGridColumnBinding Cell
            ? this.GetVisualDescendants().OfType<GroupGrid>().FirstOrDefault(Item => Item.Columns.Contains(Cell.GridColumn))
            : null;
        var Adapter = Grid?.DataAdapter;

        return () =>
        {
            if (Form == null || DataForm != Form || Form.ItemPage != this || Context.DetailReferences != Source
                || !Form.IsVisualAncestorOf(this) || !this.IsAttachedToVisualTree() || !IsEffectivelyVisible
                || !IsEffectivelyEnabled || !Form.FormState.In(DataFormState.Insert | DataFormState.Edit)
                || Command.Binding != Binding || Binding.DataColumn != Column || Binding.Table != Table
                || Binding.FieldName != FieldName || Binding.FieldDef != Field
                || Row == null || Row.RowState is DataRowState.Deleted or DataRowState.Detached
                || Table.CurrentRow != Row || IsBindingReadOnly(Binding) || !CanExecute(Command))
            {
                return false;
            }

            if (Binding is ControlBinding Target)
            {
                return Binder != null && Binders.Contains(Binder) && Binder.RowProvider == Table
                    && Binder.Bindings.Contains(Target) && Editor != null && Target.Control == Editor
                    && this.IsVisualAncestorOf(Editor) && Editor.IsEffectivelyEnabled
                    && Editor is not LocatorBox { IsReadOnly: true };
            }

            return Binding is GroupGridColumnBinding Detail && Grid != null && this.IsVisualAncestorOf(Grid)
                && Grid.DataAdapter == Adapter && Grid.ItemsSource == Table.DataView
                && Grid.IsEffectivelyEnabled && Grid.IsEffectivelyVisible && !Grid.IsReadOnly
                && Grid.Columns.Contains(Detail.GridColumn) && Detail.GridColumn.GetInfo() == Detail
                && !Detail.GridColumn.IsReadOnly && Grid.CurrentRow is DataRowView Current && Current.Row == Row;
        };
    }
    /// <summary>
    /// Executes the Show List reference command.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>The data form context.</returns>
    public virtual async Task<DataFormContext> ExecuteReferenceShowList(ReferenceMenuCommandContext Context)
    {
        if (this.Context.DetailReferences != null)
        {
            return await ExecuteRemoteReferenceAsync(Context, DataFormAction.List);
        }

        Func<bool> CanApply = CaptureReferenceTarget(Context);
        Context.FormContext = await ShowLocalReferenceFormAsync(Context, DataFormAction.List, null);
        if (IsSuccessfulReferenceResult(Context) && CanApply())
        {
            SetReferenceValue(Context, Context.FormContext.ResultData);
        }
        return Context.FormContext;
    }
    /// <summary>
    /// Executes the Reload reference command.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>The command result.</returns>
    public virtual object ExecuteReferenceReload(ReferenceMenuCommandContext Context)
    {
        if (this.Context.DetailReferences != null)
        {
            return ReloadRemoteReferenceAsync(Context);
        }

        ReloadReferenceLookup(Context);
        RefreshReferenceBinding(Context);
        return null;
    }
    /// <summary>
    /// Restores the form before checking whether the reference command is still enabled.
    /// </summary>
    async Task<T> LoadReferenceAsync<T>(Func<Task<T>> Load)
    {
        DataForm Form = DataForm;
        bool WasEnabled = Form.IsEnabled;
        Form.IsEnabled = false;
        try
        {
            return await Load();
        }
        finally
        {
            Form.IsEnabled = WasEnabled;
        }
    }
    /// <summary>
    /// Replaces the lookup choices after an API reload succeeds.
    /// </summary>
    /// <returns>True if the choices were refreshed for the original target.</returns>
    async Task<bool> ReloadRemoteReferenceAsync(ReferenceMenuCommandContext Command, Func<bool> CanApply = null)
    {
        var Binding = Command.Binding;
        try
        {
            LookupSource Lookup = await LoadReferenceAsync(() => Context.DetailReferences.ReloadLookupAsync(Binding.FieldDef));
            if (CanApply != null && !CanApply())
            {
                return false;
            }

            Binding.LookupSource = Lookup;
            if (Binding is GroupGridColumnBinding { GridColumn: GroupGridLookupColumn Column })
            {
                Column.LookupItemsSource = Lookup.GetList();
            }
            else if (Binding is ControlBinding { Control: ComboBox Box } ControlBinding)
            {
                ControlBinding.IsRefreshing = true;
                try
                {
                    Box.ItemsSource = Lookup.GetList();
                }
                finally
                {
                    ControlBinding.IsRefreshing = false;
                }
            }
            RefreshReferenceBinding(Command);
            return true;
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error, Command.Caller);
            return false;
        }
    }
    /// <summary>
    /// Opens the referenced row for viewing without changing the reference.
    /// </summary>
    /// <param name="Context">The View reference command context.</param>
    /// <returns>The read-only form context, or null if viewing is unavailable.</returns>
    public virtual Task<DataFormContext> ExecuteReferenceView(ReferenceMenuCommandContext Context)
    {
        if (Context?.ActionType != ReferenceMenuActionType.View ||
            !ReferenceMenuCommandContext.IsAllowed(Context.Binding?.LocatorDef, Context.ActionType))
        {
            return Task.FromResult<DataFormContext>(null);
        }

        return this.Context.DetailReferences != null
            ? ExecuteRemoteReferenceAsync(Context, DataFormAction.Edit)
            : ShowLocalReferenceFormAsync(Context, DataFormAction.Edit, Context.RowId);
    }
    /// <summary>
    /// Executes the Edit reference command.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>The data form context.</returns>
    public virtual async Task<DataFormContext> ExecuteReferenceEdit(ReferenceMenuCommandContext Context)
    {
        if (this.Context.DetailReferences != null)
        {
            return await ExecuteRemoteReferenceAsync(Context, DataFormAction.Edit);
        }

        return await ExecuteLocalReferenceChangeAsync(Context, DataFormAction.Edit);
    }
    /// <summary>
    /// Executes the Add reference command.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>The data form context.</returns>
    public virtual async Task<DataFormContext> ExecuteReferenceAdd(ReferenceMenuCommandContext Context)
    {
        if (this.Context.DetailReferences != null)
        {
            return await ExecuteRemoteReferenceAsync(Context, DataFormAction.Insert);
        }

        return await ExecuteLocalReferenceChangeAsync(Context, DataFormAction.Insert);
    }
    /// <summary>
    /// Reloads the choices after a local edit or insertion and applies the result to the original target.
    /// </summary>
    async Task<DataFormContext> ExecuteLocalReferenceChangeAsync(ReferenceMenuCommandContext Command, DataFormAction Action)
    {
        Func<bool> CanApply = CaptureReferenceTarget(Command);
        object RowId = Action == DataFormAction.Edit ? Command.RowId : null;
        Command.FormContext = await ShowLocalReferenceFormAsync(Command, Action, RowId);
        if (IsSuccessfulReferenceResult(Command) && CanApply())
        {
            ReloadReferenceLookup(Command);
            if (CanApply())
            {
                SetReferenceValue(Command, Command.FormContext.ResultData);
            }
        }
        return Command.FormContext;
    }
    /// <summary>
    /// Opens a direct reference form using the parent form's session definitions.
    /// </summary>
    async Task<DataFormContext> ShowLocalReferenceFormAsync(ReferenceMenuCommandContext Command, DataFormAction Action, object RowId)
    {
        ModuleDef ModuleDefinition = FindAccessibleReferenceModule(Command);
        if (ModuleDefinition == null)
        {
            return null;
        }
        DataModule Source = ModuleDefinition.Create(Module?.UserContext);
        DataFormContext Dialog = DataFormContext.CreateWithDataSource(Command.FormName, Source, Command.Caller, DataFormContext.RegistryFinder);
        Dialog.StartAction = Action;
        Dialog.RowId = RowId;
        ApplyLocatorFormActions(Command, Dialog);
        return await AppFormDialog.ShowModalDataForm(Dialog);
    }
    /// <summary>
    /// Opens a registered remote reference form and applies its accepted result.
    /// </summary>
    async Task<DataFormContext> ExecuteRemoteReferenceAsync(ReferenceMenuCommandContext Command, DataFormAction StartAction)
    {
        if (FindAccessibleReferenceModule(Command) == null)
        {
            return null;
        }
        Func<bool> CanApply = CaptureReferenceTarget(Command);
        IDataModule Source = await DataFormContext.ReferenceDataSourceFactory(Command.FormName);
        if (!CanApply())
        {
            return null;
        }

        DataFormContext Dialog = DataFormContext.CreateWithDataSource(Command.FormName, Source, Command.Caller, DataFormContext.RegistryFinder);
        Dialog.StartAction = StartAction;
        Dialog.RowId = Command.RowId;
        ApplyLocatorFormActions(Command, Dialog);
        Dialog.UserContext = DataFormContext.UserContext;
        Dialog.ReferenceDataSourceFactory = DataFormContext.ReferenceDataSourceFactory;
        Command.FormContext = await AppFormDialog.ShowModalDataForm(Dialog);
        if (Command.ActionType != ReferenceMenuActionType.View && IsSuccessfulReferenceResult(Command) && CanApply())
        {
            object Value = Command.FormContext.ResultData;
            if (Command.Binding.LocatorDef != null)
            {
                await ApplyRemoteLocatorSelectionAsync(Command, Value, CanApply);
            }
            else
            {
                if (StartAction != DataFormAction.List || Source.LastCommittedId != null)
                {
                    if (!await ReloadRemoteReferenceAsync(Command, CanApply))
                    {
                        return Command.FormContext;
                    }
                }

                if (CanApply())
                {
                    SetReferenceValue(Command, Value);
                }
            }
        }

        return Command.FormContext;
    }
    /// <summary>
    /// Applies locator restrictions to the opened reference form.
    /// </summary>
    static void ApplyLocatorFormActions(ReferenceMenuCommandContext Command, DataFormContext Dialog)
    {
        if (Command.Binding.LocatorDef is not LocatorDef Locator)
        {
            return;
        }

        if (!Locator.AllowedActions.HasFlag(LocatorActions.Add))
        {
            Dialog.InvalidActions |= DataFormAction.Insert;
        }
        if (!Locator.AllowedActions.HasFlag(LocatorActions.Edit))
        {
            Dialog.InvalidActions |= DataFormAction.Delete;
            if (!Locator.AllowedActions.HasFlag(LocatorActions.View) ||
                Locator.AllowedActions.HasFlag(LocatorActions.Add))
            {
                if (Command.ActionType != ReferenceMenuActionType.View)
                {
                    Dialog.InvalidActions |= DataFormAction.Edit;
                }
            }
        }

        Dialog.ForceReadOnly = Command.ActionType == ReferenceMenuActionType.View ||
            (Command.ActionType == ReferenceMenuActionType.ShowList &&
             (Locator.AllowedActions & (LocatorActions.Edit | LocatorActions.Add)) == LocatorActions.None);
    }

    /// <summary>
    /// Resolves an accepted locator choice and updates the reference and its display fields.
    /// </summary>
    async Task ApplyRemoteLocatorSelectionAsync(ReferenceMenuCommandContext Command, object Value, Func<bool> CanApply)
    {
        DataRow Target = Command.Binding.Table?.CurrentRow;
        if (Target == null || Sys.IsNull(Value))
        {
            return;
        }

        try
        {
            LocatorRequest Request = new()
            {
                Context = LocatorContext.FromRow(Command.Binding.LocatorDef, Target),
                KeyValue = Value
            };
            LocatorResult Result = await LoadReferenceAsync(() => Context.DetailReferences.SearchLocatorAsync(Command.Binding.FieldDef, Request));
            using (MemTable tblMatches = Result.Table)
            {
                if (!CanApply() || !Request.Context.Matches(Command.Binding.LocatorDef, Target))
                {
                    return;
                }
                if (!Result.HasSingleResult)
                {
                    throw new InvalidOperationException(Result.Message ?? "The selected reference was not found.");
                }

                new LocatorMapper().Apply(Command.Binding.LocatorMapPlan, tblMatches.Rows[0], Target);
                RefreshReferenceBinding(Command);
            }
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error, Command.Caller);
        }
    }
    /// <summary>
    /// Executes the Clear reference command.
    /// </summary>
    /// <param name="Context">The reference menu command context.</param>
    /// <returns>The command result.</returns>
    public virtual object ExecuteReferenceClear(ReferenceMenuCommandContext Context)
    {
        SetReferenceValue(Context, DBNull.Value);
        return null;
    }

    // ● properties
    /// <summary>
    /// The main item binder.
    /// </summary>
    public ItemBinder ItemBinder => Context.ItemBinder;
    /// <summary>
    /// The binders of this instance.
    /// </summary>
    public List<ItemBinder> Binders => Context.Binders;
    /// <summary>
    /// The current data row.
    /// </summary>
    public DataRow CurrentRow => ItemBinder.CurrentRow;
    /// <summary>
    /// The parent form.
    /// </summary>
    public DataForm DataForm
    {
        get => fDataForm;
        set
        {
            if (fDataForm != null)
                throw new TripousDesktopException($"{this.GetType().FullName} data form is already defined.");
            if (value == null)
                throw new ArgumentNullException(nameof(DataForm));
            
            fDataForm = value;
            if (fDataForm.Module != null)
            {
                Context.Module = fDataForm.Module;
            }
            else
            {
                Context.BindDataSource(ModuleDef, DataFormContext.DataSource);
            }
        }
    }
    /// <summary>
    /// Form context.
    /// </summary>
    public DataFormContext DataFormContext => DataForm.DataFormContext;
    /// <summary>
    /// The form definition.
    /// </summary>
    public FormDef FormDef => DataFormContext.FormDef;
    /// <summary>
    /// The module definition.
    /// </summary>
    public ModuleDef ModuleDef => DataFormContext.ModuleDef;
    /// <summary>
    /// The data module.
    /// </summary>
    public DataModule Module => DataFormContext.Module;
    /// <summary>
    /// Form actions the form is not allowed to execute.
    /// </summary>
    public DataFormAction InvalidActions => DataFormContext.InvalidActions;
    /// <summary>
    /// The first action the form should execute after initialization.
    /// </summary>
    public DataFormAction StartAction => DataFormContext.StartAction;
    /// <summary>
    /// True when the binding is completed
    /// </summary>
    public bool IsBindingDone { get; protected set;  }
    /// <summary>
    /// True when this item page has a FactBox pane.
    /// </summary>
    public bool HasFactBoxPane => fFactBoxPane != null;
    /// <summary>
    /// Gets or sets whether the FactBox pane is visible.
    /// </summary>
    public bool FactBoxPaneVisible
    {
        get => fFactBoxPaneVisible;
        set
        {
            fFactBoxPaneVisible = value && HasFactBoxPane;
            if (fFactBoxPane != null)
                fFactBoxPane.IsVisible = fFactBoxPaneVisible;
            if (fFactBoxSplitter != null)
                fFactBoxSplitter.IsVisible = fFactBoxPaneVisible;
            if (fFactBoxSplitterColumn != null)
                fFactBoxSplitterColumn.Width = new GridLength(fFactBoxPaneVisible ? 4 : 0);
            if (fFactBoxColumn != null)
                fFactBoxColumn.Width = new GridLength(fFactBoxPaneVisible ? fFactBoxPaneWidth : 0);
            if (DataFormContext?.DataSource is IFactBoxDataSource Source)
            {
                QueueRemoteFactBoxes(Source);
            }
        }
    }
    /// <summary>
    /// True when data-bound controls and detail grids are read-only.
    /// </summary>
    public bool IsReadOnly => fIsReadOnly;

    // ● events
    /// <summary>
    /// Occurs before the current row changes.
    /// </summary>
    public event EventHandler CurrentRowChanging;
    /// <summary>
    /// Occurs after the current row changes.
    /// </summary>
    public event EventHandler CurrentRowChanged;

    // ● IGridHandler implementation
    /// <summary>
    /// Returns the grid commands provided by this handler.
    /// </summary>
    /// <returns>The grid commands.</returns>
    public virtual GridCommand[] GetGridCommands()
    {
        List<GridCommand> Result = new();

        if (!DataForm.IsEditableForm)
            return Result.ToArray();

        if (!DataFormAction.Insert.In(InvalidActions))
        {
            Result.Add(new GridCommand()
            {
                ActionType = GridActionType.Add,
                Name = "Add",
                Title = "Add",
                ToolTip = "Add row (Shift+Insert)",
                ImageFileName = "table_add.png",
                KeyGesture = new KeyGesture(Key.Insert, KeyModifiers.Shift)
            });
        }

        if (!DataFormAction.Delete.In(InvalidActions))
        {
            Result.Add(new GridCommand()
            {
                ActionType = GridActionType.Delete,
                Name = "Delete",
                Title = "Delete",
                ToolTip = "Delete row (Shift+Delete)",
                ImageFileName = "table_delete.png",
                KeyGesture = new KeyGesture(Key.Delete, KeyModifiers.Shift)
            });
        }

        return Result.ToArray();
    }

    /// <summary>
    /// Returns true when a grid command can execute.
    /// </summary>
    /// <param name="Context">The grid command context.</param>
    /// <returns>True if the command can execute; otherwise, false.</returns>
    public virtual bool CanExecute(GridCommandContext Context)
    {
        if (Context == null || Context.Command == null || Context.Grid == null || Context.Table == null)
            return false;

        if (IsReadOnly || !DataForm.IsEditableForm || !DataForm.IsEnabled)
            return false;

        if (!DataForm.FormState.In(DataFormState.Insert | DataFormState.Edit))
            return false;
        if (!DataForm.CanExecuteGridCommand(Context))
            return false;

        switch (Context.Command.ActionType)
        {
            case GridActionType.Add:
                return !DataFormAction.Insert.In(InvalidActions) &&
                    (Module?.CanAddDetailLine(Context.Table) ?? Context.Table.Master?.CurrentRow != null);
            case GridActionType.Delete:
                return !DataFormAction.Delete.In(InvalidActions) && Context.Grid.CurrentRow is DataRowView;
        }

        return Context.Command.IsEnabled;
    }

    /// <summary>
    /// Executes a grid command.
    /// </summary>
    /// <param name="Context">The grid command context.</param>
    /// <returns>The command result.</returns>
    public virtual object Execute(GridCommandContext Context)
    {
        if (!CanExecute(Context))
            return null;

        switch (Context.Command.ActionType)
        {
            case GridActionType.Add:
                return ExecuteGridAdd(Context);
            case GridActionType.Delete:
                return ExecuteGridDelete(Context);
        }

        return null;
    }
    /// <summary>
    /// Adds a new row to a detail grid table.
    /// </summary>
    /// <param name="Context">The grid command context.</param>
    /// <returns>The created row.</returns>
    public virtual object ExecuteGridAdd(GridCommandContext Context)
    {
        if (Context == null || Context.Table == null || Context.Grid == null)
            return null;

        if (Module == null)
        {
            return AddRemoteDetailAsync(Context);
        }

        DataRow Row = Context.Table.AddNewRow();
        SelectAddedDetailRow(Context, Row);
        return Row;
    }
    /// <summary>
    /// Loads remote detail defaults and selects the new row after it is added.
    /// </summary>
    async Task AddRemoteDetailAsync(GridCommandContext Context)
    {
        DataForm.IsEnabled = false;
        try
        {
            DataRow Row = await DataFormContext.DataSource.AddDetailAsync(Context.Table);
            SelectAddedDetailRow(Context, Row);
        }
        catch (Exception Error)
        {
            await MessageBox.Error(Error, Context.Grid);
        }
        finally
        {
            DataForm.IsEnabled = true;
        }
    }
    /// <summary>
    /// Selects the newly added detail once the grid has updated its rows.
    /// </summary>
    void SelectAddedDetailRow(GridCommandContext Context, DataRow Row)
    {
        DataRowView RowView = MemTable.FindDataRowView(Row, Context.Table.DataView);

        Dispatcher.UIThread.Post(() =>
        {
            if (RowView != null)
            {
                int RowIndex = Context.Table.DataView.Cast<DataRowView>().ToList().IndexOf(RowView);
                GroupGridBinder.SelectRow(Context.Grid, RowIndex);
            }
            Context.Grid.Focus();
        }, DispatcherPriority.Input);

    }
    /// <summary>
    /// Checks that the original detail grid is still active and bound to the same table.
    /// </summary>
    bool IsCurrentDetailGrid(GridCommandContext Target, GroupGrid Grid, MemTable Table, DataView View)
    {
        if (DataForm?.ItemPage != this || Target.Grid != Grid || Target.Table != Table
            || Grid.ItemsSource != View || Table.DataView != View
            || !Grid.IsAttachedToVisualTree() || !Grid.IsEffectivelyVisible
            || !DataForm.IsVisualAncestorOf(this) || !this.IsVisualAncestorOf(Grid))
        {
            return false;
        }

        if (Target is DetailGridCommandContext Detail)
        {
            return Detail.ItemContext == Context && Context.GridHandler == this
                && Detail.DetailInfo?.Grid == Grid && Detail.DetailInfo.Table == Table;
        }
        return true;
    }
    /// <summary>
    /// Deletes the selected row from a detail grid table.
    /// </summary>
    /// <param name="Context">The grid command context.</param>
    /// <returns>The command result.</returns>
    public virtual object ExecuteGridDelete(GridCommandContext Context)
    {
        if (Context?.Table == null || Context.Grid?.CurrentRow is not DataRowView RowView)
        {
            return null;
        }

        GroupGrid Grid = Context.Grid;
        MemTable Table = Context.Table;
        DataView View = Table.DataView;
        DataRow Row = RowView.Row;
        var Adapter = Grid.DataAdapter;

        Ui.Post(async () =>
        {
            if (!IsCurrentDetailGrid(Context, Grid, Table, View)
                || !await MessageBox.YesNo("Delete selected row?", Grid))
            {
                return;
            }

            // The dialog yields to the UI thread. A different row may now occupy the same index.
            if (!IsCurrentDetailGrid(Context, Grid, Table, View) || Grid.DataAdapter != Adapter
                || Grid.IsReadOnly || !Grid.IsEffectivelyEnabled
                || Context.Command?.ActionType != GridActionType.Delete || !Context.Command.IsEnabled
                || !CanExecute(Context))
            {
                return;
            }

            int RowIndex = Grid.CurrentRowIndex;
            if (Row.RowState is DataRowState.Deleted or DataRowState.Detached || Table.CurrentRow != Row
                || RowIndex < 0 || RowIndex >= View.Count || View[RowIndex].Row != Row
                || Grid.CurrentRow is not DataRowView Current || Current.Row != Row
                || !Grid.Engine.IsSelectedRow(RowIndex) || Grid.Engine.IndexOfVisibleRow(RowIndex) < 0)
            {
                return;
            }
            Row.Delete();

            Dispatcher.UIThread.Post(() =>
            {
                if (!IsCurrentDetailGrid(Context, Grid, Table, View) || Grid.DataAdapter != Adapter)
                {
                    return;
                }
                if (View.Count > 0)
                {
                    int NewIndex = Math.Min(RowIndex, View.Count - 1);
                    GroupGridBinder.SelectRow(Grid, NewIndex);
                    Table.CurrentRowView = View[NewIndex];
                }
                else
                {
                    Grid.ClearCurrentCell();
                    Grid.ClearSelection();
                    Table.CurrentRow = null;
                }

                Grid.Focus();
            }, DispatcherPriority.Input);
        });

        return null;
    }
}
