namespace Tripous.Data;

/// <summary>
/// Carries editable settings grouped by scope.
/// </summary>
public sealed class ConfigDialogPacket
{
    /// <summary>
    /// Gets the settings available at each editable scope.
    /// </summary>
    public Dictionary<ConfigScope, ConfigDialogEntry[]> Scopes { get; init; } = new();
}

/// <summary>
/// Describes one editable setting and its displayed value.
/// </summary>
public sealed record ConfigDialogEntry
{
    // ● constructor
    /// <summary>
    /// Initializes a new ConfigDialogEntry instance.
    /// </summary>
    /// <param name="Definition">The setting definition.</param>
    /// <param name="Value">The value displayed in the editor.</param>
    /// <param name="Choices">Choices for a lookup setting.</param>
    public ConfigDialogEntry(ConfigPropertyDef Definition, string Value, Dictionary<string, string> Choices)
    {
        this.Definition = Definition;
        this.Value = Value;
        this.Choices = Choices;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(out ConfigPropertyDef Definition, out string Value, out Dictionary<string, string> Choices)
    {
        Definition = this.Definition;
        Value = this.Value;
        Choices = this.Choices;
    }

    // ● properties
    /// <summary>
    /// The setting definition.
    /// </summary>
    public ConfigPropertyDef Definition { get; init; }
    /// <summary>
    /// The value displayed in the editor.
    /// </summary>
    public string Value { get; init; }
    /// <summary>
    /// Choices for a lookup setting.
    /// </summary>
    public Dictionary<string, string> Choices { get; init; }
}

/// <summary>
/// Carries edited values at one scope.
/// </summary>
public sealed record ConfigDialogChanges
{
    // ● constructor
    /// <summary>
    /// Initializes a new ConfigDialogChanges instance.
    /// </summary>
    /// <param name="Scope">The scope to edit.</param>
    /// <param name="Values">The settings that changed.</param>
    public ConfigDialogChanges(ConfigScope Scope, Dictionary<string, string> Values)
    {
        this.Scope = Scope;
        this.Values = Values;
    }

    // ● public
    /// <summary>
    /// Returns the values in constructor order.
    /// </summary>
    public void Deconstruct(out ConfigScope Scope, out Dictionary<string, string> Values)
    {
        Scope = this.Scope;
        Values = this.Values;
    }

    // ● properties
    /// <summary>
    /// The scope to edit.
    /// </summary>
    public ConfigScope Scope { get; init; }
    /// <summary>
    /// The settings that changed.
    /// </summary>
    public Dictionary<string, string> Values { get; init; }
}
