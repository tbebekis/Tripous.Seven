/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Base class for Tripous UI bindings.
/// </summary>
public class TripousBinding
{
    // ● private
    /// <summary>
    /// The explicitly assigned data type.
    /// </summary>
    Type fDataType;

    // ● construction
    /// <summary>
    /// Constructor.
    /// </summary>
    public TripousBinding()
    {
    }
    
    // ● public
    /// <summary>
    /// Updates controls synchronously without writing changes back to the row.
    /// Restores the previous refresh state even when the action throws.
    /// </summary>
    public void RunRefreshing(Action Action)
    {
        ArgumentNullException.ThrowIfNull(Action);
        bool Previous = IsRefreshing;
        IsRefreshing = true;
        try
        {
            Action();
        }
        finally
        {
            IsRefreshing = Previous;
        }
    }

    /// <summary>
    /// Returns the bound field name.
    /// </summary>
    /// <returns>The bound field name.</returns>
    override public string ToString() => FieldName;
    
    /// <summary>
    /// Calls the <see cref="DisposeAction"/> handler.
    /// </summary>
    public virtual void Dispose()
    {
        DisposeAction?.Invoke();
    }

    // ● properties
    /// <summary>
    /// The bound field name.
    /// </summary>
    public string FieldName { get; set; }
    /// <summary>
    /// The <see cref="DataColumn"/> of this binding.
    /// </summary>
    public DataColumn DataColumn { get; set; }
    /// <summary>
    /// The <see cref="MemTable"/> of this binding.
    /// </summary>
    public MemTable Table => DataColumn?.Table as MemTable;

    /// <summary>
    /// Optional field definition associated to the binding.
    /// </summary>
    public FieldDef FieldDef { get; set; }
    /// <summary>
    /// The data type of this binding.
    /// </summary>
    public virtual Type DataType
    {
        get
        {
            if (fDataType != null)
                return fDataType;

            if (DataColumn != null)
                return DataColumn.DataType;

            if (FieldDef != null)
                return FieldDef.DataType.GetNetType();

            return null;
        }
        protected set => fDataType = value;
    }
    /// <summary>
    /// The lookup source associated to the binding, if any, else null.
    /// </summary>
    public LookupSource LookupSource { get; set; }
    /// <summary>
    /// Optional locator definition associated to the binding.
    /// </summary>
    public LocatorDef LocatorDef { get; set; }
    /// <summary>
    /// Optional locator target field mapping plan.
    /// </summary>
    public LocatorMapPlan LocatorMapPlan { get; set; }
    /// <summary>
    /// Optional locator source field name used by a display binding.
    /// </summary>
    public string LocatorSourceFieldName { get; set; }
    /// <summary>
    /// Optional reference context menu associated to the binding.
    /// </summary>
    public ReferenceContextMenu ReferenceContextMenu { get; set; }
    /// <summary>
    /// True while refreshing.
    /// </summary>
    public bool IsRefreshing { get; set; }
    /// <summary>
    /// Gets or sets the action called when this binding is disposed.
    /// </summary>
    public Action DisposeAction { get; set; }
}
