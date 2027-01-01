/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Tests;

/// <summary>
/// Verifies the behavior of general-purpose helpers used by the Desktop layer.
/// </summary>
public class DesktopHelperTests
{
    /// <summary>
    /// Provides flags that exercise the full width of an unsigned enum.
    /// </summary>
    [Flags]
    enum Flags64 : ulong
    {
        None = 0,
        Low = 1,
        High = 1UL << 63,
    }

    // ● public
    /// <summary>
    /// Verifies invariant case-insensitive equality and suffix matching.
    /// </summary>
    [Fact]
    public void ComparesTextIgnoringCase()
    {
        Assert.True("CustomerID".IsSameText("customerid"));
        Assert.True(Sys.IsSameText("CustomerID", "customerid"));
        Assert.True(StringExtensions.IsSameText(null, null));
        Assert.False(StringExtensions.IsSameText(null, ""));
        Assert.True("CustomerID".EndsWithText("id"));
        Assert.False("CustomerCode".EndsWithText("id"));
        Assert.False(" ".EndsWithText(""));
    }
    /// <summary>
    /// Verifies containment of single and combined flags, including the high bit.
    /// </summary>
    [Fact]
    public void ChecksWhichFlagsAreInTheMask()
    {
        Flags64 Mask = Flags64.Low | Flags64.High;
        Assert.True(Flags64.High.In(Mask));
        Assert.True(Mask.In(Mask));
        Assert.False(Mask.In(Flags64.High));
        Assert.True(Flags64.None.In(Mask));
    }
    /// <summary>
    /// Checks both CLR null and the database null marker.
    /// </summary>
    [Fact]
    public void RecognizesNullValues()
    {
        Assert.True(Sys.IsNull(null));
        Assert.True(Sys.IsNull(DBNull.Value));
        Assert.False(Sys.IsNull(""));
        Assert.False(Sys.IsNull(0));
    }
    /// <summary>
    /// Verifies matching column names and missing inputs.
    /// </summary>
    [Fact]
    public void FindsColumnsIgnoringCase()
    {
        using (DataTable Table = new())
        {
            DataColumn Column = Table.Columns.Add("CustomerID");
            Assert.Same(Column, Table.FindColumn("customerid"));
            Assert.Null(Table.FindColumn("missing"));
            Assert.Null(Table.FindColumn(" "));
            Assert.Null(((DataTable)null).FindColumn("CustomerID"));
        }
    }
    /// <summary>
    /// Verifies CLR column types and the classification of 64-bit and decimal fields.
    /// </summary>
    [Fact]
    public void MapsDataFieldTypes()
    {
        Assert.Equal(typeof(long), DataFieldType.Int64.GetNetType());
        Assert.Equal(typeof(decimal), DataFieldType.Decimal_.GetNetType());
        Assert.Equal(typeof(int), DataFieldType.Boolean.GetNetType());
        Assert.Null(DataFieldType.None.GetNetType());
        Assert.Equal(DataFieldType.Int64, typeof(long).GetDataFieldType());
        Assert.Equal(DataFieldType.Blob, typeof(byte[]).GetDataFieldType());
        Assert.True(DataFieldType.Int64.IsNumeric());
        Assert.False(DataFieldType.None.IsNumeric());
        Assert.False(DataFieldType.Boolean.IsNumeric());
    }
    /// <summary>
    /// Completes ISO dates and uses the supplied culture for local dates.
    /// </summary>
    [Theory]
    [InlineData("2030", "2030-01-01", 2030, 1, 1)]
    [InlineData("2030-03-", "2030-03-01", 2030, 3, 1)]
    [InlineData("10/3/2030", "10/03/2030", 2030, 3, 10)]
    public void NormalizesPartialDates(string Text, string Expected, int Year, int Month, int Day)
    {
        var Culture = System.Globalization.CultureInfo.GetCultureInfo("en-GB");
        Assert.True(DateTextNormalizer.TryNormalize(Text, Culture, out string Normalized, out DateTime Date));
        Assert.Equal(Expected, Normalized);
        Assert.Equal(new DateTime(Year, Month, Day), Date);
    }
    /// <summary>
    /// Rejects invalid calendar dates, overflowing years and extra date parts.
    /// </summary>
    [Theory]
    [InlineData("2030-02-29")]
    [InlineData("99999999999-01-01")]
    [InlineData("2030-03-01-02")]
    public void RejectsInvalidDates(string Text)
    {
        var Culture = System.Globalization.CultureInfo.GetCultureInfo("en-GB");
        Assert.False(DateTextNormalizer.TryNormalize(Text, Culture, out string Normalized, out DateTime Date));
        Assert.Empty(Normalized);
        Assert.Equal(default, Date);
    }
    /// <summary>
    /// Verifies acronym-aware captions and plural endings used by form titles.
    /// </summary>
    [Fact]
    public void BuildsDisplayWords()
    {
        Assert.Equal(new[] { "SQL", "Order", "ID" }, "SQLOrderID".SplitToWordList());
        Assert.Equal("Categories", "Category".ToPlural());
        Assert.Equal("Statuses", "Status".ToPlural());
        Assert.Equal("Users", "Users".ToPlural());
        Assert.Equal("Salespeople", "Salespeople".ToPlural());
    }
    /// <summary>
    /// Verifies default display formats and checkbox metadata.
    /// </summary>
    [Fact]
    public void ReadsColumnDisplayDefaults()
    {
        Assert.Equal("0", typeof(long?).GetDefaultFormat());
        Assert.Equal(Sys.Settings.NumericFormat, typeof(decimal).GetDefaultFormat());
        Assert.Equal(Sys.Settings.DateTimeFormat, typeof(DateTime).GetDefaultFormat());
        Assert.Empty(typeof(DataFieldType).GetDefaultFormat());

        DataColumn Column = new("IsActive", typeof(int));
        Assert.False(Column.IsCheckBox());
        Column.ExtendedProperties["IsCheckBox"] = true;
        Assert.True(Column.IsCheckBox());
    }
}
