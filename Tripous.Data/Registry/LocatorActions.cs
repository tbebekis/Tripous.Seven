namespace Tripous.Data;

/// <summary>
/// Actions offered by a locator's reference menu.
/// </summary>
[Flags]
public enum LocatorActions
{
    /// <summary>Offers no reference menu actions.</summary>
    None = 0,
    /// <summary>Opens the reference list.</summary>
    ShowList = 1,
    /// <summary>Opens the selected record for viewing.</summary>
    View = 2,
    /// <summary>Creates a reference record.</summary>
    Add = 4,
    /// <summary>Edits the selected reference record.</summary>
    Edit = 8,
    /// <summary>Offers all reference actions.</summary>
    All = ShowList | View | Add | Edit,
}
