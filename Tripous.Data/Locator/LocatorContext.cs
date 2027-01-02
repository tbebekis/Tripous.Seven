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
    DataRow fMasterRow;

    /// <summary>
    /// Finds the unique parent by relation fields, including temporary keys on new records.
    /// </summary>
    static DataRow FindMasterRow(DataRow Row)
    {
        if (Row?.Table is not MemTable tblDetail || tblDetail.Master == null ||
            tblDetail.DetailFields.Length == 0 || tblDetail.MasterFields.Length != tblDetail.DetailFields.Length)
        {
            return null;
        }
        DataRow Match = null;
        foreach (DataRow Parent in tblDetail.Master.Rows)
        {
            if (Parent.RowState == DataRowState.Deleted)
            {
                continue;
            }
            bool Matches = true;
            for (int Index = 0; Index < tblDetail.DetailFields.Length; Index++)
            {
                if (!Equals(Row[tblDetail.DetailFields[Index]], Parent[tblDetail.MasterFields[Index]]))
                {
                    Matches = false;
                    break;
                }
            }
            if (Matches)
            {
                if (Match != null)
                {
                    return null;
                }
                Match = Parent;
            }
        }
        return Match;
    }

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
        LocatorContext Result = new(Definition.Name) { SourceModule = SourceModule };
        foreach (var Pair in Params)
        {
            Result.Params.Add(Pair.Key, Pair.Value);
        }
        DataRow Row = (Params.GetValueOrDefault("Row") ?? Params.GetValueOrDefault("DataRow")) as DataRow;
        if (Definition.Parameters.Any(Item => Item.SourceScope == LocatorSourceScope.Master))
        {
            Result.fMasterRow = FindMasterRow(Row);
        }
        Dictionary<string, object> Values = new(StringComparer.OrdinalIgnoreCase);
        foreach (LocatorParameterDef Parameter in Definition.Parameters)
        {
            Parameter.CheckDescriptor();
            if (!Params.TryGetValue(Parameter.Name, out object Value) && Row != null)
            {
                DataRow Source = Parameter.SourceScope == LocatorSourceScope.Master ? Result.fMasterRow : Row;
                Value = Source?[Parameter.SourceField];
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
        if (Params.TryGetValue("Row", out object Target) && !ReferenceEquals(Target, Row))
        {
            return false;
        }
        if (Definition.Parameters.Any(Item => Item.SourceScope == LocatorSourceScope.Master)
            && !ReferenceEquals(fMasterRow, FindMasterRow(Row)))
        {
            return false;
        }
        foreach (LocatorParameterDef Parameter in Definition.Parameters)
        {
            DataRow Source = Parameter.SourceScope == LocatorSourceScope.Master ? fMasterRow : Row;
            if (!Params.TryGetValue(Parameter.Name, out object Value) ||
                !Equals(Value, Parameter.Normalize(Source?[Parameter.SourceField])))
            {
                return false;
            }
        }
        return true;
    }

    // ● properties
    /// <summary>
    /// Gets the registered source module resolved by the remote operation after access checks.
    /// </summary>
    [JsonIgnore]
    public string SourceModule { get; init; }
    /// <summary>
    /// Gets the local parent of a detail supplying master parameters.
    /// </summary>
    [JsonIgnore]
    public DataRow MasterRow => fMasterRow;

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
