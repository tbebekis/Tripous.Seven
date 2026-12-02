namespace Tripous.Avalon.Desktop;

/// <summary>
/// Supplies asynchronous load, save and delete operations for the translation form.
/// </summary>
public sealed record ResourceTranslationSource
{
    // ● constructor
    /// <summary>
    /// Initializes a new ResourceTranslationSource instance.
    /// </summary>
    /// <param name="Load">Loads the table and language columns.</param>
    /// <param name="Save">Saves a value by language ID and resource key.</param>
    /// <param name="Delete">Deletes a resource key and its translations.</param>
    public ResourceTranslationSource(
        Func<Task<DataTable>> Load,
        Func<string, string, string, Task> Save,
        Func<string, Task> Delete)
    {
        this.Load = Load;
        this.Save = Save;
        this.Delete = Delete;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(
        out Func<Task<DataTable>> Load,
        out Func<string, string, string, Task> Save,
        out Func<string, Task> Delete)
    {
        Load = this.Load;
        Save = this.Save;
        Delete = this.Delete;
    }

    // ● properties
    /// <summary>
    /// Loads the table and language columns.
    /// </summary>
    public Func<Task<DataTable>> Load { get; init; }
    /// <summary>
    /// Saves a value by language ID and resource key.
    /// </summary>
    public Func<string, string, string, Task> Save { get; init; }
    /// <summary>
    /// Deletes a resource key and its translations.
    /// </summary>
    public Func<string, Task> Delete { get; init; }
}
