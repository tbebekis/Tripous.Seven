using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using AvaloniaEdit;
using AvaloniaEdit.Highlighting;
using Tripous.Avalon.Desktop;
using RegBuilder.Lib;

namespace RegBuilder;

public partial class MainWindow : Window
{
    /// <summary>Creates the editor, settings controls and output tabs.</summary>
    public MainWindow()
    {
        InitializeComponent();
        SqlInput.SyntaxHighlighting = HighlightingManager.Instance.GetDefinitionByExtension(".sql");
        OutputTabs.SelectionChanged += OutputSelectionChanged;
        RecentSettings.SelectionChanged += RecentSettingsChanged;
        LogBox.Initialize(edtLog);
        LogBox.AppendLine("Application started.");
        LoadRecentSettings();
    }

    /// <summary>Inserts clipboard text at the cursor in the SQL editor.</summary>
    async void PasteSql(object Sender, RoutedEventArgs Event)
    {
        if (Clipboard == null)
        {
            return;
        }

        try
        {
            string Text = await Clipboard.TryGetTextAsync();
            if (!string.IsNullOrEmpty(Text))
            {
                SqlInput.SelectedText = Text;
            }

            SqlInput.TextArea.Focus();
        }
        catch (Exception Error)
        {
            LogBox.AppendLine($"Could not paste SQL: {Error.Message}");
        }
    }

    /// <summary>Generates a preview without writing to disk.</summary>
    async void GeneratePreview(object Sender, RoutedEventArgs Event)
    {
        string Sql = SqlInput.Text ?? "";
        string Namespace = NamespaceInput.Text?.Trim() ?? "";
        int Version = (int)(VersionInput.Value ?? 0);
        if (await RunAsync(() => SourceGenerator.Generate(Sql, Namespace, Version), "Generated"))
        {
            InputTabs.SelectedItem = SettingsTab;
            OutputTabs.SelectedIndex = OutputTabs.Items.Count > 1 ? 1 : 0;
        }
    }

    /// <summary>Runs the same settings workflow as the terminal and displays the generated files.</summary>
    async void GenerateFromSettings(object Sender, RoutedEventArgs Event)
    {
        if (RecentSettings.SelectedItem is string FilePath)
        {
            RememberSettings(FilePath);
            await RunAsync(() => SettingsGeneration.Run(FilePath), "Generated and copied");
        }
    }

    /// <summary>Runs generation in the background and refreshes the output views.</summary>
    async Task<bool> RunAsync(Func<IReadOnlyDictionary<string, string>> Generate, string Completed)
    {
        InputTabs.IsEnabled = false;
        LogBox.AppendLine("Generating…");
        try
        {
            IReadOnlyDictionary<string, string> Files = await Task.Run(Generate);
            OutputTabs.Items.Clear();
            string[] FileNames = Files.Keys.Select(Path.GetFileName).ToArray();
            bool Preview = Files.Keys.All(PathName => !Path.IsPathRooted(PathName));
            string Summary = $"{Completed} {Files.Count.ToString(CultureInfo.InvariantCulture)} files.";
            AddOutputTab("Project Log", Summary + Environment.NewLine + string.Join(Environment.NewLine, Files.Keys), null, false);

            string[] Categories = ["Schema", "Registry", "Modules", "Forms", "WebForms", "Lookups", "LookupSources", "Locators", "CodeProviders"];
            for (int Category = 0; Category < Categories.Length; Category++)
            {
                var Artifacts = Files.Where(File => GetOutputCategory(File.Key) == Categories[Category]).ToArray();
                foreach ((string PathName, string Content) in Artifacts)
                {
                    string FileName = Path.GetFileName(PathName);
                    string Caption = Artifacts.Length == 1 ? Categories[Category] : Path.GetFileNameWithoutExtension(FileName);
                    if (FileNames.Count(Name => Name == FileName) > 1)
                    {
                        Caption += $" ({Path.GetFileName(Path.GetDirectoryName(PathName))})";
                    }

                    AddOutputTab(Caption, Content, Preview ? null : PathName, true);
                }
            }

            OutputTabs.SelectedIndex = 0;
            LogBox.AppendLine(Summary);
            return true;
        }
        catch (Exception Error)
        {
            LogBox.AppendLine($"Generation failed: {Error.Message}");
            return false;
        }
        finally
        {
            InputTabs.IsEnabled = true;
        }
    }

    /// <summary>Gets the artifact category for a generated source filename.</summary>
    static string GetOutputCategory(string FilePath)
    {
        string Name = Path.GetFileNameWithoutExtension(FilePath);
        int Dot = Name.IndexOf('.');
        if (Dot >= 0)
        {
            return Name[(Dot + 1)..];
        }

        return Name.StartsWith("SchemaVersion", StringComparison.Ordinal) ? "Schema" : "Registry";
    }

    /// <summary>Displays generated source or the generation summary in its own tab.</summary>
    void AddOutputTab(string Caption, string Text, string FilePath, bool Source)
    {
        TabItem Tab = new()
        {
            Header = Caption switch
            {
                "WebForms" => "Web Forms",
                "LookupSources" => "Lookup Sources",
                "CodeProviders" => "Code Providers",
                _ => Caption
            },
            Tag = FilePath,
            Content = new TextEditor
            {
                Text = Text,
                IsReadOnly = true,
                ShowLineNumbers = Source,
                FontFamily = FontFamily.Parse("monospace"),
                SyntaxHighlighting = Source ? HighlightingManager.Instance.GetDefinition("C#") : null
            }
        };
        if (FilePath != null)
        {
            ToolTip.SetTip(Tab, FilePath);
        }

        OutputTabs.Items.Add(Tab);
    }

    /// <summary>Opens the selected generated file’s destination directory.</summary>
    async void OpenOutputFolder(object Sender, RoutedEventArgs Event)
    {
        if (OutputTabs.SelectedItem is TabItem { Tag: string FilePath })
        {
            string DirectoryPath = Path.GetDirectoryName(FilePath);
            try
            {
                if (!await Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(DirectoryPath)))
                {
                    LogBox.AppendLine($"Could not open output folder: {DirectoryPath}");
                }
            }
            catch (Exception Error)
            {
                LogBox.AppendLine(Error.Message);
            }
        }
    }

    /// <summary>Enables copying when a generated file is selected.</summary>
    void OutputSelectionChanged(object Sender, SelectionChangedEventArgs Event)
    {
        CopyButton.IsEnabled = OutputTabs.SelectedItem is TabItem;
        OpenOutputButton.IsEnabled = OutputTabs.SelectedItem is TabItem { Tag: string };
    }

    /// <summary>Copies the selected output to the system clipboard.</summary>
    async void CopyOutput(object Sender, RoutedEventArgs Event)
    {
        if (OutputTabs.SelectedItem is TabItem { Content: TextEditor Editor } && Clipboard != null)
        {
            try
            {
                await Clipboard.SetTextAsync(Editor.Text);
                LogBox.AppendLine("Copied the selected output.");
            }
            catch (Exception Error)
            {
                LogBox.AppendLine(Error.Message);
            }
        }
    }
}
