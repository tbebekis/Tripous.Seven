namespace Tripous.Data;

/// <summary>
/// Executes a registered query and prepares its result for a read-only view.
/// </summary>
public class SelectView
{
    // ● private
    /// <summary>
    /// Converts a filter value using the type declared in the SELECT definition.
    /// </summary>
    static object ConvertFilterValue(object Value, DataFieldType Type)
    {
        if (Value is JsonElement Element)
        {
            Value = Element.ValueKind == JsonValueKind.Null ? null : Element.ToString();
        }

        if (Value == null || Value == DBNull.Value || Value is string Text && string.IsNullOrWhiteSpace(Text))
        {
            return null;
        }

        var Culture = System.Globalization.CultureInfo.InvariantCulture;
        return Type switch
        {
            DataFieldType.String => Convert.ToString(Value, Culture),
            DataFieldType.Integer => Convert.ToInt32(Value, Culture),
            DataFieldType.Int64 => Convert.ToInt64(Value, Culture),
            DataFieldType.Decimal or DataFieldType.Decimal_ => Convert.ToDecimal(Value, Culture),
            DataFieldType.Double => Convert.ToDouble(Value, Culture),
            DataFieldType.Date => Convert.ToDateTime(Value, Culture).Date,
            DataFieldType.DateTime => Convert.ToDateTime(Value, Culture),
            DataFieldType.Boolean => (bool.TryParse(Convert.ToString(Value, Culture), out bool Flag) ? Flag : Convert.ToInt32(Value, Culture) != 0) ? 1 : 0,
            _ => throw new InvalidOperationException($"Unsupported filter type '{Type}'."),
        };
    }
    /// <summary>
    /// Binds active values to registered conditions in descriptor order.
    /// </summary>
    static SqlFilterDefs BindFilters(SelectDef Select, JsonSelectFilters Values)
    {
        SqlFilterDefs Filters = new();
        if (!Select.UseFilters || Values.Count == 0)
        {
            return Filters;
        }

        Dictionary<string, JsonSelectFilter> Active = new(StringComparer.OrdinalIgnoreCase);
        foreach (JsonSelectFilter Filter in Values)
        {
            ArgumentNullException.ThrowIfNull(Filter);
            SqlFilterDef Definition = Select.FilterDefs.Get(Filter.Name);
            Active.Add(Definition.Name, Filter);
        }

        foreach (SqlFilterDef Source in Select.FilterDefs)
        {
            if (!Active.TryGetValue(Source.Name, out JsonSelectFilter Input))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(Input.SelectName) &&
                !string.Equals(Input.SelectName, Select.Name, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Filter SELECT does not match '{Select.Name}'.");
            }

            ConditionOp Condition = Source.ConditionOp;
            if (!string.IsNullOrWhiteSpace(Input.ConditionOp) &&
                (!Enum.TryParse(Input.ConditionOp, true, out Condition) || !AllowsCondition(Source, Condition)))
            {
                throw new ArgumentException($"Unsupported condition operator for filter '{Source.Name}'.");
            }

            BoolOp Operator = Source.BoolOp;
            if (!string.IsNullOrWhiteSpace(Input.BoolOp) &&
                (!Enum.TryParse(Input.BoolOp, true, out Operator) || Operator is not (BoolOp.And or BoolOp.Or)))
            {
                throw new ArgumentException($"Unsupported boolean operator for filter '{Source.Name}'.");
            }

            object Value = null;
            object Value2 = null;
            if (Condition == ConditionOp.In)
            {
                var Items = Input.Value switch
                {
                    JsonElement { ValueKind: JsonValueKind.Array } Array => Array.EnumerateArray().Cast<object>(),
                    IEnumerable List when Input.Value is not string => List.Cast<object>(),
                    _ => throw new ArgumentException($"Filter '{Source.Name}' requires a list of values."),
                };
                Value = Items.Select(Item => ConvertFilterValue(Item, Source.FilterDataType)).ToArray();
            }
            else if (Condition != ConditionOp.Null)
            {
                Value = ConvertFilterValue(Input.Value, Source.FilterDataType);
                if (Condition == ConditionOp.Between)
                {
                    Value2 = ConvertFilterValue(Input.Value2, Source.FilterDataType);
                }

                if (Value == null && Value2 == null)
                {
                    continue;
                }
            }

            Filters.Add(new SqlFilterDef
            {
                Name = Source.Name,
                FieldName = Source.FieldName,
                FilterDataType = Source.FilterDataType,
                BoolOp = Operator,
                ConditionOp = Condition,
                Value = Value,
                Value2 = Value2,
            });
        }

        return Filters;
    }

