/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// JSON contract for a locator definition.
/// </summary>
public class JsonLocatorDef
{
    // ● constructor
    /// <summary>
    /// Constructor.
    /// </summary>
    public JsonLocatorDef()
    {
    }
    /// <summary>
    /// Constructor.
    /// </summary>
    public JsonLocatorDef(LocatorDef Source)
    {
        if (Source != null)
        {
            Name = Source.Name;
            KeyField = Source.KeyField;
            Form = Source.Form;
            AllowedActions = Source.AllowedActions;
            WebForm = Source.WebForm;
            MinimumSearchLength = Source.MinimumSearchLength;
            MaximumResultCount = Source.MaximumResultCount;
            SingleRowSearchFields.AddRange(Source.GetSearchFields(IsMultiRow: false));
            MultiRowSearchFields.AddRange(Source.GetSearchFields(IsMultiRow: true));
            ResultFields.AddRange(Source.GetResultFields());
            if (!ResultFields.Contains(KeyField, StringComparer.OrdinalIgnoreCase))
                ResultFields.Insert(0, KeyField);
            ListVisibleFields.AddRange(Source.GetListVisibleFields());

            foreach (LocatorParameterDef Parameter in Source.Parameters)
            {
                Parameters.Add(new JsonLocatorParameter
                {
                    Name = Parameter.Name,
                    DataType = Parameter.DataType,
                    SourceScope = Parameter.SourceScope,
                    SourceField = Parameter.SourceField
                });
            }

            foreach (LocatorFieldDef FieldDef in Source.Fields)
                Fields.Add(new JsonLocatorField(FieldDef));
        }
    }
    /// <summary>
    /// Constructor.
    /// </summary>
    public JsonLocatorDef(LocatorDef Source, LocatorMapPlan MapPlan)
        : this(Source)
    {
        this.MapPlan = new JsonLocatorMapPlan(MapPlan);
    }

    // ● properties
    /// <summary>
    /// Gets or sets the row bindings without exposing SQL or runtime values.
    /// </summary>
    public List<JsonLocatorParameter> Parameters { get; set; } = [];

    /// <summary>
    /// The locator name.
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// The key field name.
    /// </summary>
    public string KeyField { get; set; } = "Id";
    /// <summary>
    /// Actions offered by the locator menu.
    /// </summary>
    public LocatorActions AllowedActions { get; set; } = LocatorActions.All;
    /// <summary>
    /// The desktop form name.
    /// </summary>
    public string Form { get; set; } = string.Empty;
    /// <summary>
    /// The web form name.
    /// </summary>
    public string WebForm { get; set; } = string.Empty;
    /// <summary>
    /// The minimum search text length.
    /// </summary>
    public int MinimumSearchLength { get; set; }
    /// <summary>
    /// The maximum result row count.
    /// </summary>
    public int MaximumResultCount { get; set; }
    /// <summary>
    /// Optional table-specific mapping plan.
    /// </summary>
    public JsonLocatorMapPlan MapPlan { get; set; }
    /// <summary>
    /// The locator fields.
    /// </summary>
    public List<JsonLocatorField> Fields { get; set; } = [];
    /// <summary>
    /// The fields used by a single-row locator UI.
    /// </summary>
    public List<string> SingleRowSearchFields { get; set; } = [];
    /// <summary>
    /// The fields used by a multi-row locator UI.
    /// </summary>
    public List<string> MultiRowSearchFields { get; set; } = [];
    /// <summary>
    /// The fields returned by locator execution.
    /// </summary>
    public List<string> ResultFields { get; set; } = [];
    /// <summary>
    /// The fields displayed by locator list UIs.
    /// </summary>
    public List<string> ListVisibleFields { get; set; } = [];
}

/// <summary>
/// Describes one locator input for remote editors.
/// </summary>
public class JsonLocatorParameter
{
    /// <summary>
    /// Gets or sets the declared parameter name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the declared DataFieldType.
    /// </summary>
    public DataFieldType DataType { get; set; }

    /// <summary>
    /// Gets or sets the source row. An omitted scope denotes the edited row.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public LocatorSourceScope SourceScope { get; set; }

    /// <summary>
    /// Gets or sets the source field on the selected row.
    /// </summary>
    public string SourceField { get; set; }
}
