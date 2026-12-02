using Tripous;
using Tripous.Avalon.Desktop;

namespace HelloTripous;

/// <summary>
/// Stores preferences for the Hello Tripous demo.
/// </summary>
public class AppSettings
{
    // ● public
    /// <summary>
    /// Loads the preferences from AppSettings.json in the application's data directory.
    /// </summary>
    public void Load()
    {
        Json.LoadFromFile(this, Sys.GetAppFilePath("AppSettings.json"));
    }
    /// <summary>
    /// Saves the preferences to AppSettings.json in the application's data directory.
    /// </summary>
    public void Save()
    {
        Json.SaveToFile(this, Sys.GetAppFilePath("AppSettings.json"));
    }

    // ● properties
    /// <summary>
    /// Gets or sets the theme selected for the application.
    /// </summary>
    public string Theme { get; set; } = Ui.SDarkTheme;
}
