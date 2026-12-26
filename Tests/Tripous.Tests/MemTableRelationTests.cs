/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

using System.Globalization;

namespace Tripous.Tests;

/// <summary>
/// Checks comparison settings, composite mappings and nested activation.
/// </summary>
public class MemTableRelationTests
{
    /// <summary>
    /// Creates a table whose key also links to its parent.
    /// </summary>
    static MemTable CreateTable(string Name)
    {
        MemTable tblResult = new(Name) { DetailField = "Id" };
        tblResult.Columns.Add("Id", typeof(string));
        return tblResult;
    }

    /// <summary>
    /// An inactive or stale relation must never match both A and a by accident.
    /// </summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void MismatchedComparisonRejectsUse(bool ActivateFirst, bool ChangeLocale)
    {
        using (MemTable tblMaster = CreateTable("Master"))
        using (MemTable tblDetail = CreateTable("Detail"))
        {
            DataRow First = tblMaster.Rows.Add("A");
            tblMaster.Rows.Add("a");
            tblMaster.CurrentRow = First;
            tblDetail.Rows.Add("A");
            tblDetail.Rows.Add("a");
            tblMaster.AddDetail(tblDetail);
            tblMaster.DetailsActive = ActivateFirst;
            if (ChangeLocale)
            {
                tblMaster.Locale = CultureInfo.GetCultureInfo("el-GR");
            }
            else
            {
                tblMaster.CaseSensitive = true;
            }

            Assert.Throws<InvalidOperationException>(() => tblDetail.GetChildRows(First));
            Assert.Throws<InvalidOperationException>(() => tblMaster.DeleteDetailRows(First));
            Assert.Equal(2, tblDetail.Rows.Count);
            Assert.False(tblDetail.CaseSensitive);
            Assert.Equal(CultureInfo.InvariantCulture, tblDetail.Locale);
            tblMaster.DetailsActive = false;
            tblMaster.DetailsActive = true;
            Assert.Equal(ChangeLocale ? 2 : 1, tblDetail.GetChildRows(First).Length);
            tblMaster.DeleteDetailRows(First);
            Assert.Equal(ChangeLocale ? 0 : 1, tblDetail.Rows.Count);
            if (!ChangeLocale)
            {
                Assert.Equal("a", tblDetail.Rows[0]["Id"]);
            }
        }
    }

    /// <summary>
    /// Preflight checks even empty branches and independent activation boundaries.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IndependentBranchMustBeReactivated(bool ChangeLocale)
    {
        using (MemTable tblRoot = CreateTable("Root"))
        using (MemTable tblFirst = CreateTable("First"))
        using (MemTable tblMiddle = CreateTable("Middle"))
        using (MemTable tblLeaf = CreateTable("Leaf"))
        {
            DataRow Row = tblRoot.Rows.Add("A");
            tblFirst.Rows.Add("A");
            tblRoot.AddDetail(tblFirst);
            tblRoot.AddDetail(tblMiddle);
            tblMiddle.AddDetail(tblLeaf);
            tblMiddle.DetailsActive = true;
            tblRoot.DetailsActive = true;
            tblRoot.DetailsActive = false;
            Assert.True(tblMiddle.DetailsActive);
            if (ChangeLocale)
            {
                tblRoot.Locale = CultureInfo.GetCultureInfo("el-GR");
            }
            else
            {
                tblRoot.CaseSensitive = true;
            }
            Assert.Throws<InvalidOperationException>(() => tblRoot.DetailsActive = true);
            Assert.False(tblRoot.DetailsActive);
            tblMiddle.DetailsActive = false;
            tblRoot.DetailsActive = true;
            if (ChangeLocale)
            {
                tblLeaf.Locale = CultureInfo.InvariantCulture;
            }
            else
            {
                tblLeaf.CaseSensitive = false;
            }
            Assert.Throws<InvalidOperationException>(() => tblRoot.DeleteDetailRows(Row));
            Assert.Equal(1, tblFirst.Rows.Count);
            tblRoot.DetailsActive = false;
            tblRoot.DetailsActive = true;
            tblRoot.DeleteDetailRows(Row);
            Assert.Empty(tblFirst.Rows.Cast<DataRow>());
        }
    }

