namespace Tripous.Data;

/// <summary>
/// Specifies how a date or date-time field is displayed and edited.
/// </summary>
public enum DateTimeDisplayMode
{
    /// <summary>
    /// Uses the field type's normal presentation.
    /// </summary>
    Default,
    /// <summary>
    /// Displays and edits the date portion.
    /// </summary>
    DateOnly,
    /// <summary>
    /// Displays and edits the time portion.
    /// </summary>
    TimeOnly,
    /// <summary>
    /// Displays the date and time separately while binding both to the same field.
    /// </summary>
    SeparateDateAndTime,
}
