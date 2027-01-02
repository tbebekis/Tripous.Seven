using System.Globalization;

namespace Tripous.Data;

/// <summary>
/// Selects the row supplying a declared locator parameter.
/// </summary>
public enum LocatorSourceScope
{
    /// <summary>
    /// Use the edited row.
    /// </summary>
    Row,
    /// <summary>
    /// Use the immediate parent of the edited row.
    /// </summary>
    Master
}

/// <summary>
/// Maps a field to a scalar locator input.
/// </summary>
public class LocatorParameterDef : BaseDef
{
    /// <summary>
    /// Gets or sets the SQL input type.
    /// </summary>
    public DataFieldType DataType { get; set; } = DataFieldType.String;

    /// <summary>
    /// Gets or sets the row supplying the field.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public LocatorSourceScope SourceScope { get; set; }
    /// <summary>
    /// Gets or sets the field read from the source row.
    /// </summary>
    public string SourceField { get; set; }

    /// <summary>
    /// Keeps application parameters separate from runtime context and search values.
    /// </summary>
    public override void CheckDescriptor()
    {
        base.CheckDescriptor();
        DataTableDef.ValidateIdentifier(Name);
        if (Name.IsSameText("Row") || Name.IsSameText("DataRow") ||
            Name.IsSameText("ConnectionName") || Name.IsSameText("TripousLocatorValue"))
        {
            throw new InvalidOperationException($"Reserved locator parameter '{Name}'.");
        }
        if (string.IsNullOrWhiteSpace(SourceField) || !Enum.IsDefined(SourceScope) || !Enum.IsDefined(DataType) ||
            DataType is DataFieldType.None or DataFieldType.Blob)
        {
            throw new InvalidOperationException($"Locator parameter '{Name}' requires a source field and a scalar type.");
        }
    }

    /// <summary>
    /// Converts local and JSON scalars without rounding integer keys or parsing localized text.
    /// </summary>
    internal object Normalize(object Value)
    {
        if (Value is JsonElement Element)
        {
            Value = Element.ValueKind switch
            {
                JsonValueKind.Null => null,
                JsonValueKind.String => Element.GetString(),
                JsonValueKind.Number when DataType is not (DataFieldType.String or DataFieldType.TextBlob) => Element.GetRawText(),
                JsonValueKind.True or JsonValueKind.False => Element.GetBoolean(),
                _ => throw new ArgumentException($"Invalid locator parameter '{Name}'.")
            };
        }
        if (Value is null or DBNull || Value is string Text && string.IsNullOrWhiteSpace(Text))
        {
            return null;
        }
        if (DataType == DataFieldType.Boolean && Value is bool Flag)
        {
            return Flag ? 1 : 0;
        }
        if (DataType is DataFieldType.Date or DataFieldType.DateTime)
        {
            if (Value is DateOnly Day)
            {
                Value = Day.ToDateTime(TimeOnly.MinValue);
            }
            if (Value is DateTime Date)
            {
                return DataType == DataFieldType.Date ? Date.Date : Date;
            }
            string[] Formats = DataType == DataFieldType.Date ? ["yyyy-MM-dd"] :
                ["yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFK"];
            if (Value is string Iso && DateTime.TryParseExact(Iso, Formats, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out DateTime Parsed))
            {
                return Parsed;
            }
            throw new ArgumentException($"Invalid date for locator parameter '{Name}'.");
        }
        if (Value is not (string or byte or sbyte or short or ushort or int or uint or long or ulong or float or double or decimal))
        {
            throw new ArgumentException($"Invalid locator parameter '{Name}'.");
        }

        CultureInfo Culture = CultureInfo.InvariantCulture;
        string Number = Convert.ToString(Value, Culture);
        return DataType switch
        {
            DataFieldType.String or DataFieldType.TextBlob when Value is string => Value,
            DataFieldType.Integer or DataFieldType.Boolean => int.Parse(Number, NumberStyles.AllowLeadingSign, Culture),
            DataFieldType.Int64 => long.Parse(Number, NumberStyles.AllowLeadingSign, Culture),
            DataFieldType.Decimal or DataFieldType.Decimal_ => decimal.Parse(Number, NumberStyles.Float, Culture),
            DataFieldType.Double when double.TryParse(Number, NumberStyles.Float, Culture, out double Real) && double.IsFinite(Real) => Real,
            _ => throw new ArgumentException($"Invalid locator parameter '{Name}'.")
        };
    }
}
