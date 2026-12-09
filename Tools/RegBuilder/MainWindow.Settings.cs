using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Tripous.Avalon.Desktop;

namespace RegBuilder;

public partial class MainWindow
{
    static readonly FilePickerFileType SettingsFileType = new("JSON settings") { Patterns = ["*.json"] };
    static readonly StringComparer PathComparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    readonly string RecentFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RegBuilder", "RecentSettings.json");
    readonly List<string> RecentPaths = [];

    /// <summary>Loads saved settings paths and selects the most recently used file.</summary>
    void LoadRecentSettings()
    {
        try
        {
            if (File.Exists(RecentFilePath))
            {
                string[] Paths = JsonSerializer.Deserialize<string[]>(File.ReadAllText(RecentFilePath)) ?? [];
                RecentPaths.AddRange(Paths.Where(File.Exists).Distinct(PathComparer).Take(12));
            }
        }
        catch (Exception Error)
        {
            LogBox.AppendLine($"Loading recent settings failed: {Error.Message}");
        }

        RefreshRecentSettings(RecentPaths.FirstOrDefault());
    }

    /// <summary>Updates the recent-file selector and its available commands.</summary>
    void RefreshRecentSettings(string SelectedPath)
    {
        RecentSettings.ItemsSource = RecentPaths.ToArray();
        RecentSettings.SelectedItem = SelectedPath;
        UpdateSettingsCommands();
    }

    /// <summary>Records changes to the recent settings list for the next launch.</summary>
    void SaveRecentSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(RecentFilePath));
            File.WriteAllText(RecentFilePath, JsonSerializer.Serialize(RecentPaths));
        }
        catch (Exception Error)
        {
            LogBox.AppendLine($"Saving recent settings failed: {Error.Message}");
        }
    }

    /// <summary>Moves the specified file to the top of the recent settings list.</summary>
    void RememberSettings(string FilePath)
    {
        RecentPaths.RemoveAll(PathName => PathComparer.Equals(PathName, FilePath));
        RecentPaths.Insert(0, FilePath);
        if (RecentPaths.Count > 12)
        {
            RecentPaths.RemoveAt(12);
        }

        RefreshRecentSettings(FilePath);
        SaveRecentSettings();
    }

    /// <summary>Enables file operations when a recent settings file is selected.</summary>
    void UpdateSettingsCommands()
    {
        bool Selected = RecentSettings.SelectedItem is string;
        EditSettingsButton.IsEnabled = Selected;
        DeleteSettingsButton.IsEnabled = Selected;
        GenerateFilesButton.IsEnabled = Selected;
    }

    /// <summary>Updates the settings commands when the selected recent file changes.</summary>
    void RecentSettingsChanged(object Sender, SelectionChangedEventArgs Event)
    {
        UpdateSettingsCommands();
    }

    /// <summary>Adds an existing JSON file to the recent settings list.</summary>
    async void BrowseSettings(object Sender, RoutedEventArgs Event)
    {
        try
        {
            IReadOnlyList<IStorageFile> Files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open RegBuilder settings",
                AllowMultiple = false,
                FileTypeFilter = [SettingsFileType]
            });

            if (Files.Count > 0)
            {
                string FilePath = Files[0].TryGetLocalPath()
                    ?? throw new InvalidOperationException("Select a settings file on the local file system.");
                RememberSettings(FilePath);
                LogBox.AppendLine($"Opened settings: {FilePath}");
            }
        }
        catch (Exception Error)
        {
            LogBox.AppendLine(Error.Message);
        }
    }

    /// <summary>Chooses a destination and opens a new settings document for editing.</summary>
    async void InsertSettings(object Sender, RoutedEventArgs Event)
    {
        try
        {
            IStorageFile FileEntry = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "New RegBuilder settings file",
                SuggestedFileName = "RegBuilder.settings.json",
                DefaultExtension = "json",
                FileTypeChoices = [SettingsFileType]
            });

            if (FileEntry != null)
            {
                string FilePath = FileEntry.TryGetLocalPath()
                    ?? throw new InvalidOperationException("Select a path on the local file system.");
                if (File.Exists(FilePath))
                {
                    throw new IOException("A settings file already exists at that path. Open it to edit it.");
                }

                await EditSettingsFile(FilePath, null);
            }
        }
        catch (Exception Error)
        {
            LogBox.AppendLine(Error.Message);
        }
    }

    /// <summary>Opens the selected settings file in the project editor.</summary>
    async void EditSettings(object Sender, RoutedEventArgs Event)
    {
        if (RecentSettings.SelectedItem is string FilePath)
        {
            try
            {
                await EditSettingsFile(FilePath, File.ReadAllText(FilePath));
            }
            catch (Exception Error)
            {
                LogBox.AppendLine(Error.Message);
            }
        }
    }

    /// <summary>Refreshes the recent settings list after a successful save.</summary>
    async Task EditSettingsFile(string FilePath, string OriginalText)
    {
        if (await new SettingsEditor(FilePath, OriginalText).ShowDialog<bool>(this))
        {
            RememberSettings(FilePath);
            LogBox.AppendLine($"Saved settings: {FilePath}");
        }
    }

    /// <summary>Deletes the selected settings file after confirming its exact path.</summary>
    async void DeleteSettings(object Sender, RoutedEventArgs Event)
    {
        if (RecentSettings.SelectedItem is string FilePath)
        {
            try
            {
                if (await MessageBox.YesNo($"Delete this settings file from disk?\n\n{FilePath}", this))
                {
                    File.Delete(FilePath);
                    RecentPaths.RemoveAll(PathName => PathComparer.Equals(PathName, FilePath));
                    RefreshRecentSettings(RecentPaths.FirstOrDefault());
                    SaveRecentSettings();
                    LogBox.AppendLine($"Deleted settings: {FilePath}");
                }
            }
            catch (Exception Error)
            {
                LogBox.AppendLine(Error.Message);
            }
        }
    }
}
