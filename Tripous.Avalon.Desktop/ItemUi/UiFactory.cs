/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Creates reusable controls used by item page layouts and field editors.
/// </summary>
static public class UiFactory
{
    // ● common controls
    /// <summary>
    /// Adds a child control to a panel or assigns it as the content of a content control.
    /// </summary>
    static public void AddChild(Control ParentControl, Control Child)
    {
        if (ParentControl is Panel Panel)
        {
            Panel.Children.Add(Child);
            return;
        }
        if (ParentControl is ContentControl ContentControl)
        {
            ContentControl.Content = Child;
            return;
        }
        throw new ApplicationException("Invalid layout parent.");
    }
    /// <summary>
    /// Creates the root scroll viewer.
    /// </summary>
    static public ScrollViewer CreateScrollViewer()
    {
        return new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
    }
    /// <summary>
    /// Creates a vertical stack panel.
    /// </summary>
    static public StackPanel CreateStackPanel()
    {
        return new StackPanel
        {
            Orientation = Orientation.Vertical,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
    }
    /// <summary>
    /// Creates a horizontal stack panel.
    /// </summary>
    static public StackPanel CreateToolBarPanel()
    {
        StackPanel Result = new()
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Height = 32,
        };

        Result.Classes.Add("ToolBar");
        return Result;
    }
    /// <summary>
    /// Creates a border for a toolbar.
    /// </summary>
    static public Border CreateToolBarBorder()
    {
        Border Result = new();
        Result.Classes.Add("ToolbarContainer");
        return Result;
    }
    /// <summary>
    /// Creates an expander.
    /// </summary>
    static public Expander CreateExpander(Control ParentControl, string Caption)
    {
        Expander Result = new()
        {
            Header = Caption,
            IsExpanded = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(0, 0, 0, 8)
        };
        AddChild(ParentControl, Result);
        return Result;
    }
    /// <summary>
    /// Creates a tab control.
    /// </summary>
    static public TabControl CreateTabControl()
    {
        return new TabControl
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0, 8, 0, 0)
        };
    }
    
    // ● item field controls
    /// <summary>
    /// Creates the label used next to a field editor.
    /// <para>Lookup labels ending in "Id" are displayed without that suffix.</para>
    /// </summary>
    static public TextBlock CreateFieldLabel(FieldDef Field)
    {
        string Title = Field.Title;
        if (Field.IsLookup && Title.EndsWith(" Id", StringComparison.OrdinalIgnoreCase))
        {
            Title = Title.Substring(0, Title.Length - 3);
        }

        string Tip = Field.ToolTip == Field.Name ? Title : Field.ToolTip;
        bool IsRequired = Field.IsRequired && !Field.IsBoolean;

        TextBlock Result = new()
        {
            Text = IsRequired ? Title + "\u00A0*" : Title,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Right,
            FontWeight = IsRequired ? FontWeight.Bold : FontWeight.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 0, 6, 6)
        };
        ToolTip.SetTip(Result, Tip);
        return Result;
    }
    /// <summary>
    /// Creates and binds the editor used for a large memo field.
    /// </summary>
    static public Control CreateLargeMemoEditor(FieldDef Field, ItemBinder Binder)
    {
        TextBox Result = new();
        Result.AcceptsReturn = true;
        Result.TextWrapping = TextWrapping.NoWrap;
        Result.FontFamily = new FontFamily("Consolas");
        Result.MinHeight = 280;
        Result.MaxHeight = 500;
        Result.HorizontalAlignment = HorizontalAlignment.Stretch;
        Result.Margin = new Thickness(0, 8, 0, 8);
        DataColumn DataColumn = Binder.TableInfo.Table.FindColumn(Field.Name);
        Binder.BindMemo(Result, Field.Name, DataColumn, Field);
        return Result;
    }
    /// <summary>
    /// Displays the current row's image or a placeholder when no image is available.
    /// </summary>
    static public Control CreateImageControl(FieldDef Field, ItemBinder Binder)
    {
        StackPanel Result = new();
        TextBlock Label = new()
        {
            Text = Field.Title,
            Margin = new Thickness(0, 0, 0, 4)
        };
        Image Box = new();
        TextBlock Placeholder = new()
        {
            Text = "No Image",
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        DataColumn Column = Binder.TableInfo?.Table?.FindColumn(Field.Name);
        ControlBinding Binding = Binder.BindImage(Box, Field.Name, Column, Field);
        Placeholder.IsVisible = Box.Source == null;
        EventHandler<AvaloniaPropertyChangedEventArgs> SourceChanged = (Sender, Args) =>
        {
            if (Args.Property == Image.SourceProperty)
            {
                Placeholder.IsVisible = Box.Source == null;
            }
        };
        Box.PropertyChanged += SourceChanged;
        Binding.DisposeAction += () =>
        {
            Box.PropertyChanged -= SourceChanged;
        };
        Border Border = new()
        {
            Height = Ui.Settings.FormImageHeight,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(4),
            Child = new Grid { Children = { Box, Placeholder } }
        };
        Result.Margin = new Thickness(0, 0, 0, 6);
        Result.Children.Add(Label);
        Result.Children.Add(Border);
        return Result;
    }
}
