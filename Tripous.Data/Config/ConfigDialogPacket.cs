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
/// <param name="Definition">The setting definition.</param>
/// <param name="Value">The value displayed in the editor.</param>
/// <param name="Choices">Choices for a lookup setting.</param>
public sealed record ConfigDialogEntry(ConfigPropertyDef Definition, string Value, Dictionary<string, string> Choices);

/// <summary>
/// Carries edited values at one scope.
/// </summary>
/// <param name="Scope">The scope to edit.</param>
/// <param name="Values">The settings that changed.</param>
public sealed record ConfigDialogChanges(ConfigScope Scope, Dictionary<string, string> Values);
