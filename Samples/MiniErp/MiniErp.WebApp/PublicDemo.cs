namespace MiniErp.WebApp;

/// <summary>
/// Defines the public MiniErp demo account and the browser operations it can use.
/// </summary>
internal static class PublicDemo
{
    internal const string UserName = "demo";
    internal const string Password = "tripous";
    internal const string SnapshotVersionKey = "MiniErp.PublicDemo.ReleaseVersion";

    static readonly HashSet<string> fAllowedOperations = new(StringComparer.OrdinalIgnoreCase)
    {
        "App.GetCommands",
        "App.GetStringResources",
        "App.GetWebForm",
        "App.GetWebForms",
        "App.SaveTheme",
        "Dashboard.Load",
        "SelectView.Execute",
        "DataModule.Initialize",
        "DataModule.SelectList",
        "DataModule.Edit",
        "DataModule.GetFactBoxes",
        "DataModule.Insert",
        "DataModule.Commit",
        "DataModule.Delete",
        "Document.Calculate",
        "Document.Post",
        "Document.Transform",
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
    /// <summary>
    /// Keeps reference data and configuration readable while allowing business records and documents.
    /// </summary>
    internal static bool CanWrite(ModuleDef Module, bool IsDocument)
    {
        return IsDocument || Module.Name is "Person" or "Product" or "Project" or "Asset" or "FixedAsset";
    }
}
