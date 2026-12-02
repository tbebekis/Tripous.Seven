/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Describes a configuration property definition.
/// <para>
/// A configuration property definition contains only metadata,
/// such as display information, security requirements, value type,
/// and default value. Actual values are stored separately and may
/// exist at different scopes (System, Company, User).
/// </para>
/// <para>
/// Examples:
/// * Trade.DefaultPaymentMethodId
/// * Trade.DefaultPaymentTermId
/// * Ui.Theme
/// * Sales.LineGridLayout
/// </para>
/// </summary>
public class ConfigPropertyDef : BaseDef
{
    // ● public methods
    /// <summary>
    /// Returns true when this definition supports the specified configuration scope.
    /// </summary>
    public bool SupportsScope(ConfigScope Scope)
    {
        ConfigScopeFlags Flag = Scope switch
        {
            ConfigScope.System => ConfigScopeFlags.System,
            ConfigScope.Company => ConfigScopeFlags.Company,
            ConfigScope.User => ConfigScopeFlags.User,
            _ => ConfigScopeFlags.None
        };
        return Flag != ConfigScopeFlags.None && (Scopes & Flag) == Flag;
    }

    /// <summary>
    /// Validates the configuration descriptor.
    /// </summary>
    public override void CheckDescriptor()
    {
        base.CheckDescriptor();
        if (!Enum.IsDefined(Kind))
            throw new InvalidOperationException($"Configuration property '{Name}' has an invalid value kind.");
        if (Scopes == ConfigScopeFlags.None || (Scopes & ~ConfigScopeFlags.All) != 0)
            throw new InvalidOperationException($"Configuration property '{Name}' requires valid scopes.");
    }

    /// <summary>
    /// Returns whether the current user meets the property's access requirements.
    /// </summary>
    public bool CanAccess(UserContext Context)
    {
        UserLevel Level = Context?.CurrentUser?.UserLevel ?? UserLevel.None;
        if ((Level & UserLevel.Admin) != 0)
            Level |= UserLevel.User;
        if ((Level & UserLevel.User) != 0)
            Level |= UserLevel.Guest;
        return (Level & UserLevel.God) != 0 || (Level & SecurityLevel) == SecurityLevel;
    }

    // ● properties
    /// <summary>
    /// Gets or sets the UI group name used when displaying configuration properties in configuration dialogs.
    /// </summary>
    public string GroupName { get; set; }
    /// <summary>
    /// Gets or sets the minimum user level required to view or modify this configuration property.
    /// </summary>
    public UserLevel SecurityLevel { get; set; }
    /// <summary>
    /// Gets or sets the value kind of the property. Determines how the value is edited, validated, serialized and displayed.
    /// </summary>
    public ConfigValueKind Kind { get; set; }
    /// <summary>
    /// Gets or sets the default value used when no stored value exists.
    /// </summary>
    public string DefaultValue { get; set; }
    /// <summary>
    /// Gets or sets the configuration scopes where this property is visible and editable.
    /// </summary>
    public ConfigScopeFlags Scopes { get; set; } = ConfigScopeFlags.All;
    /// <summary>
    /// Gets or sets an optional type name mapping descriptor based on property classification rules.
    /// <para>
    /// Usage depends on the Kind:
    /// * Lookup: Lookup source name.
    /// * Enum: Enum lookup name or enum type name.
    /// * Object: CLR type name or serializer key.
    /// Ignored for simple scalar value kinds.
    /// </para>
    /// </summary>
    public string TypeName { get; set; }
    /// <summary>
    /// Gets or sets the class name of a desktop editor used for complex configuration values.
    /// </summary>
    public string EditorClassName { get; set; }
    /// <summary>
    /// Gets or sets a callback that is invoked when a value is applied to this property.
    /// </summary>
    [JsonIgnore]
    public Action<ConfigPropertyDef, string> ApplyValueFunc { get; set; }
}
