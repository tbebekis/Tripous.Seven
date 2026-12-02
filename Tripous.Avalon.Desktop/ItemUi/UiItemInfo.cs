/*
 * Tripous.Avalon
 * Copyright (c) Theo Bebekis
 *
 * Licensed under the Tripous License.
 * See License.txt for details.
 */

namespace Tripous.Avalon.Desktop;

/// <summary>
/// Creates and populates the metadata objects used while building an item page UI.
/// </summary>
static public class UiItemInfo
{
    /// <summary>
    /// Creates the root UI information object for the top table and its visible details.
    /// </summary>
    static public UiTableInfo CreateTopTableUiInfo(DataModule Module)
    {
        return CreateTopTableUiInfo(Module.ModuleDef.Table, Module.GetTable);
    }
    /// <summary>
    /// Creates UI information for a table.
    /// </summary>
    static public UiTableInfo CreateUiTableInfo(TableDef TableDef, DataModule Module)
    {
        UiTableInfo Result = new();
        Result.TableDef = TableDef;
        Result.Table = Module.GetTable(TableDef.Name);
        return Result;
    }
    /// <summary>
    /// Adds visible detail table information to the root UI information object.
    /// <para>One-to-one details and multi-row details are collected separately while the table tree is traversed recursively.</para>
    /// </summary>
    static public void AddDetailUiInfo(UiTableInfo RootUiInfo, TableDef ParentTableDef, DataModule Module)
    {
        AddDetailUiInfo(RootUiInfo, ParentTableDef, Module.GetTable);
    }
    /// <summary>
    /// Creates detail table UI information.
    /// </summary>
    static public UiDetailTableInfo CreateDetailTableUiInfo(TableDef ParentTableDef, TableDef TableDef, DataModule Module)
    {
        UiDetailTableInfo Result = new();
        Result.ParentTableDef = ParentTableDef;
        Result.TableDef = TableDef;
        Result.Table = Module.GetTable(TableDef.Name);
        return Result;
    }
    /// <summary>
    /// Creates item metadata using the working tables supplied by a form data source.
    /// </summary>
    static internal UiTableInfo CreateTopTableUiInfo(TableDef Definition, Func<string, MemTable> GetTable)
    {
        UiTableInfo Root = new()
        {
            TableDef = Definition,
            Table = GetTable(Definition.Name),
        };
        AddDetailUiInfo(Root, Definition, GetTable);
        return Root;
    }
    /// <summary>
    /// Appends the visible detail metadata for a working table tree.
    /// </summary>
    static void AddDetailUiInfo(UiTableInfo Root, TableDef Parent, Func<string, MemTable> GetTable)
    {
        foreach (TableDef Detail in Parent.Details)
        {
            if (!Detail.IsUiVisible)
            {
                continue;
            }

            MemTable Table = GetTable(Detail.Name);
            if (Detail.IsOneToOne)
            {
                Root.OneToOneList.Add(new UiTableInfo { TableDef = Detail, Table = Table });
            }
            else
            {
                Root.DetailList.Add(new UiDetailTableInfo { ParentTableDef = Parent, TableDef = Detail, Table = Table });
            }

            AddDetailUiInfo(Root, Detail, GetTable);
        }
    }
    /// <summary>
    /// Adds the runtime association between a field and its generated control.
    /// </summary>
    static public void AddFieldUiInfo(UiTableInfo TableUiInfo, FieldDef Field, Control Control)
    {
        TableUiInfo.FieldList.Add(new UiFieldInfo
        {
            TableDef = TableUiInfo.TableDef,
            FieldDef = Field,
            FieldName = Field.Name,
            Control = Control,
            Table = TableUiInfo.Table
        });
    }
}
