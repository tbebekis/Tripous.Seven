namespace MiniErp.RemApp;

/// <summary>
/// Loads dashboard and query results from the MiniErp API.
/// </summary>
static internal class RemoteReadModels
{
    // ● static internal
    /// <summary>
    /// Reconstructs read-only result tables from the API packet.
    /// </summary>
    static internal async Task<IReadOnlyList<DataTable>> LoadAsync(WebApiClient Api, string Operation,
        string ViewName = null, JsonSelectFilters Filters = null)
    {
        RemoteRequest Request = new()
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = Operation,
            ClientType = RemoteClientType.Desktop,
        };
        Request["ViewName"] = ViewName;
        Request["Filters"] = Filters;
        JsonObject Response = await Api.ExecuteAsync(Request);
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "Could not load data.");
        }

        List<DataTable> Tables = [];
        try
        {
            foreach (JsonDataTable Packet in Json.Deserialize<JsonDataTable[]>(Response["Tables"].ToJsonString()))
            {
                DataTable tbl = new(Packet.Name);
                Tables.Add(tbl);
                foreach (JsonDataColumn Column in Packet.Columns)
                {
                    tbl.Columns.Add(Column.Name, ((DataFieldType)Column.DataType).GetNetType()).Caption = Column.Title;
                }

                Packet.RowsTo(tbl);
            }

            return Tables;
        }
        catch
        {
            foreach (DataTable tbl in Tables)
            {
                tbl.Dispose();
            }

            throw;
        }
    }
}
