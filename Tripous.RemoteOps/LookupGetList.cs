/*
 * Tripous.Seven
 * Copyright (c) 2026 Theodoros Bebekis
 *
 * SPDX-License-Identifier: MIT
 * See LICENSE for details.
 */

namespace Tripous.RemoteOps;

/// <summary>
/// Returns the lookup list associated with an accessible module field.
/// </summary>
[RemoteOperation("Lookup.GetList")]
public class LookupGetList : ReferenceRemoteOperation
{
    /// <summary>
    /// Returns a JSON table with lookup keys in Id and display text in Name.
    /// </summary>
    public override RemoteResponse Execute(RemoteRequest Request)
    {
        var (_, _, Field) = GetReference(Request);
        LookupDef Definition = DataRegistry.Lookups.Find(Field.LookupSource)
            ?? throw new ArgumentException("The reference field has no registered lookup.");
        List<LookupItem> Items = Definition.Create().GetList();
        Type KeyType = Field.DataType switch
        {
            DataFieldType.Integer => typeof(int),
            DataFieldType.Int64 => typeof(long),
            DataFieldType.Boolean => typeof(int),
            _ => Items.FirstOrDefault(Item => Item.Value != null && Item.Value != DBNull.Value)?.Value.GetType() ?? typeof(string),
        };

        using (System.Data.DataTable tblLookup = new(Definition.Name))
        {
            tblLookup.Columns.Add("Id", KeyType);
            tblLookup.Columns.Add("Name", typeof(string));
            foreach (LookupItem Item in Items)
            {
                object Value = Item.Value ?? DBNull.Value;
                if (Value != DBNull.Value && (KeyType == typeof(int) || KeyType == typeof(long)))
                {
                    if (Value is bool Choice)
                    {
                        Value = Choice ? 1 : 0;
                    }
                    Value = IntegerKey(Value, KeyType);
                }
                tblLookup.Rows.Add(Value, Item.DisplayText ?? string.Empty);
            }
            tblLookup.AcceptChanges();

            RemoteResponse Response = new();
            Response["Table"] = new JsonDataTable(tblLookup);
            return Response;
        }
    }
}
