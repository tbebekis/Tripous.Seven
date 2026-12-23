/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous;

/// <summary>
/// Validates a single account level or access requirement.
/// </summary>
static public class UserLevels
{
    /// <summary>
    /// Rejects combinations and unassigned IDs, even for unrestricted resources.
    /// </summary>
    static public UserLevel Check(UserLevel Level)
    {
        if (!Enum.IsDefined(Level))
        {
            throw new InvalidOperationException($"Invalid user level ID '{(int)Level}'.");
        }
        return Level;
    }
    /// <summary>
    /// Tests the account level against one required level.
    /// </summary>
    static public bool CanAccess(UserLevel Level, UserLevel Required)
    {
        Check(Level);
        Check(Required);
        return Required == UserLevel.None || Level == UserLevel.God || Level == Required
            || Level == UserLevel.Admin && Required is UserLevel.User or UserLevel.Guest
            || Level == UserLevel.User && Required == UserLevel.Guest;
    }
    /// <summary>
    /// Reads one declared name or numeric ID. Enum.TryParse alone accepts lists of names.
    /// </summary>
    static public bool TryParse(string Text, out UserLevel Level)
    {
        Level = UserLevel.None;
        if (string.IsNullOrWhiteSpace(Text) || Text.Contains(',') || Text.Contains('\0'))
        {
            return false;
        }
        if (!Enum.TryParse(Text, true, out UserLevel Parsed) || !Enum.IsDefined(Parsed))
        {
            return false;
        }
        Level = Parsed;
        return true;
    }
    /// <summary>
    /// Parses a required level and rejects missing or invalid values.
    /// </summary>
    static public UserLevel Parse(string Text)
    {
        if (!TryParse(Text, out UserLevel Level))
        {
            throw new FormatException("Invalid user level.");
        }
        return Level;
    }
    /// <summary>
    /// Reads a stored numeric ID without rounding fractional values or accepting names.
    /// </summary>
    static public UserLevel FromId(object Value)
    {
        if (Value is JsonElement Element)
        {
            Value = Element.ValueKind == JsonValueKind.String ? Element.GetString() : Element.GetRawText();
        }
        if (Value is null or DBNull or bool or char
            || Value is decimal DecimalValue && !decimal.IsInteger(DecimalValue)
            || Value is double DoubleValue && !double.IsInteger(DoubleValue)
            || Value is float SingleValue && !float.IsInteger(SingleValue))
        {
            throw new InvalidOperationException("Invalid user level ID.");
        }
        return Check((UserLevel)Convert.ToInt32(Value, System.Globalization.CultureInfo.InvariantCulture));
    }
}

/// <summary>
/// Handles single levels before the general enum converter can combine names.
/// </summary>
internal sealed class UserLevelConverter : JsonConverter<UserLevel>
{
    /// <summary>
    /// Accepts one level name or an existing numeric ID.
    /// </summary>
    public override UserLevel Read(ref Utf8JsonReader Reader, Type Type, JsonSerializerOptions Options)
    {
        if (Reader.TokenType == JsonTokenType.String && UserLevels.TryParse(Reader.GetString(), out UserLevel Level))
        {
            return Level;
        }
        if (Reader.TokenType == JsonTokenType.Number && Reader.TryGetInt32(out int Id) && Enum.IsDefined((UserLevel)Id))
        {
            return (UserLevel)Id;
        }
        throw new JsonException("Invalid user level.");
    }
    /// <summary>
    /// Writes a validated level using the configured name policy.
    /// </summary>
    public override void Write(Utf8JsonWriter Writer, UserLevel Value, JsonSerializerOptions Options)
    {
        string Name = UserLevels.Check(Value).ToString();
        Writer.WriteStringValue(Options.PropertyNamingPolicy?.ConvertName(Name) ?? Name);
    }
}
