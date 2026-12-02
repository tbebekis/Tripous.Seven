namespace Tripous.Avalon.Desktop;

/// <summary>
/// Displays the date portion of a DateTime source value.
/// </summary>
internal class GroupGridDatePartColumn(string FieldName, bool PreserveTime) : GroupGridDateColumn
{
    /// <summary>
    /// Reads a date-time value from a typed column or a provider's text projection.
    /// </summary>
    static internal DateTime? GetDateTime(object Value)
    {
        if (Value is DateTime Date)
            return Date;
        return Value is string Text && DateTime.TryParse(Text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out Date) ? Date : null;
    }
    /// <inheritdoc />
    public override string SourceMember => FieldName;
    /// <inheritdoc />
    public override object GetDisplayValue(object Value) => GetDateTime(Value)?.Date;
    /// <inheritdoc />
    public override object GetSourceValue(object Value, object CurrentValue)
    {
        if (Value is not DateTime Date)
            return null;
        if (PreserveTime && CurrentValue is DateTime Current)
            return DateTime.SpecifyKind(Date.Date.Add(Current.TimeOfDay), Current.Kind);
        return Date.Date;
    }
}

/// <summary>
/// Displays the time portion of a DateTime source value.
/// </summary>
internal class GroupGridTimePartColumn(string FieldName, bool PreserveDate) : GroupGridColumn
{
    /// <inheritdoc />
    public override string SourceMember => FieldName;
    /// <inheritdoc />
    public override object GetDisplayValue(object Value) => GroupGridDatePartColumn.GetDateTime(Value)?.TimeOfDay;
    /// <inheritdoc />
    public override object ParseValue(object Value)
    {
        if (Value == null || Value == DBNull.Value || Value is string Text && string.IsNullOrWhiteSpace(Text))
            return null;
        if (Value is TimeSpan Time)
            return Time;
        return TimeOnly.Parse(Convert.ToString(Value, CultureInfo.CurrentCulture), CultureInfo.CurrentCulture).ToTimeSpan();
    }
    /// <inheritdoc />
    public override object GetSourceValue(object Value, object CurrentValue)
        => Value is TimeSpan Time ? (PreserveDate && CurrentValue is DateTime Current ? Current.Date : new DateTime(2000, 1, 1)).Add(Time) : null;
}
