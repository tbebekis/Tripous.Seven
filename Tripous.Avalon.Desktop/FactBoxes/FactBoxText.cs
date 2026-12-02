namespace Tripous.Avalon.Desktop;

/// <summary>
/// Formats the displayed contents of a FactBox as aligned plain text.
/// </summary>
static internal class FactBoxText
{
    // ● private
    /// <summary>
    /// Reads the text shown by a label or a table cell.
    /// </summary>
    static string GetText(Control Control) => Control switch
    {
        TextBlock Text => Text.Text,
        TextBox Text when Text.PasswordChar == '\0' => Text.Text,
        Border Border when Border.Child != null => GetText(Border.Child),
        _ => null,
    };
    /// <summary>
    /// Keeps each value on one line so columns stay aligned.
    /// </summary>
    static string FormatValue(object Value)
        => (Convert.ToString(Value, CultureInfo.CurrentCulture) ?? string.Empty)
            .Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
    /// <summary>
    /// Writes rows with a shared width for each column.
    /// </summary>
    static void AppendRows(StringBuilder Text, IReadOnlyList<string[]> Rows)
    {
        if (Rows.Count == 0)
            return;

        int[] Widths = new int[Rows.Max(Row => Row.Length)];
        foreach (string[] Row in Rows)
            for (int Column = 0; Column < Row.Length; Column++)
                Widths[Column] = Math.Max(Widths[Column], Row[Column].Length);

        foreach (string[] Row in Rows)
        {
            for (int Column = 0; Column < Row.Length; Column++)
            {
                if (Column < Row.Length - 1)
                    Text.Append(Row[Column].PadRight(Widths[Column])).Append("  ");
                else
                    Text.Append(Row[Column]);
            }
            Text.AppendLine();
        }
    }
    /// <summary>
    /// Visits the displayed labels and tables in a FactBox, including collapsed sections.
    /// </summary>
    static void AppendControl(StringBuilder Text, Control Control)
    {
        if (!Control.IsVisible || Control is TextBox { PasswordChar: not '\0' })
            return;

        string Value = GetText(Control);
        if (Value != null)
        {
            if (Value.Length > 0)
                Text.AppendLine(Value);
            return;
        }

        if (Control is GroupGrid GroupGrid)
        {
            GroupGridExportSnapshot Snapshot = GroupGrid.CreateExportSnapshot();
            List<string[]> Rows = [Snapshot.Columns.Select(Column => FormatValue(Column.Header)).ToArray()];
            foreach (GroupGridExportRow Row in Snapshot.Rows)
                if (Row.Cells.Count > 0)
                    Rows.Add(Row.Cells.Select(Cell => FormatValue(Cell.Text)).ToArray());
            AppendRows(Text, Rows);
            return;
        }

        if (Control is Grid Grid && Grid.Children.Count > 0 && Grid.Children.All(Cell => GetText(Cell) != null))
        {
            string[][] Rows = Grid.Children.GroupBy(Avalonia.Controls.Grid.GetRow)
                .OrderBy(Row => Row.Key)
                .Select(Row => Row.OrderBy(Avalonia.Controls.Grid.GetColumn).Select(Cell => FormatValue(GetText(Cell))).ToArray())
                .ToArray();
            AppendRows(Text, Rows);
            return;
        }

        if (Control is Expander Expander && Expander.Header is Control Header)
        {
            Text.AppendLine();
            AppendControl(Text, Header);
            if (Expander.Content is Control Content)
                AppendControl(Text, Content);
            return;
        }

        if (Control is ContentControl ContentControl && ContentControl.Content is Control ChildContent)
        {
            AppendControl(Text, ChildContent);
            return;
        }

        List<string[]> Labels = [];
        foreach (Control Child in Control.GetLogicalChildren().OfType<Control>())
        {
            if (Child is Grid Row && Row.ColumnDefinitions.Count == 2
                && Row.ColumnDefinitions[0].SharedSizeGroup == "FactBoxLabel")
            {
                Labels.Add(Row.Children.Select(Cell => FormatValue(GetText(Cell))).ToArray());
                continue;
            }
            AppendRows(Text, Labels);
            Labels.Clear();
            AppendControl(Text, Child);
        }
        AppendRows(Text, Labels);
    }

    // ● internal
    /// <summary>
    /// Writes the labels and grids of the supplied FactBox control.
    /// </summary>
    static internal string FormatControl(Control Control)
    {
        StringBuilder Text = new();
        AppendControl(Text, Control);
        return Text.ToString().TrimEnd();
    }
    /// <summary>
    /// Writes the current data shown by a table in the built-in Data FactBox.
    /// </summary>
    static internal string FormatTable(MemTable Table)
    {
        StringBuilder Text = new();
        DataColumn[] Columns = Table.Columns.Cast<DataColumn>().ToArray();
        List<string[]> Rows = [Columns.Select(Column => Column.Caption).ToArray()];
        foreach (DataRowView Row in Table.DefaultView)
            Rows.Add(Columns.Select(Column => FormatValue(Row[Column.ColumnName])).ToArray());
        AppendRows(Text, Rows);
        return Text.ToString().TrimEnd();
    }
}
