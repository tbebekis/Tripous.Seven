/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Data;

/// <summary>
/// Holds the detail tables associated with one master table.
/// </summary>
public class DetailList : System.Collections.ObjectModel.Collection<MemTable>
{
    // ● private fields
    readonly MemTable fMaster;
    int fActiveCount;

    // ● private
    void Master_CurrentRowChanged(object Sender, EventArgs Args)
    {
        RefreshFromMaster();
    }
    /// <summary>
    /// Validates every descendant relation before activation or recursive deletion.
    /// </summary>
    internal void CheckSubtree(MemTable ActivationSource = null)
    {
        // A newly activated list propagates the inherited settings. An already
        // active list keeps its children's settings, even if its own master changes.
        bool Inherit = ActivationSource != null && !Active;
        MemTable ComparisonMaster = Inherit ? null : ActivationSource ?? fMaster;
        foreach (MemTable Detail in this)
        {
            Detail.CheckRelation(fMaster, ComparisonMaster);
            Detail.Details.CheckSubtree(Inherit ? ActivationSource : null);
        }
    }
    /// <summary>
    /// Uses the master's text comparison settings before synchronizing the detail.
    /// String keys are then compared with the same locale and case sensitivity.
    /// </summary>
    void ActivateDetail(MemTable Detail)
    {
        Detail.Locale = fMaster.Locale;
        Detail.CaseSensitive = fMaster.CaseSensitive;
        Detail.Details.Active = true;
        Detail.MasterRowChanged();
    }

    // ● internal
    /// <summary>
    /// Checks whether a detail can be added without changing either table.
    /// </summary>
    internal void CheckCanAdd(MemTable Detail)
    {
        ArgumentNullException.ThrowIfNull(Detail);
        if (Detail.Master != null || base.Contains(Detail))
            throw new InvalidOperationException("The detail table already has a master.");
        MemTable Root = fMaster;
        while (Root.Master != null)
            Root = Root.Master;
        for (MemTable Table = fMaster; Table != null; Table = Table.Master)
        {
            if (ReferenceEquals(Table, Detail))
                throw new InvalidOperationException("A master-detail relationship cannot contain a cycle.");
        }
        HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase);
        foreach (MemTable Table in Root.GetTreeAsFlatList())
        {
            if (!Names.Add(Table.TableName))
                throw new InvalidOperationException($"The table tree already contains more than one table named '{Table.TableName}'.");
        }
        foreach (MemTable Table in Detail.GetTreeAsFlatList())
        {
            if (!Names.Add(Table.TableName))
                throw new ArgumentException($"The table tree already contains a table named '{Table.TableName}'.", nameof(Detail));
        }
        if (Active)
        {
            Detail.CheckRelation(fMaster, null);
            Detail.Details.CheckSubtree(fMaster);
        }
    }
    /// <summary>
    /// Refreshes active detail filters from the current master row.
    /// </summary>
    internal void RefreshFromMaster()
    {
        if (Active)
        {
            foreach (MemTable Detail in this)
                Detail.MasterRowChanged();
        }
    }

    // ● overrides
    /// <summary>
    /// Connects an eligible detail table to the master.
    /// If the relationship is already active, validates the new branch before attaching
    /// it and synchronizes it with the current master row after attachment.
    /// </summary>
    protected override void InsertItem(int Index, MemTable Detail)
    {
        CheckCanAdd(Detail);
        base.InsertItem(Index, Detail);
        for (int Count = 0; Count < fMaster.EventsDisableCount; Count++)
            Detail.EventsDisabled = true;
        Detail.SetMaster(fMaster);
        if (Active)
            ActivateDetail(Detail);
    }
    /// <summary>
    /// Disconnects a detail while preserving its own detail relationships.
    /// </summary>
    protected override void RemoveItem(int Index)
    {
        MemTable Detail = this[Index];
        if (Active)
            Detail.Details.Active = false;
        base.RemoveItem(Index);
        Detail.SetMaster(null);
        Detail.DetailRowFilter = "";
        for (int Count = 0; Count < fMaster.EventsDisableCount; Count++)
            Detail.EventsDisabled = false;
    }
    /// <summary>
    /// Disconnects all details from this master.
    /// </summary>
    protected override void ClearItems()
    {
        while (Count > 0)
            RemoveItem(Count - 1);
    }
    /// <summary>
    /// Replacing a detail must use the same connection checks as adding one.
    /// </summary>
    protected override void SetItem(int Index, MemTable Detail)
    {
        throw new NotSupportedException("Remove the existing detail before adding another one.");
    }

    // ● constructor
    /// <summary>
    /// Creates the detail collection for a master table.
    /// </summary>
    internal DetailList(MemTable Master)
    {
        fMaster = Master;
        fMaster.CurrentRowChanged += Master_CurrentRowChanged;
    }

    // ● public
    /// <summary>
    /// Returns whether the specified table is a direct detail.
    /// </summary>
    public new bool Contains(MemTable Detail) => base.Contains(Detail);
    /// <summary>
    /// Returns whether a direct detail with the specified name exists.
    /// </summary>
    public bool Contains(string TableName) => Find(TableName) != null;
    /// <summary>
    /// Finds a direct detail by name, ignoring case, or returns null.
    /// </summary>
    public MemTable Find(string TableName)
    {
        return this.FirstOrDefault(Detail => string.Equals(Detail.TableName, TableName, StringComparison.OrdinalIgnoreCase));
    }
    /// <summary>
    /// Gets a direct detail by name, or throws if it is not found.
    /// </summary>
    public MemTable Get(string TableName)
    {
        return Find(TableName) ?? throw new KeyNotFoundException($"Table '{TableName}' was not found in '{fMaster.TableName}' details.");
    }

    // ● properties
    /// <summary>
    /// Includes the single activation contributed by an active parent.
    /// </summary>
    internal int ActiveCount
    {
        get
        {
            return fActiveCount;
        }
    }

    /// <summary>
    /// Activates or deactivates the relationships using a nested counter.
    /// Create the master and detail columns before the first activation.
    /// The first activation synchronizes the detail views. The final deactivation
    /// removes their master filters.
    /// </summary>
    public bool Active
    {
        get => fActiveCount > 0;
        set
        {
            if (value)
            {
                if (fActiveCount == 0)
                {
                    CheckSubtree(fMaster);
                    fActiveCount++;
                    foreach (MemTable Detail in this)
                        ActivateDetail(Detail);
                }
                else
                    fActiveCount++;
            }
            else if (fActiveCount > 0)
            {
                fActiveCount--;
                if (fActiveCount == 0)
                {
                    foreach (MemTable Detail in this)
                    {
                        Detail.Details.Active = false;
                        Detail.DetailRowFilter = "";
                    }
                }
            }
        }
    }
}