    /// <summary>
    /// Names differing only in case can resolve to the same column.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RepeatedResolvedColumnsAreInvalid(bool RepeatMaster)
    {
        using (MemTable tblRoot = CreateTable("Root"))
        using (MemTable tblDetail = CreateTable("Detail"))
        {
            tblRoot.Columns.Add("Zone", typeof(int));
            tblDetail.Columns.Add("Zone", typeof(int));
            tblRoot.Columns["Id"].DataType = typeof(int);
            tblDetail.Columns["Id"].DataType = typeof(int);
            DataRow Row = tblRoot.Rows.Add(1, 2);
            tblDetail.MasterFields = ["Id", RepeatMaster ? "id" : "Zone"];
            tblDetail.DetailFields = ["Id", RepeatMaster ? "Zone" : "id"];
            tblRoot.AddDetail(tblDetail);
            Assert.Throws<InvalidOperationException>(() => tblRoot.DetailsActive = true);
            Assert.Throws<InvalidOperationException>(() => tblRoot.DeleteDetailRows(Row));
            tblDetail.MasterFields = ["Id", "Zone"];
            tblDetail.DetailFields = ["Id", "Zone"];
            tblRoot.CaseSensitive = true;
            Assert.Empty(tblDetail.GetChildRows(Row));
        }
    }

    /// <summary>
    /// Releasing the copied root removes only its own contribution to the child.
    /// </summary>
    [Fact]
    public void CopyPreservesActivationCounts()
    {
        using (MemTable tblRoot = CreateTable("Root"))
        using (MemTable tblMiddle = CreateTable("Middle"))
        using (MemTable tblLeaf = CreateTable("Leaf"))
        using (MemTable tblCopy = new())
        {
            tblRoot.AddDetail(tblMiddle);
            tblMiddle.AddDetail(tblLeaf);
            tblMiddle.DetailsActive = true;
            tblRoot.DetailsActive = true;
            tblRoot.DetailsActive = true;
            tblCopy.CopyFrom(tblRoot);
            MemTable tblChild = tblCopy.Details[0];
            tblCopy.DetailsActive = false;
            Assert.True(tblCopy.DetailsActive);
            tblCopy.DetailsActive = false;
            Assert.False(tblCopy.DetailsActive);
            Assert.True(tblChild.DetailsActive);
            Assert.True(tblChild.Details[0].DetailsActive);
            tblChild.DetailsActive = false;
            Assert.False(tblChild.DetailsActive);
            Assert.False(tblChild.Details[0].DetailsActive);
            Assert.True(tblRoot.DetailsActive);
        }
    }

    /// <summary>
    /// Copying a standalone table replaces any previous activation count.
    /// </summary>
    [Fact]
    public void StandaloneCopyReplacesActivationCount()
    {
        using (MemTable tblSource = CreateTable("Source"))
        using (MemTable tblTarget = CreateTable("Target"))
        {
            tblTarget.DetailsActive = true;
            tblTarget.CopyFrom(tblSource);
            Assert.False(tblTarget.DetailsActive);
            tblSource.DetailsActive = true;
            tblSource.DetailsActive = true;
            tblTarget.CopyFrom(tblSource);
            tblTarget.DetailsActive = false;
            Assert.True(tblTarget.DetailsActive);
            tblTarget.DetailsActive = false;
            Assert.False(tblTarget.DetailsActive);
        }
    }

    /// <summary>
    /// A generated key must not replace an inherited whitespace value.
    /// </summary>
    [Fact]
    public void InheritedKeySurvivesGuidGeneration()
    {
        using (MemTable tblRoot = CreateTable("Root"))
        using (MemTable tblDetail = CreateTable("Detail"))
        {
            tblRoot.CurrentRow = tblRoot.Rows.Add("  ");
            tblDetail.AutoGenerateGuidKeys = true;
            tblRoot.AddDetail(tblDetail);
            tblRoot.DetailsActive = true;
            Assert.Equal("  ", tblDetail.NewRow()["Id"]);
        }
    }
}
