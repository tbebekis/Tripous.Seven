namespace Tripous.Avalon.Desktop;

/// <summary>
/// Supplies asynchronous load, save and delete operations for the translation form.
/// </summary>
/// <param name="Load">Loads the table and language columns.</param>
/// <param name="Save">Saves a value by language ID and resource key.</param>
/// <param name="Delete">Deletes a resource key and its translations.</param>
public sealed record ResourceTranslationSource(
    Func<Task<DataTable>> Load, Func<string, string, string, Task> Save, Func<string, Task> Delete);
