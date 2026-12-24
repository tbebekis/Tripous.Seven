/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Provides helper methods for binding Avalonia controls to data rows.
/// </summary>
static public class ControlBindingHelper
{
    // ● private
    /// <summary>
    /// Returns the current row of a row provider.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <returns>The current row, if any; otherwise, null.</returns>
    static DataRow GetCurrentRow(IRowProvider RowProvider)
    {
        return RowProvider?.CurrentRow;
    }
    /// <summary>
    /// Returns a field value from the current row of a row provider.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="FieldName">The field name.</param>
    /// <returns>The field value, if any; otherwise, null.</returns>
    static object GetValue(IRowProvider RowProvider, string FieldName)
    {
        DataRow Row = GetCurrentRow(RowProvider);
        if (Row == null)
            return null;

        object Result = Row[FieldName];
        return Result == DBNull.Value ? null : Result;
    }
    /// <summary>
    /// Returns whether both the storage column and the business field permit clearing.
    /// </summary>
    static internal bool CanClear(DataColumn Column, FieldDef Field)
    {
        return Column?.AllowDBNull != false && Field?.IsNullable != false && Field?.IsRequired != true;
    }
    /// <summary>
    /// Recognizes an empty editor value without treating zero or false as missing.
    /// </summary>
    static internal bool IsEmpty(object Value)
    {
        return Value == null || Value == DBNull.Value || Value is string Text && string.IsNullOrWhiteSpace(Text);
    }
    /// <summary>
    /// Writes an accepted value and restores the editor if clearing is forbidden.
    /// </summary>
    /// <returns>The row that received the edit, or null if the edit was rejected.</returns>
    static DataRow SetValue(IRowProvider RowProvider, ControlBinding Binding, object Value)
    {
        DataRow Row = GetCurrentRow(RowProvider);
        if (Row == null)
        {
            return null;
        }

        string FieldName = Binding.FieldName;
        DataColumn Column = Row.Table.Columns[FieldName];
        Type DataType = Column.DataType;

        if (IsEmpty(Value))
        {
            if (!CanClear(Column, Binding.FieldDef))
            {
                // Avalonia completes the selection change after the event handler returns.
                if (Binding.Control is SelectingItemsControl)
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        // Clear may have detached this selection handler before the callback runs.
                        if (Binding.DisposeAction != null)
                        {
                            Refresh(RowProvider, Binding);
                        }
                    });
                }
                else
                {
                    Refresh(RowProvider, Binding);
                }
                return null;
            }
            if (!Row.IsNull(Column))
            {
                Row[Column] = DBNull.Value;
            }
            return Row.IsNull(Column) ? Row : null;
        }

        object Result;

        if (DataType == typeof(string))
            Result = Convert.ToString(Value, CultureInfo.CurrentCulture);
        else if (DataType == typeof(int))
            Result = Convert.ToInt32(Value, CultureInfo.CurrentCulture);
        else if (DataType == typeof(long))
            Result = Convert.ToInt64(Value, CultureInfo.CurrentCulture);
        else if (DataType == typeof(decimal))
            Result = Convert.ToDecimal(Value, CultureInfo.CurrentCulture);
        else if (DataType == typeof(double))
            Result = Convert.ToDouble(Value, CultureInfo.CurrentCulture);
        else if (DataType == typeof(float))
            Result = Convert.ToSingle(Value, CultureInfo.CurrentCulture);
        else if (DataType == typeof(bool))
            Result = Convert.ToBoolean(Value, CultureInfo.CurrentCulture);
        else if (DataType == typeof(DateTime))
            Result = Convert.ToDateTime(Value, CultureInfo.CurrentCulture);
        else
            Result = Value;

        object Current = Row[FieldName];

        if (!object.Equals(Current, Result))
        {
            Row[FieldName] = Result;
        }
        return Equals(Row[Column], Result) ? Row : null;
    }
    
    /// <summary>
    /// Keeps incomplete numeric input in the editor until it can be converted.
    /// </summary>
    static bool TrySetText(IRowProvider RowProvider, ControlBinding Binding, TextBox Box)
    {
        try
        {
            bool Accepted = SetValue(RowProvider, Binding, Box.Text) != null;
            if (DataValidationErrors.GetErrors(Box)?.FirstOrDefault() is FormatException or OverflowException)
            {
                DataValidationErrors.ClearErrors(Box);
            }
            return Accepted && !DataValidationErrors.GetHasErrors(Box);
        }
        catch (Exception Ex) when (Ex is FormatException or OverflowException)
        {
            DataValidationErrors.SetErrors(Box, [Ex]);
            return false;
        }
    }
    /// <summary>
    /// Compares the visible draft with the bound value without forcing validation or losing focus.
    /// </summary>
    static internal bool HasDraft(IRowProvider RowProvider, ControlBinding Binding)
    {
        Control Control = Binding.Control;
        if (Control is TextBox Box && DataValidationErrors.GetHasErrors(Box))
        {
            return true;
        }
        if (!Control.IsKeyboardFocusWithin || RowProvider.CurrentRow == null)
        {
            return false;
        }

        TextBox Input = Control as TextBox;
        if (Control is CalendarDatePicker || Control is StackPanel && Binding.FieldDef?.IsDateTime == true)
        {
            Input = Control.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(Item => Item.IsFocused);
        }
        if (Input == null || Input.IsReadOnly)
        {
            return false;
        }

        object Value = GetValue(RowProvider, Binding.FieldName);
        string Expected = Convert.ToString(Value, CultureInfo.CurrentCulture);
        if (Value is DateTime Date)
        {
            CalendarDatePicker Picker = Input.FindAncestorOfType<CalendarDatePicker>();
            if (Picker != null)
            {
                Expected = Date.ToString(Picker.CustomDateFormatString, CultureInfo.CurrentCulture);
            }
            else if (Control is StackPanel)
            {
                Expected = Date.ToString("HH:mm", CultureInfo.InvariantCulture);
            }
            else
            {
                string Format = Binding.FieldDef?.EditFormat;
                Expected = Date.ToString(string.IsNullOrWhiteSpace(Format) ? Sys.Settings.DateTimeFormat : Format, CultureInfo.CurrentCulture);
            }
        }
        return (Input.Text ?? string.Empty) != Expected;
    }
    /// <summary>
    /// Posts a focused editor without relying on focus loss or a queued TextChanged event.
    /// </summary>
    static internal bool TryPostEdit(IRowProvider RowProvider, ControlBinding Binding)
    {
        Control Control = Binding.Control;
        if (Control is TextBox Box && !Box.IsReadOnly)
        {
            if (!Box.IsFocused)
            {
                return !DataValidationErrors.GetHasErrors(Box);
            }
            if (Binding.FieldDef?.DataType == DataFieldType.DateTime && Binding.RefreshAction != null)
            {
                return TrySetDateTime(RowProvider, Binding, Box);
            }
            return TrySetText(RowProvider, Binding, Box);
        }

        if (!Control.IsKeyboardFocusWithin)
        {
            return true;
        }

        if (Control is not CalendarDatePicker && !(Control is StackPanel && Binding.FieldDef?.IsDateTime == true))
        {
            return true;
        }

        // CalendarDatePicker.Text may still contain the previous date while typing.
        TextBox Input = Control.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(Item => Item.IsFocused);
        if (Input == null)
        {
            return true;
        }
        CalendarDatePicker Picker = Input.FindAncestorOfType<CalendarDatePicker>();
        if (Picker != null)
        {
            return TrySetDate(RowProvider, Binding, Picker, Input.Text);
        }

        // The split editor posts valid times immediately and defers clearing until focus loss.
        if (string.IsNullOrWhiteSpace(Input.Text))
        {
            return CanClear(Binding.DataColumn, Binding.FieldDef) && SetValue(RowProvider, Binding, null) != null;
        }
        return TryParseTime(Input.Text.Trim(), out _);
    }
    /// <summary>
    /// Parses the time portion of a split editor.
    /// </summary>
    static bool TryParseTime(string Text, out TimeOnly Time)
    {
        return TimeOnly.TryParseExact(Text, ["HH:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out Time);
    }
    /// <summary>
    /// Synchronizes the date shown by the picker and the bound row before queued selection events.
    /// </summary>
    static bool TrySetDate(IRowProvider RowProvider, ControlBinding Binding, CalendarDatePicker Picker, string Text)
    {
        DateTime? Date = null;
        string NormalizedText = string.Empty;
        if (string.IsNullOrWhiteSpace(Text))
        {
            if (!CanClear(Binding.DataColumn, Binding.FieldDef))
            {
                return false;
            }
        }
        else if (DateTextNormalizer.TryNormalize(Text, out NormalizedText, out DateTime Parsed))
        {
            Date = Parsed;
        }
        else
        {
            return false;
        }
        Binding.IsRefreshing = Binding.Control == Picker;
        try
        {
            Picker.Text = NormalizedText;
            Picker.SelectedDate = Date;
        }
        finally
        {
            Binding.IsRefreshing = false;
        }
        // Split editors combine the selected date and time in their property change handler.
        return Binding.Control != Picker || SetValue(RowProvider, Binding, Date) != null;
    }
    /// <summary>
    /// Accepts the configured date-time format and preserves undisplayed seconds on an unchanged value.
    /// </summary>
    static bool TrySetDateTime(IRowProvider RowProvider, ControlBinding Binding, TextBox Box)
    {
        FieldDef Field = Binding.FieldDef;
        string Format = string.IsNullOrWhiteSpace(Field.EditFormat) ? Sys.Settings.DateTimeFormat : Field.EditFormat;
        DateTime? Current = GetValue(RowProvider, Field.Name) as DateTime?;
        if (Box.Text == Current?.ToString(Format, CultureInfo.CurrentCulture))
        {
            return true;
        }
        if (string.IsNullOrWhiteSpace(Box.Text))
        {
            return CanClear(Binding.DataColumn, Field) && SetValue(RowProvider, Binding, null) != null;
        }
        return DateTime.TryParseExact(Box.Text, Format, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out DateTime Value)
            && SetValue(RowProvider, Binding, Value) != null;
    }
    /// <summary>
    /// Refreshes a text box from a bound row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Binding">The control binding.</param>
    static void RefreshTextBox(IRowProvider RowProvider, ControlBinding Binding)
    {
        if (Binding.Control is not TextBox Box)
            return;

        object Value = GetValue(RowProvider, Binding.FieldName);
        string Text = Value == null ? string.Empty : Convert.ToString(Value, CultureInfo.CurrentCulture);

        if (Value is DateTime Date && Box.Classes.Contains("ReadOnlyDate"))
        {
            string Format = Binding.FieldDef.DataType == DataFieldType.Date ? Sys.Settings.DateFormat : Sys.Settings.DateTimeFormat;
            Text = Date.ToString(Format, CultureInfo.CurrentCulture);
        }

        Binding.IsRefreshing = true;
        try
        {
            if (!string.Equals(Box.Text, Text, StringComparison.Ordinal))
                Box.Text = Text;
        }
        finally
        {
            Binding.IsRefreshing = false;
        }
    }
    /// <summary>
    /// Selects the stored value in a plain combo box or list box.
    /// An absent value clears the selection without changing the row.
    /// </summary>
    static void RefreshSelection(IRowProvider RowProvider, ControlBinding Binding, SelectingItemsControl Box)
    {
        object Value = GetValue(RowProvider, Binding.FieldName);
        Binding.IsRefreshing = true;
        try
        {
            Box.SelectedIndex = Value == null ? -1 : Box.Items.IndexOf(Value);
        }
        finally
        {
            Binding.IsRefreshing = false;
        }
    }
    /// <summary>
    /// Refreshes a lookup combo box from a bound row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Binding">The control binding.</param>
    static void RefreshComboBox(IRowProvider RowProvider, ControlBinding Binding)
    {
        if (Binding.Control is not ComboBox Box)
            return;
        object Value = GetValue(RowProvider, Binding.FieldName);
        LookupItem Item =  Binding.LookupSource.FindItem(Value);
        Binding.IsRefreshing = true;
        try
        {
            if (Box.ItemsSource == null && Binding.LookupSource != null)
                Box.ItemsSource = Binding.LookupSource.GetList();
            Box.SelectedItem = null;
            if (Item != null)
                Box.SelectedItem = Item;
        }
        finally
        {
            Binding.IsRefreshing = false;
        }
    }
    /// <summary>
    /// Decodes a local file or image bytes. Missing and unreadable images have no source.
    /// </summary>
    static Bitmap LoadImage(object Value)
    {
        try
        {
            if (Value is byte[] Bytes && Bytes.Length > 0)
            {
                using (MemoryStream Stream = new(Bytes, writable: false))
                {
                    return new Bitmap(Stream);
                }
            }
            if (Value is string Path && File.Exists(Path))
            {
                return new Bitmap(Path);
            }
        }
        catch (Exception Error) when (Error is ArgumentException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return null;
        }
        return null;
    }
    /// <summary>
    /// Refreshes an image control from a bound row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Binding">The control binding.</param>
    static void RefreshImage(IRowProvider RowProvider, ControlBinding Binding)
    {
        if (Binding.Control is not Image Box)
            return;
        Bitmap Previous = Binding.OwnedBitmap;
        Binding.OwnedBitmap = LoadImage(GetValue(RowProvider, Binding.FieldName));
        Binding.IsRefreshing = true;
        try
        {
            Box.Source = Binding.OwnedBitmap;
        }
        finally
        {
            Binding.IsRefreshing = false;
            Previous?.Dispose();
        }
    }
    /// <summary>
    /// Refreshes a locator box from a bound row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Binding">The control binding.</param>
    static void RefreshLocatorBox(IRowProvider RowProvider, ControlBinding Binding)
    {
        if (Binding.Control is not LocatorBox Control)
            return;

        DataRow Row = RowProvider != null ? RowProvider.CurrentRow : null;
        if (Row == null)
        {
            Control.KeyValue = DBNull.Value;
            Control.ClearTargetBoxes();
            return;
        }

        if (Row.Table.Columns.Contains(Binding.FieldDef.Name))
            Control.KeyValue = Row[Binding.FieldDef.Name];

        Control.RefreshTargetBoxes(Row, Binding.LocatorMapPlan);
    }

    /// <summary>
    /// Refreshes a check box from a bound row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Binding">The control binding.</param>
    static void RefreshCheckBox(IRowProvider RowProvider, ControlBinding Binding)
    {
        if (Binding.Control is not CheckBox Box)
            return;
        
        Binding.IsRefreshing = true;
        try
        {
            object Value = GetValue(RowProvider, Binding.FieldName);
            if (Value == null && Box.IsThreeState)
            {
                Box.IsChecked = null;
                return;
            }
            Box.IsChecked = Value is bool Checked
                ? Checked
                : Binding.FieldDef?.IsBoolean == true && Sys.ToBoolean(Value);
        }
        finally
        {
            Binding.IsRefreshing = false;
        }
    }
    
    // ● static public
    /// <summary>
    /// Refreshes a bound control from its row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Binding">The control binding.</param>
    static public void Refresh(IRowProvider RowProvider, ControlBinding Binding)
    {
        if (RowProvider == null || Binding == null)
            return;

        if (Binding.RefreshAction != null)
        {
            Binding.RefreshAction();
        }
        else if (Binding.Control is TextBox)
        {
            RefreshTextBox(RowProvider, Binding);
        }
        else if (Binding.Control is ComboBox && Binding.LookupSource != null)
        {
            RefreshComboBox(RowProvider, Binding);
        }
        else if (Binding.Control is ComboBox or ListBox)
        {
            RefreshSelection(RowProvider, Binding, (SelectingItemsControl)Binding.Control);
        }
        else if (Binding.Control is CheckBox)
        {
            RefreshCheckBox(RowProvider, Binding);
        }
        else if (Binding.Control is DatePicker dp)
        {
            Binding.IsRefreshing = true;
            try { dp.SelectedDate = GetValue(RowProvider, Binding.FieldName) as DateTime?; }
            finally { Binding.IsRefreshing = false; }
        }
        else if (Binding.Control is CalendarDatePicker cdp)
        {
            Binding.IsRefreshing = true;
            try { cdp.SelectedDate = GetValue(RowProvider, Binding.FieldName) as DateTime?; }
            finally { Binding.IsRefreshing = false; }
        }
        else if (Binding.Control is NumericUpDown nu)
        {
            Binding.IsRefreshing = true;
            try
            {
                object Value = GetValue(RowProvider, Binding.FieldName);
                nu.Value = Value == null ? null : Convert.ToDecimal(Value, CultureInfo.CurrentCulture);
            }
            finally
            {
                Binding.IsRefreshing = false;
            }
        }
        else if (Binding.Control is Image)
        {
            RefreshImage(RowProvider, Binding);
        }
        else if (Binding.Control is LocatorBox)
        {
            RefreshLocatorBox(RowProvider, Binding);
        }
    }

    /// <summary>
    /// Binds a text box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The text box.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, TextBox Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef = null)
    {
        if (RowProvider == null)
            throw new ArgumentNullException(nameof(RowProvider));
        if (Box == null)
            throw new ArgumentNullException(nameof(Box));
        if (string.IsNullOrWhiteSpace(FieldName))
            throw new ArgumentNullException(nameof(FieldName));

        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef,
        };

        Box.IsReadOnly = FieldDef != null && FieldDef.Flags.HasFlag(FieldFlags.ReadOnlyUI);

        EventHandler<TextChangedEventArgs> TextChangedHandler = (Sender, Args) =>
        {
            if (Result.IsRefreshing || Box.IsReadOnly)
                return;

            TrySetText(RowProvider, Result, Box);
        };

        Box.TextChanged += TextChangedHandler;

        Result.DisposeAction = () =>
        {
            Box.TextChanged -= TextChangedHandler;
        };

        Refresh(RowProvider, Result);
        return Result;
    }
    /// <summary>
    /// Binds a multi-line text box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The text box.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding BindMemo(IRowProvider RowProvider, TextBox Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef = null)
    {
        Box.AcceptsReturn = true;
        Box.TextWrapping = TextWrapping.Wrap;
        Box.Height = 80; // ή auto later
        return Bind(RowProvider, Box, FieldName, DataColumn, FieldDef);
    }
    
    /// <summary>
    /// Binds a check box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The check box.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, CheckBox Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef = null)
    {
        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef
        };

        Box.IsEnabled = FieldDef == null || !FieldDef.Flags.HasFlag(FieldFlags.ReadOnlyUI);

        EventHandler<RoutedEventArgs> Handler = (s, e) =>
        {
            if (Result.IsRefreshing)
                return;

            SetValue(RowProvider, Result, Box.IsChecked);
        };

        Box.IsCheckedChanged += Handler;

        Result.DisposeAction = () =>
        {
            Box.IsCheckedChanged -= Handler;
        };

        Refresh(RowProvider, Result);
        return Result;
    }
    /// <summary>
    /// Binds a date picker to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The date picker.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, DatePicker Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef = null)
    {
        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef
        };

        Box.IsEnabled = FieldDef == null || !FieldDef.Flags.HasFlag(FieldFlags.ReadOnlyUI);

        EventHandler<DatePickerSelectedValueChangedEventArgs> Handler = (s, e) =>
        {
            if (Result.IsRefreshing)
                return;

            SetValue(RowProvider, Result, Box.SelectedDate);
        };

        Box.SelectedDateChanged += Handler;

        Result.DisposeAction = () =>
        {
            Box.SelectedDateChanged -= Handler;
        };

        Refresh(RowProvider, Result);
        return Result;
    }
    /// <summary>
    /// Binds a calendar date picker to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The calendar date picker.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, CalendarDatePicker Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef = null)
    {
        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef
        };

        Box.IsEnabled = FieldDef == null || !FieldDef.Flags.HasFlag(FieldFlags.ReadOnlyUI);

        void NormalizeOrRefresh(string Text = null)
        {
            if (Result.IsRefreshing)
                return;

            if (!TrySetDate(RowProvider, Result, Box, Text ?? Box.Text))
            {
                Refresh(RowProvider, Result);
            }
        }

        EventHandler<SelectionChangedEventArgs> Handler = (s, e) =>
        {
            if (Result.IsRefreshing)
                return;

            SetValue(RowProvider, Result, Box.SelectedDate);
        };
        EventHandler<RoutedEventArgs> LostFocusHandler = (s, e) => NormalizeOrRefresh();
        EventHandler<CalendarDatePickerDateValidationErrorEventArgs> DateValidationErrorHandler = (s, e) =>
        {
            e.ThrowException = false;
            NormalizeOrRefresh(e.Text);
        };
        EventHandler<KeyEventArgs> KeyDownHandler = (Sender, Args) =>
        {
            // CalendarDatePicker does not navigate correctly with Shift+Tab when its drop-down is closed.
            if (Args.Key == Key.Tab && Args.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                DataForm Form = Box.FindAncestorOfType<DataForm>();
                Args.Handled = Form?.FocusPreviousEditableControl(Box) == true;
            }
        };

        Box.SelectedDateChanged += Handler;
        Box.LostFocus += LostFocusHandler;
        Box.DateValidationError += DateValidationErrorHandler;
        Box.AddHandler(InputElement.KeyDownEvent, KeyDownHandler, RoutingStrategies.Tunnel);

        Result.DisposeAction = () =>
        {
            Box.SelectedDateChanged -= Handler;
            Box.LostFocus -= LostFocusHandler;
            Box.DateValidationError -= DateValidationErrorHandler;
            Box.RemoveHandler(InputElement.KeyDownEvent, KeyDownHandler);
        };

        Refresh(RowProvider, Result);
        return Result;
    }
    
    /// <summary>
    /// Binds a single date-time input using the configured date-time format.
    /// </summary>
    static internal ControlBinding BindDateTime(IRowProvider RowProvider, FieldDef Field, DataColumn Column)
    {
        string Format = string.IsNullOrWhiteSpace(Field.EditFormat) ? Sys.Settings.DateTimeFormat : Field.EditFormat;
        TextBox Box = new() { PlaceholderText = Format };
        ControlBinding Result = new() { Control = Box, FieldName = Field.Name, DataColumn = Column, FieldDef = Field };
        Result.RefreshAction = () =>
        {
            DateTime? Value = GetValue(RowProvider, Field.Name) as DateTime?;
            string Text = Value?.ToString(Format, CultureInfo.CurrentCulture) ?? string.Empty;
            Result.IsRefreshing = true;
            try
            {
                if (Box.Text != Text)
                    Box.Text = Text;
            }
            finally
            {
                Result.IsRefreshing = false;
            }
        };
        EventHandler<AvaloniaPropertyChangedEventArgs> TextChanged = (_, Args) =>
        {
            if (Args.Property != TextBox.TextProperty || Result.IsRefreshing || Box.IsReadOnly || RowProvider.CurrentRow == null)
                return;

            TrySetDateTime(RowProvider, Result, Box);
        };
        EventHandler<RoutedEventArgs> LostFocus = (_, _) => Result.RefreshAction();
        Box.PropertyChanged += TextChanged;
        Box.LostFocus += LostFocus;
        Result.DisposeAction = () =>
        {
            Box.PropertyChanged -= TextChanged;
            Box.LostFocus -= LostFocus;
        };
        Result.RefreshAction();
        return Result;
    }
    /// <summary>
    /// Binds a date picker and a time text box to the same field and combines their values before writing.
    /// </summary>
    static internal ControlBinding BindDateParts(IRowProvider RowProvider, FieldDef Field, DataColumn Column, bool IsReadOnly)
    {
        DateTimeDisplayMode Mode = Field.DateTimeDisplayMode;
        CalendarDatePicker DateBox = new() { CustomDateFormatString = Sys.Settings.DateFormat, SelectedDateFormat = CalendarDatePickerFormat.Custom };
        TextBox TimeBox = new() { PlaceholderText = "HH:mm", MinWidth = 90 };
        TextBlock TimeError = new() { Classes = { "ErrorText" }, IsVisible = false };
        StackPanel TimePanel = new() { Spacing = 2 };
        TimePanel.Children.Add(TimeBox);
        TimePanel.Children.Add(TimeError);
        StackPanel Panel = new() { Orientation = Orientation.Horizontal, Spacing = 8, IsEnabled = !IsReadOnly };
        if (Mode != DateTimeDisplayMode.TimeOnly)
            Panel.Children.Add(DateBox);
        if (Mode != DateTimeDisplayMode.DateOnly)
            Panel.Children.Add(TimePanel);

        ControlBinding Result = new() { Control = Panel, FieldName = Field.Name, FieldDef = Field, DataColumn = Column };
        DataRow DisplayedRow = RowProvider.CurrentRow;
        void ApplyValue(bool TimeChanged, bool CommitEmpty = false)
        {
            if (Result.IsRefreshing || IsReadOnly || !Panel.IsEnabled || RowProvider.CurrentRow == null || !ReferenceEquals(DisplayedRow, RowProvider.CurrentRow))
                return;

            DateTime? Current = GetValue(RowProvider, Field.Name) as DateTime?;
            DateTime? SelectedDate = DateBox.SelectedDate;
            TimeSpan? SelectedTime = null;
            if (Mode != DateTimeDisplayMode.DateOnly)
            {
                string Text = TimeBox.Text?.Trim();
                if (!string.IsNullOrEmpty(Text))
                {
                    if (!TryParseTime(Text, out TimeOnly Time))
                    {
                        TimeError.Text = Texts.L("Enter a time in HH:mm or HH:mm:ss format.");
                        TimeError.IsVisible = true;
                        return;
                    }
                    SelectedTime = !TimeChanged && Current.HasValue && Text == Current.Value.ToString("HH:mm", CultureInfo.InvariantCulture)
                        ? Current.Value.TimeOfDay
                        : Time.ToTimeSpan();
                }
                else if (TimeChanged && !CommitEmpty)
                {
                    TimeError.IsVisible = false;
                    return;
                }
                TimeError.IsVisible = false;
            }
            DateTime? Value = Mode switch
            {
                DateTimeDisplayMode.DateOnly => SelectedDate?.Date,
                DateTimeDisplayMode.TimeOnly => SelectedTime.HasValue ? new DateTime(2000, 1, 1).Add(SelectedTime.Value) : null,
                _ when SelectedDate.HasValue && SelectedTime.HasValue => DateTime.SpecifyKind(SelectedDate.Value.Date.Add(SelectedTime.Value), Current?.Kind ?? DateTimeKind.Unspecified),
                _ => null,
            };
            if (Value.HasValue || CanClear(Column, Field))
                SetValue(RowProvider, Result, Value);
            else if (Current.HasValue && TimeChanged)
            {
                TimeError.Text = Texts.L("Enter a time.");
                TimeError.IsVisible = true;
            }
            else if (Current.HasValue)
                Result.RefreshAction();
        }

        Result.RefreshAction = () =>
        {
            DateTime? Value = GetValue(RowProvider, Field.Name) as DateTime?;
            Result.IsRefreshing = true;
            try
            {
                bool RowChanged = !ReferenceEquals(DisplayedRow, RowProvider.CurrentRow);
                DisplayedRow = RowProvider.CurrentRow;
                DateBox.SelectedDate = Value?.Date;
                if (RowChanged || !TimeBox.IsFocused && !TimeError.IsVisible)
                {
                    TimeBox.Text = Value?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? string.Empty;
                    TimeError.IsVisible = false;
                }
            }
            finally
            {
                Result.IsRefreshing = false;
            }
        };
        EventHandler<AvaloniaPropertyChangedEventArgs> DateChanged = (_, Args) =>
        {
            if (Args.Property == CalendarDatePicker.SelectedDateProperty)
                ApplyValue(false);
        };
        EventHandler<AvaloniaPropertyChangedEventArgs> TimeChanged = (_, Args) =>
        {
            if (Args.Property == TextBox.TextProperty)
                ApplyValue(true);
        };
        EventHandler<RoutedEventArgs> TimeLostFocus = (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(TimeBox.Text))
                ApplyValue(true, CommitEmpty: true);
        };
        DateBox.PropertyChanged += DateChanged;
        TimeBox.PropertyChanged += TimeChanged;
        TimeBox.LostFocus += TimeLostFocus;
        Result.DisposeAction = () =>
        {
            DateBox.PropertyChanged -= DateChanged;
            TimeBox.PropertyChanged -= TimeChanged;
            TimeBox.LostFocus -= TimeLostFocus;
        };
        Result.RefreshAction();
        return Result;
    }
    /// <summary>
    /// Binds a combo box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The combo box.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="Items">The items source.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, ComboBox Box, string FieldName, DataColumn DataColumn, IEnumerable Items, FieldDef FieldDef = null)
    {
        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef
        };

        Box.ItemsSource = Items;

        EventHandler<SelectionChangedEventArgs> Handler = (s, e) =>
        {
            if (Result.IsRefreshing)
                return;

            SetValue(RowProvider, Result, Box.SelectedItem);
        };

        Box.SelectionChanged += Handler;

        Result.DisposeAction = () =>
        {
            Box.SelectionChanged -= Handler;
            Result.DisposeAction = null;
        };

        Refresh(RowProvider, Result);
        return Result;
    }
    /// <summary>
    /// Binds a list box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The list box.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="Items">The items source.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, ListBox Box, string FieldName, DataColumn DataColumn, IEnumerable Items, FieldDef FieldDef = null)
    {
        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef
        };

        Box.ItemsSource = Items;

        EventHandler<SelectionChangedEventArgs> Handler = (s, e) =>
        {
            if (Result.IsRefreshing)
                return;

            SetValue(RowProvider, Result, Box.SelectedItem);
        };

        Box.SelectionChanged += Handler;

        Result.DisposeAction = () =>
        {
            Box.SelectionChanged -= Handler;
            Result.DisposeAction = null;
        };

        Refresh(RowProvider, Result);
        return Result;
    }
    
    /// <summary>
    /// Binds a numeric up-down control to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The numeric up-down control.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, NumericUpDown Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef = null)
    {
        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef
        };

        EventHandler<NumericUpDownValueChangedEventArgs> Handler = (s, e) =>
        {
            if (Result.IsRefreshing)
                return;

            SetValue(RowProvider, Result, Box.Value);
        };

        Box.ValueChanged += Handler;

        Result.DisposeAction = () =>
        {
            Box.ValueChanged -= Handler;
        };

        Refresh(RowProvider, Result);
        return Result;
    }
    
    /// <summary>
    /// Binds a lookup combo box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The combo box.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding BindLookup(IRowProvider RowProvider, ComboBox Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef)
    {
        if (FieldDef == null)
            throw new ArgumentNullException(nameof(FieldDef));
        if (string.IsNullOrWhiteSpace(FieldDef.LookupSource))
            throw new InvalidOperationException($"FieldDef '{FieldDef.Name}' has no LookupSource.");

        return BindLookup(RowProvider, Box, FieldName, DataColumn, FieldDef.LookupSource, FieldDef);
    }
    /// <summary>
    /// Binds a lookup combo box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The combo box.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="LookupSourceName">The lookup source name.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding BindLookup(IRowProvider RowProvider, ComboBox Box, string FieldName, DataColumn DataColumn, string LookupSourceName, FieldDef FieldDef = null)
    {
        return BindLookup(RowProvider, Box, FieldName, DataColumn, LookupSourceName, FieldDef, StaticRegistryItemFinder.Instance);
    }
    /// <summary>
    /// Binds a lookup using the definition finder for the current form.
    /// </summary>
    static internal ControlBinding BindLookup(IRowProvider RowProvider, ComboBox Box, string FieldName, DataColumn DataColumn,
        string LookupSourceName, FieldDef FieldDef, IRegistryItemFinder Finder, LookupSource Source = null)
    {
        if (RowProvider == null)
            throw new ArgumentNullException(nameof(RowProvider));
        if (Box == null)
            throw new ArgumentNullException(nameof(Box));
        if (string.IsNullOrWhiteSpace(FieldName))
            throw new ArgumentNullException(nameof(FieldName));
        if (string.IsNullOrWhiteSpace(LookupSourceName))
            throw new ArgumentNullException(nameof(LookupSourceName));

        if (Source == null)
        {
            LookupDef LookupDef = Finder.FindLookup(LookupSourceName)
                ?? throw new KeyNotFoundException($"Lookup '{LookupSourceName}' was not found.");
            Source = LookupDef.Create();
        }

        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef,
            LookupSource = Source,
        };

        Box.ItemsSource = Result.LookupSource.GetList();
        
        // WARNING:
        // Do NOT use ItemTemplate or SelectionBoxItemTemplate on this ComboBox.
        // In Avalonia, the drop-down items and the selection box are rendered differently.
        // Using a DataTemplate here may cause the selected item text NOT to appear
        // in the closed (selection) part of the ComboBox, even though the correct item is selected.
        // Rely on LookupItem.ToString() instead for display.
        Box.ItemTemplate = null;                
        Box.SelectionBoxItemTemplate = null;    
        Box.IsEnabled = FieldDef == null || !FieldDef.Flags.HasFlag(FieldFlags.ReadOnlyUI);
 
        EventHandler<SelectionChangedEventArgs> SelectionChangedHandler = (Sender, Args) =>
        {
            if (Result.IsRefreshing)
                return;

            LookupItem Item = Box.SelectedItem as LookupItem;
            object Value = Item?.IsNullItem == true ? null : Item?.Value;
            // The key write can remove the edited row from the filtered view.
            DataRow Target = SetValue(RowProvider, Result, Value);
            if (Target != null)
            {
                AssignLookupSnapshots(Target, FieldDef, Result.LookupSource, IsEmpty(Value) ? null : Item);
            }
        };

        Box.SelectionChanged += SelectionChangedHandler;

        Result.DisposeAction = () =>
        {
            Box.SelectionChanged -= SelectionChangedHandler;
            Result.DisposeAction = null;
        };

        Refresh(RowProvider, Result);
        return Result;
    }

    /// <summary>
    /// Binds an image control to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The image control.</param>
    /// <param name="FieldName">The field name.</param>
    /// <param name="DataColumn">The data column.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding BindImage(IRowProvider RowProvider, Image Box, string FieldName, DataColumn DataColumn, FieldDef FieldDef = null)
    {
        if (RowProvider == null)
            throw new ArgumentNullException(nameof(RowProvider));
        if (Box == null)
            throw new ArgumentNullException(nameof(Box));
        if (string.IsNullOrWhiteSpace(FieldName))
            throw new ArgumentNullException(nameof(FieldName));

        ControlBinding Result = new()
        {
            Control = Box,
            FieldName =  FieldName,
            DataColumn = DataColumn,
            FieldDef = FieldDef
        };

        Box.Height = Ui.Settings.FormImageHeight;
        Box.Stretch = Ui.Settings.FormImageStretch;

        Result.DisposeAction = () =>
        {
            Bitmap Previous = Result.OwnedBitmap;
            Result.OwnedBitmap = null;
            if (ReferenceEquals(Box.Source, Previous))
            {
                Box.Source = null;
            }
            Previous?.Dispose();
        };
        Refresh(RowProvider, Result);
        return Result;
    }

    /// <summary>
    /// Copies or clears lookup snapshots for the selected item using its source row.
    /// </summary>
    static internal void AssignLookupSnapshots(DataRow Row, FieldDef Field, LookupSource Source, LookupItem Item)
    {
        if (Row == null || Field?.TableDef == null || Source?.LookupDef == null)
            return;

        TableDef Table = Field.TableDef;
        string Alias = Table.FindJoinTableByMasterKeyField(Field.Name)?.Alias;
        if (string.IsNullOrWhiteSpace(Alias))
            Alias = string.IsNullOrWhiteSpace(Source.LookupDef.TableName) ? Source.LookupDef.Name : Source.LookupDef.TableName;
        Table.AssignLookupSnapshots(Row, Alias, Item?.Row);
    }
    /// <summary>
    /// Binds a locator box to a row field.
    /// </summary>
    /// <param name="RowProvider">The row provider.</param>
    /// <param name="Box">The locator box.</param>
    /// <param name="FieldDef">The field definition.</param>
    /// <returns>The created control binding.</returns>
    static public ControlBinding Bind(IRowProvider RowProvider, LocatorBox Box, FieldDef FieldDef)
    {
        return Bind(RowProvider, Box, FieldDef, StaticRegistryItemFinder.Instance);
    }
    /// <summary>
    /// Binds a locator box using the definition finder for the current form.
    /// </summary>
    static internal ControlBinding Bind(IRowProvider RowProvider, LocatorBox Box, FieldDef FieldDef, IRegistryItemFinder Finder)
    {
        if (Box == null)
            throw new ArgumentNullException(nameof(Box));
        if (FieldDef == null)
            throw new ArgumentNullException(nameof(FieldDef));
        if (string.IsNullOrWhiteSpace(FieldDef.Locator))
            throw new InvalidOperationException($"Field '{FieldDef.Name}' has no locator.");

        LocatorDef LocatorDef = Finder.FindLocator(FieldDef.Locator)
            ?? throw new KeyNotFoundException($"Locator '{FieldDef.Locator}' was not found.");

        Box.LocatorDef = LocatorDef;
        Box.ContextRowProvider = RowProvider;
        Box.IsReadOnly = FieldDef.IsReadOnly || FieldDef.IsReadOnlyUI;

        ControlBinding Binding = new()
        {
            Control = Box,
            FieldName = FieldDef.Name,
            FieldDef = FieldDef,
            LocatorDef = LocatorDef,
            LocatorMapPlan = new LocatorMapper().CreatePlan(LocatorDef, FieldDef.TableDef, FieldDef)
        };

        EventHandler<LocatorBoxRowEventArgs> Handler = (Sender, Args) =>
        {
            if (Binding.IsRefreshing)
                return;

            DataRow Row = RowProvider != null ? RowProvider.CurrentRow : null;
            if (Row == null)
                return;

            Binding.IsRefreshing = true;
            try
            {
                if (Args.Row == null && !CanClear(Row.Table.Columns[FieldDef.Name], FieldDef))
                {
                    RefreshLocatorBox(RowProvider, Binding);
                    return;
                }
                new LocatorMapper().Apply(Binding.LocatorMapPlan, Args.Row, Row);
                RefreshLocatorBox(RowProvider, Binding);
                // Changing the key can filter the original row out of the view.
                if (Args.Row != null && ReferenceEquals(Row, RowProvider.CurrentRow))
                {
                    Box.RefreshTargetBoxes(Args.Row);
                }
            }
            finally
            {
                Binding.IsRefreshing = false;
            }
        };

        Box.RowSelected += Handler;
        Binding.DisposeAction = () =>
        {
            Box.RowSelected -= Handler;
            Binding.DisposeAction = null;
            if (ReferenceEquals(Box.ContextRowProvider, RowProvider))
            {
                Box.ContextRowProvider = null;
            }
        };

        RefreshLocatorBox(RowProvider, Binding);

        return Binding;
    }

}
