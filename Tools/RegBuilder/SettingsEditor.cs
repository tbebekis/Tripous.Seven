using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using RegBuilder.Lib;

namespace RegBuilder;

/// <summary>Edits the projects in a single RegBuilder settings document.</summary>
sealed class SettingsEditor : Window
{
    readonly TabControl Projects = new();
    readonly TextBlock ErrorText = new() { TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    readonly string FilePath;
    readonly string OriginalText;

    /// <summary>Builds a centered editor for the specified settings file.</summary>
    public SettingsEditor(string FilePath, string OriginalText)
    {
        this.FilePath = FilePath;
        this.OriginalText = OriginalText;
        Title = $"RegBuilder Settings – {Path.GetFileName(FilePath)}";
        Width = 820;
        Height = 710;
        MinWidth = 470;
        MinHeight = 425;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Button AddButton = new() { Content = "Add project" };
        Button RemoveButton = new() { Content = "Remove project" };
        Button SaveButton = new() { Content = "Save", IsDefault = true };
        Button CancelButton = new() { Content = "Cancel", IsCancel = true };
        AddButton.Click += AddProject;
        RemoveButton.Click += RemoveProject;
        SaveButton.Click += Save;
        CancelButton.Click += Cancel;

        StackPanel Toolbar = new() { Orientation = Orientation.Horizontal, Spacing = 8, Children = { AddButton, RemoveButton } };
        StackPanel Actions = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { SaveButton, CancelButton } };
        Grid Layout = new() { RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto"), RowSpacing = 8, Margin = new Thickness(12) };
        Grid.SetRow(Projects, 1);
        Grid.SetRow(ErrorText, 2);
        Grid.SetRow(Actions, 3);
        Layout.Children.Add(Toolbar);
        Layout.Children.Add(Projects);
        Layout.Children.Add(ErrorText);
        Layout.Children.Add(Actions);
        Content = Layout;

        SettingsGeneration.Project[] Entries = OriginalText == null
            ? [NewProject()] : SettingsGeneration.Read(OriginalText).Projects;
        foreach (SettingsGeneration.Project Project in Entries)
        {
            AddProjectTab(Project);
        }
        Projects.SelectedIndex = 0;
    }

    /// <summary>Creates a project with an initial version and output folder.</summary>
    static SettingsGeneration.Project NewProject()
    {
        return new SettingsGeneration.Project { SchemaVersion = 1, OutputFolderPath = "Registry" };
    }

    /// <summary>Adds a project and switches to its tab.</summary>
    void AddProject(object Sender, RoutedEventArgs Event)
    {
        AddProjectTab(NewProject());
        Projects.SelectedIndex = Projects.Items.Count - 1;
    }

    /// <summary>Removes the selected project from the edit session.</summary>
    void RemoveProject(object Sender, RoutedEventArgs Event)
    {
        if (Projects.SelectedItem is TabItem Tab && Projects.Items.Count > 1)
        {
            int Index = Projects.SelectedIndex;
            Projects.Items.Remove(Tab);
            Projects.SelectedIndex = Math.Min(Index, Projects.Items.Count - 1);
            for (int I = 0; I < Projects.Items.Count; I++)
            {
                ((TabItem)Projects.Items[I]).Header = $"Project {I + 1}";
            }
        }
    }

    /// <summary>Builds a tab with the supported project settings.</summary>
    void AddProjectTab(SettingsGeneration.Project Project)
    {
        TextBox Schema = new() { Text = Project.SchemaFilePath };
        TextBox Namespace = new() { Text = Project.NamespaceName };
        NumericUpDown Version = new() { Value = Project.SchemaVersion, Minimum = 1, Maximum = int.MaxValue, FormatString = "0" };
        TextBox Output = new() { Text = Project.OutputFolderPath };
        TextBox References = new()
        {
            Text = string.Join(Environment.NewLine, Project.ReferenceFilePaths ?? []),
            AcceptsReturn = true, MinHeight = 80, PlaceholderText = "One SQL file path per line",
            VerticalContentAlignment = VerticalAlignment.Top
        };

        TextBox Assemblies = new()
        {
            Text = string.Join(Environment.NewLine, Project.AssemblyFilePaths ?? []),
            AcceptsReturn = true, MinHeight = 80, PlaceholderText = "One .NET assembly path per line",
            VerticalContentAlignment = VerticalAlignment.Top
        };

        string[] TargetNames = Project.TargetNames ?? ["Data", "Desktop"];
        CheckBox Data = new() { Content = "Data", IsChecked = TargetNames.Contains("Data", StringComparer.OrdinalIgnoreCase) };
        CheckBox Desktop = new() { Content = "Desktop", IsChecked = TargetNames.Contains("Desktop", StringComparer.OrdinalIgnoreCase) };
        CheckBox Web = new() { Content = "Web", IsChecked = TargetNames.Contains("Web", StringComparer.OrdinalIgnoreCase) };
        StackPanel Targets = new() { Orientation = Orientation.Horizontal, Spacing = 16, Children = { Data, Desktop, Web } };

        StackPanel SchemaField = new() { Spacing = 3 };
        StackPanel VersionField = new() { Spacing = 3 };
        AddField(SchemaField, "Schema File Path", Schema);
        AddField(VersionField, "Schema Version", Version);
        Grid SchemaRow = new() { ColumnDefinitions = new ColumnDefinitions("*,125"), ColumnSpacing = 8 };
        Grid.SetColumn(VersionField, 1);
        SchemaRow.Children.Add(SchemaField);
        SchemaRow.Children.Add(VersionField);

        StackPanel Fields = new() { Spacing = 5, Margin = new Thickness(0, 8, 8, 0), Children = { SchemaRow } };
        AddField(Fields, "Namespace Name", Namespace);
        Fields.Children.Add(new Label { Content = "Targets", FontSize = 12 });
        Fields.Children.Add(Targets);
        StackPanel ReferenceFiles = new() { Spacing = 3 };
        StackPanel ReferenceAssemblies = new() { Spacing = 3 };
        AddField(ReferenceFiles, "Reference SQL Files", References);
        AddField(ReferenceAssemblies, "Reference Assemblies", Assemblies);
        Grid ReferenceRow = new() { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };
        Grid.SetColumn(ReferenceAssemblies, 1);
        ReferenceRow.Children.Add(ReferenceFiles);
        ReferenceRow.Children.Add(ReferenceAssemblies);
        Fields.Children.Add(ReferenceRow);
        AddField(Fields, "Output Folder", Output);
        Fields.Children.Add(new TextBlock { Text = "Relative paths start at the settings file’s folder.", FontSize = 12 });

        TextBox Json = new()
        {
            IsReadOnly = true, AcceptsReturn = true, FontFamily = Avalonia.Media.FontFamily.Parse("monospace"),
            VerticalContentAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 0, 0)
        };
        TabControl Views = new();
        Views.Items.Add(new TabItem { Header = "Project", Content = new ScrollViewer { Content = Fields } });
        Views.Items.Add(new TabItem { Header = "Output JSON", Content = Json });
        Func<SettingsGeneration.Project> ReadProject = () =>
        {
            List<string> Selected = [];
            if (Data.IsChecked == true)
            {
                Selected.Add("Data");
            }
            if (Desktop.IsChecked == true)
            {
                Selected.Add("Desktop");
            }

            if (Web.IsChecked == true)
            {
                Selected.Add("Web");
            }

            return new SettingsGeneration.Project
            {
                SchemaFilePath = Schema.Text?.Trim(),
                NamespaceName = Namespace.Text?.Trim(),
                SchemaVersion = (int)(Version.Value ?? 1),
                OutputFolderPath = Output.Text?.Trim(),
                TargetNames = Selected.ToArray(),
                ReferenceFilePaths = ReadPaths(References),
                AssemblyFilePaths = ReadPaths(Assemblies)
            };
        };

        Views.SelectionChanged += (_, Event) =>
        {
            if (ReferenceEquals(Event.Source, Views) && Views.SelectedIndex == 1)
            {
                Json.Text = SettingsGeneration.DescribeOutputs(ReadProject());
            }
        };
        Projects.Items.Add(new TabItem
        {
            Header = $"Project {Projects.Items.Count + 1}",
            Tag = ReadProject,
            Content = Views
        });
    }

