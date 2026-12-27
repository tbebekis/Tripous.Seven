/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Context of a locator resolution operation.
/// </summary>
public class LocatorContext
{
    // ● private
    string fLocatorName;
    Dictionary<string, object> fParams;

    // ● constructor
    /// <summary>
    /// Constructor.
    /// </summary>
    public LocatorContext()
    {
    }
    /// <summary>
    /// Constructor.
    /// </summary>
    public LocatorContext(string LocatorName)
    {
        this.LocatorName = LocatorName;
    }

    /// <summary>
    /// Captures the current row for local subclasses and a separate snapshot of declared inputs.
    /// </summary>
    public static LocatorContext FromRow(LocatorDef Definition, DataRow Row)
    {
        LocatorContext Context = new(Definition.Name);
        if (Row != null)
        {
            Context.Params["Row"] = Row;
            Context.Params["DataRow"] = Row;
        }
        return Context.Bind(Definition);
    }

    /// <summary>
    /// Binds explicit or row values without retaining them on a reusable request.
    /// </summary>
    internal LocatorContext Bind(LocatorDef Definition)
    {
        if (Definition.Parameters.Count == 0)
        {
            return this;
        }
        LocatorContext Result = new(Definition.Name);
        foreach (var Pair in Params)
        {
            Result.Params.Add(Pair.Key, Pair.Value);
        }
        DataRow Row = (Params.GetValueOrDefault("Row") ?? Params.GetValueOrDefault("DataRow")) as DataRow;
        Dictionary<string, object> Values = new(StringComparer.OrdinalIgnoreCase);
        foreach (LocatorParameterDef Parameter in Definition.Parameters)
        {
            Parameter.CheckDescriptor();
            if (!Params.TryGetValue(Parameter.Name, out object Value) && Row != null)
            {
                Value = Row[Parameter.SourceField];
            }
            Value = Parameter.Normalize(Value);
            // The wire representation of a date has no time component.
            Values.Add(Parameter.Name, Parameter.DataType == DataFieldType.Date && Value is DateTime Date
                ? DateOnly.FromDateTime(Date) : Value);
            Result.Params[Parameter.Name] = Value;
        }
        Result.Parameters = new ReadOnlyDictionary<string, object>(Values);
        return Result;
    }

    /// <summary>
    /// Checks that an asynchronous response still belongs to the current input values.
    /// </summary>
    public bool Matches(LocatorDef Definition, DataRow Row)
    {
        if (Parameters.Count == 0)
        {
            return Definition.Parameters.Count == 0;
        }
        if (Row == null || Row.RowState is DataRowState.Deleted or DataRowState.Detached)
        {
            return false;
        }
        return Definition.Parameters.All(Parameter =>
            Params.TryGetValue(Parameter.Name, out object Value) &&
            Equals(Value, Parameter.Normalize(Row[Parameter.SourceField])));
    }

    // ● properties
    /// <summary>
    /// Gets only the captured scalar inputs suitable for remote execution.
    /// </summary>
    public IReadOnlyDictionary<string, object> Parameters { get; private set; } = ReadOnlyDictionary<string, object>.Empty;

    /// <summary>
    /// Gets or sets the locator name.
    /// </summary>
    public string LocatorName
    {
        get => fLocatorName;
        set => fLocatorName = value;
    }
    /// <summary>
    /// Gets the context parameters.
    /// <para>Use this dictionary for runtime execution hints that are not part of the locator descriptor identity, e.g. a <c>ConnectionName</c> override.</para>
    /// </summary>
    public Dictionary<string, object> Params => fParams ??= new(StringComparer.OrdinalIgnoreCase);
}
