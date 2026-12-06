using System.Text.Json;

namespace MiniErp.Lib;

public sealed partial class SampleData
{
    /// <summary>
    /// Loads rows captured from the tERP test fixture after running its two sample installers.
    /// Preserves the source insertion order and maps identities to Seven's seed rows.
    /// </summary>
    void LoadTinyErpData(int Installed, string UserId)
    {
        Dictionary<string, object> Ids = new(StringComparer.OrdinalIgnoreCase)
        {
            ["$SampleUser"] = UserId,
        };

        // Read earlier versions too so references to seeded identities can be resolved on a resumed install.
        for (int Version = 1; Version <= LatestVersion; Version++)
        {
            string ResourceName = $"MiniErp.Lib.SampleData.TinyErp.Version{Version}.json";
            using (Stream Stream = typeof(SampleData).Assembly.GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException($"Sample data resource '{ResourceName}' is missing."))
            using (JsonDocument Document = JsonDocument.Parse(Stream))
            {
                foreach (JsonElement Definition in Document.RootElement.EnumerateArray())
                {
                    LoadTinyErpTable(Definition, Ids, Version > Installed);
                }
            }
        }
    }

    /// <summary>
    /// Inserts fixture records or updates seeded rows while preserving their identifiers.
    /// </summary>
    void LoadTinyErpTable(JsonElement Definition, Dictionary<string, object> Ids, bool Install)
    {
        string Table = Definition.GetProperty("Table").GetString() switch
        {
            "SYS_LANG" => DbConfig.SysLangTableName,
            "SYS_STR_RES" => DbConfig.SysStrResTableName,
            "SYS_NUMBER_SERIES" => DbConfig.SysNumberSeriesTableName,
            string Name => Name,
        };
        string[] Columns = Definition.GetProperty("Columns").EnumerateArray().Select(Column => Column.GetString()).ToArray();
        HashSet<string> DateColumns = Definition.TryGetProperty("DateColumns", out JsonElement DateFields)
            ? DateFields.EnumerateArray().Select(Field => Field.GetString()).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new(StringComparer.OrdinalIgnoreCase);

        DataTableDef.ValidateIdentifier(Table);
        foreach (string Column in Columns)
        {
            DataTableDef.ValidateIdentifier(Column);
        }

        string MatchColumn = Table switch
        {
            "Company" or "DocumentType" or "PersonRoleType" => "Code",
            "ContactType" => "Name",
            _ when Table == DbConfig.SysLangTableName => "Code",
            _ => null,
        };
        foreach (JsonElement Row in Definition.GetProperty("Rows").EnumerateArray())
        {
            if (Table == DbConfig.SysNumberSeriesTableName)
            {
                string Code = Row[1].GetString();
                string Id = FindId(Table, "Code", Code);
                if (string.IsNullOrEmpty(Id))
                {
                    throw new InvalidOperationException($"Sample data number series '{Code}' is missing.");
                }
                Ids[Row[0].GetString()] = Id;
                if (Install)
                {
                    fStore.ExecSql(fTransaction,
                        $"update {Table} set NextNumber = :Next where Code = :Code and NextNumber < :Next",
                        new SqlParams().Add("Next", Row[2].GetInt32()).Add("Code", Code));
                }
                continue;
            }

            string ExistingId = MatchColumn == null ? null : FindId(Table, MatchColumn, Row[Array.IndexOf(Columns, MatchColumn)].GetString());
            if (!string.IsNullOrEmpty(ExistingId))
            {
                Ids[Row[Array.IndexOf(Columns, "Id")].GetString()] = ExistingId;
            }

            if (Install)
            {
                WriteTinyErpRow(Table, Columns, DateColumns, Row, Ids, ExistingId);
            }
        }
    }

    /// <summary>
    /// Writes a fixture row with parameters using the source column's value type.
    /// </summary>
    void WriteTinyErpRow(string Table, string[] Columns, HashSet<string> DateColumns, JsonElement Row,
        Dictionary<string, object> Ids, string ExistingId)
    {
        SqlParams Params = new();
        for (int Index = 0; Index < Columns.Length; Index++)
        {
            string Column = Columns[Index];
            JsonElement Field = Row[Index];
            object Value = Field.ValueKind switch
            {
                JsonValueKind.Null => DBNull.Value,
                JsonValueKind.Number when Field.TryGetInt64(out long Integer) => Integer,
                JsonValueKind.Number => Field.GetDecimal(),
                JsonValueKind.String when DateColumns.Contains(Column) => DateTime.Parse(Field.GetString(), CultureInfo.InvariantCulture),
                JsonValueKind.String when Ids.TryGetValue(Field.GetString(), out object Id) => Id,
                JsonValueKind.String => Field.GetString(),
                _ => throw new InvalidOperationException($"Unsupported sample value in {Table}.{Column}."),
            };
            Params.Add(Column, Value);
        }

        string SqlText;
        if (string.IsNullOrEmpty(ExistingId))
        {
            string Names = string.Join(", ", Columns);
            string Values = string.Join(", ", Columns.Select(Column => ":" + Column));
            SqlText = $"insert into {Table} ({Names}) values ({Values})";
        }
        else
        {
            string Assignments = string.Join(", ", Columns.Where(Column => Column != "Id").Select(Column => $"{Column} = :{Column}"));
            SqlText = $"update {Table} set {Assignments} where Id = :Id";
        }
        fStore.ExecSql(fTransaction, SqlText, Params);
    }
}
