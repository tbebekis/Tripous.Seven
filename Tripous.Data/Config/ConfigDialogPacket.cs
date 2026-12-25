namespace Tripous.Data;

/// <summary>
/// Carries editable settings grouped by scope.
/// </summary>
public sealed class ConfigDialogPacket
{
    /// <summary>
    /// Keeps the implicit name fallback out of packet JSON without changing standalone descriptors.
    /// </summary>
    sealed class ScopesConverter : JsonConverter<Dictionary<ConfigScope, ConfigDialogEntry[]>>
    {
        /// <summary>
        /// Reads the usual scope dictionary. Missing title keys remain unset.
        /// </summary>
        public override Dictionary<ConfigScope, ConfigDialogEntry[]> Read(ref Utf8JsonReader Reader, Type TypeToConvert,
            JsonSerializerOptions Options)
        {
            return JsonSerializer.Deserialize<Dictionary<ConfigScope, ConfigDialogEntry[]>>(ref Reader, Options);
        }
        /// <summary>
        /// Applies the explicit title rule only while writing this packet's scopes.
        /// </summary>
        public override void Write(Utf8JsonWriter Writer, Dictionary<ConfigScope, ConfigDialogEntry[]> Value,
            JsonSerializerOptions Options)
        {
            JsonSerializerOptions PacketOptions = new(Options);
            PacketOptions.TypeInfoResolver = Options.TypeInfoResolver.WithAddedModifier(Info =>
            {
                if (Info.Type != typeof(ConfigPropertyDef))
                {
                    return;
                }

                foreach (JsonPropertyInfo Property in Info.Properties)
                {
                    if (Property.AttributeProvider is PropertyInfo Member && Member.Name == nameof(ConfigPropertyDef.TitleKey))
                    {
                        var ShouldSerialize = Property.ShouldSerialize;
                        Property.ShouldSerialize = (Instance, Key) => !((ConfigPropertyDef)Instance).IsTitleKeyEmpty
                            && (ShouldSerialize == null || ShouldSerialize(Instance, Key));
                        break;
                    }
                }
            });
            JsonSerializer.Serialize(Writer, Value, PacketOptions);
        }
    }

    /// <summary>
    /// Gets the settings available at each editable scope.
    /// </summary>
    [JsonConverter(typeof(ScopesConverter))]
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
