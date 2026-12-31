namespace MiniCrm.WebApp;

/// <summary>
/// Defines the public MiniCrm demo account and the browser operations it can use.
/// </summary>
internal static class PublicDemo
{
    internal const string UserName = "demo";
    internal const string Password = "tripous";
    internal const string SnapshotVersionKey = "MiniCrm.PublicDemo.ReleaseVersion";

    static readonly HashSet<string> fAllowedOperations = new(StringComparer.OrdinalIgnoreCase)
    {
        "App.GetCommands",
        "App.GetStringResources",
        "App.GetWebForm",
        "App.GetWebForms",
        "App.SaveTheme",
        "DataModule.Initialize",
        "DataModule.SelectList",
        "DataModule.Edit",
        "DataModule.GetFactBoxes",
        "DataModule.Insert",
        "DataModule.Commit",
        "DataModule.Delete",
        "Locator.GetInfo",
        "Locator.Execute",
        "Lookup.GetList",
    };

    // ● static internal
    /// <summary>
    /// Checks the current profile against the shared demo identity and its exact role.
    /// </summary>
    internal static bool IsDemoUser(AppUser User)
    {
        return User != null && User.UserName.IsSameText(UserName) && User.UserLevel == UserLevel.User;
    }
    /// <summary>
    /// Allows the WebDesk operations needed for normal demo use.
    /// </summary>
    internal static bool AllowsOperation(string Name)
    {
        return Name != null && fAllowedOperations.Contains(Name);
    }
}