    /// <summary>
    /// Accepts the operators offered by the data form editors and the registered default.
    /// </summary>
    static bool AllowsCondition(SqlFilterDef Source, ConditionOp Condition)
    {
        if (Condition == Source.ConditionOp)
        {
            return true;
        }

        return Source.FilterDataType switch
        {
            DataFieldType.Boolean => Condition == ConditionOp.Equal,
            DataFieldType.String => Condition is ConditionOp.Equal or ConditionOp.Contains or ConditionOp.StartsWith or ConditionOp.EndsWith,
            _ => Condition is ConditionOp.Equal or ConditionOp.GreaterOrEqual or ConditionOp.LessOrEqual or ConditionOp.Between,
        };
    }

    // ● protected
    /// <summary>
    /// Transforms the result. A replacement table must own its data independently of the input.
    /// </summary>
    protected virtual DataTable PrepareResult(DataTable tblSource)
    {
        return tblSource;
    }

    // ● public
    /// <summary>
    /// Applies registered filters in SQL and returns a table owned by the caller.
    /// </summary>
    public DataTable Execute(IReadOnlyDictionary<string, string> Values = null)
    {
        JsonSelectFilters Filters = new();
        if (Values != null)
        {
            foreach (var Pair in Values)
            {
                Filters.Add(new JsonSelectFilter { Name = Pair.Key, Value = Pair.Value });
            }
        }

        return ExecuteFiltered(Filters);
    }
    /// <summary>
    /// Executes registered conditions with scalar, range or list values supplied by the caller.
    /// </summary>
    public DataTable ExecuteFiltered(JsonSelectFilters Values)
    {
        ArgumentNullException.ThrowIfNull(Values);
        if (Definition == null)
        {
            throw new InvalidOperationException("Create the view through its SelectViewDef before executing it.");
        }

        SelectDef Select = Definition.Select;
        SqlStore Store = SqlStores.CreateSqlStore(string.IsNullOrWhiteSpace(Definition.ConnectionName)
            ? DbConfig.DefaultConnectionName : Definition.ConnectionName);
        SqlFilterDefs Filters = BindFilters(Select, Values);
        SqlParams Params = new();
        string Sql = Select.SqlText;
        if (Filters.Count > 0)
        {
            string Where = SqlWhereFilterFormatter.FormatParameterized(Filters, Params, Sql);
            string InnerSql = SqlTextScanner.PrepareForAppend(Sql, Store.Provider.ServerType);
            Sql = $"select * from ({InnerSql}) X where {Where}";
        }

        DataTable tblSource = Store.Select(Sql, Params);
        try
        {
            DataTable tblResult = PrepareResult(tblSource)
                ?? throw new InvalidOperationException($"Select view '{Definition.Name}' returned no table.");
            tblResult.TableName = Definition.Name;
            if (!ReferenceEquals(tblSource, tblResult))
            {
                tblSource.Dispose();
            }

            return tblResult;
        }
        catch
        {
            tblSource.Dispose();
            throw;
        }
    }

    // ● properties
    /// <summary>
    /// Gets the descriptor governing this instance.
    /// </summary>
    public SelectViewDef Definition { get; internal set; }
}