    /// <summary>Associates a field with its visible and accessible label.</summary>
    static void AddField(StackPanel Panel, string Caption, Control Field)
    {
        Panel.Children.Add(new Label { Content = Caption, Target = Field, FontSize = 12 });
        Panel.Children.Add(Field);
    }

    /// <summary>Reads one path per nonempty line.</summary>
    static string[] ReadPaths(TextBox Field)
    {
        return (Field.Text ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    /// <summary>Saves the document and keeps the editor open if validation or writing fails.</summary>
    void Save(object Sender, RoutedEventArgs Event)
    {
        try
        {
            List<SettingsGeneration.Project> Entries = [];
            foreach (TabItem Tab in Projects.Items.OfType<TabItem>())
            {
                var ReadProject = (Func<SettingsGeneration.Project>)Tab.Tag;
                Entries.Add(ReadProject());
            }

            string Json = SettingsGeneration.Serialize(new SettingsGeneration.Settings { Projects = Entries.ToArray() });
            if (OriginalText != null && File.ReadAllText(FilePath) != OriginalText)
            {
                throw new IOException("The settings file changed outside RegBuilder. Reopen it before editing.");
            }

            string TemporaryPath = FilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(TemporaryPath, Json);
                File.Move(TemporaryPath, FilePath, overwrite: OriginalText != null);
            }
            finally
            {
                File.Delete(TemporaryPath);
            }

            Close(true);
        }
        catch (Exception Error)
        {
            ErrorText.Text = Error.Message;
        }
    }

    /// <summary>Closes the editing session without saving.</summary>
    void Cancel(object Sender, RoutedEventArgs Event)
    {
        Close(false);
    }
}
