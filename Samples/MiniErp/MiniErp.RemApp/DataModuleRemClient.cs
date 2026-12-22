namespace MiniErp.RemApp;

/// <summary>
/// Sends list, edit and commit operations for a registered server data module.
/// </summary>
public sealed class DataModuleRemClient
{
    // ● private fields
    readonly WebApiClient fApi;
    readonly string fModuleName;
    readonly IRegistryItemFinder fRegistryFinder;

    // ● constructor
    /// <summary>
    /// Stores the API client, module name and registry used by this remote module.
    /// </summary>
    public DataModuleRemClient(WebApiClient Api, string ModuleName, IRegistryItemFinder RegistryFinder)
    {
        fApi = Api;
        fModuleName = ModuleName;
        fRegistryFinder = RegistryFinder;
    }

    // ● private
    /// <summary>
    /// Creates a request with a fresh request ID and the target module name.
    /// </summary>
    RemoteRequest CreateRequest(string OperationName)
    {
        RemoteRequest Request = new()
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = OperationName,
            ClientType = RemoteClientType.Desktop,
        };
        Request["ModuleName"] = fModuleName;
        return Request;
    }
    /// <summary>
    /// Reads a result packet from an operation that must succeed.
    /// </summary>
    static T ReadPacket<T>(JsonObject Response, string Name) where T : class
    {
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            string ErrorText = Response["ErrorText"]?.GetValue<string>();
            throw new InvalidOperationException(ErrorText ?? "The remote operation failed.");
        }

        JsonNode Packet = Response[Name];
        if (Packet == null)
        {
            throw new InvalidOperationException($"The API response did not contain {Name}.");
        }

        return Json.Deserialize<T>(Packet.ToJsonString());
    }

    /// <summary>
    /// Creates a request scoped to a field in the module's table tree.
    /// </summary>
    RemoteRequest CreateReferenceRequest(string OperationName, FieldDef Field)
    {
        RemoteRequest Request = CreateRequest(OperationName);
        Request["TableName"] = Field.TableDef.Name;
        Request["ReferenceField"] = Field.Name;
        return Request;
    }
    /// <summary>
    /// Creates the in-memory column layout for a server table packet.
    /// </summary>
    static internal void BuildPacketColumns(DataTable tblTarget, JsonDataTable Packet)
    {
        foreach (JsonDataColumn Column in Packet.Columns)
        {
            Type ColumnType = ((DataFieldType)Column.DataType).GetNetType()
                ?? throw new InvalidOperationException($"Unsupported column: {Column.Name}.");
            tblTarget.Columns.Add(Column.Name, ColumnType);
        }
    }

    // ● public
    /// <summary>
    /// Loads the default list for the server module.
    /// </summary>
    public async Task<JsonDataTable> ListAsync(CancellationToken Cancellation = default)
    {
        return await ListAsync(null, null, Cancellation);
    }
    /// <summary>
    /// Loads a registered list with the active filters supplied by the form.
    /// </summary>
    public async Task<JsonDataTable> ListAsync(string SelectName, JsonSelectFilters Filters, CancellationToken Cancellation = default)
    {
        RemoteRequest Request = CreateRequest("DataModule.SelectList");
        if (!string.IsNullOrEmpty(SelectName))
        {
            Request["SelectName"] = SelectName;
        }

        if (Filters != null && Filters.Count > 0)
        {
            Request["Filters"] = Filters;
        }

        JsonObject Response = await fApi.ExecuteAsync(Request, Cancellation);
        return ReadPacket<JsonDataTable>(Response, "Table");
    }
    /// <summary>
    /// Deletes the selected item on the server.
    /// </summary>
    public async Task DeleteAsync(string Id, CancellationToken Cancellation = default, string ExpectedRowVersion = null)
    {
        RemoteRequest Request = CreateRequest("DataModule.Delete");
        Request["Id"] = Id;
        if (ExpectedRowVersion != null)
        {
            Request["ExpectedRowVersion"] = ExpectedRowVersion;
        }
        JsonObject Response = await fApi.ExecuteAsync(Request, Cancellation);
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "The API could not delete the item.");
        }
    }
    /// <summary>
    /// Loads an item with its detail tables.
    /// </summary>
    public async Task<JsonDataModule> EditAsync(string Id, CancellationToken Cancellation = default)
    {
        RemoteRequest Request = CreateRequest("DataModule.Edit");
        Request["Id"] = Id;
        JsonObject Response = await fApi.ExecuteAsync(Request, Cancellation);
        return ReadPacket<JsonDataModule>(Response, "DataModule");
    }
    /// <summary>
    /// Requests a new row using the current working tree and the selected parent.
    /// </summary>
    public async Task<JsonDataTable> GetRowDefaultsAsync(string TableName, string ParentId, JsonDataModule Packet,
        CancellationToken Cancellation = default)
    {
        RemoteRequest Request = CreateRequest("DataModule.GetRowDefaults");
        Request["TableName"] = TableName;
        if (ParentId != null)
        {
            Request["ParentId"] = ParentId;
        }

        Request["DataModule"] = Packet;
        JsonObject Response = await fApi.ExecuteAsync(Request, Cancellation);
        return ReadPacket<JsonDataTable>(Response, "Table");
    }
    /// <summary>
    /// Loads the choices for a registered lookup field.
    /// </summary>
    public async Task<LookupSource> LoadLookupAsync(FieldDef Field, CancellationToken Cancellation = default)
    {
        RemoteRequest Request = CreateReferenceRequest("Lookup.GetList", Field);
        JsonObject Response = await fApi.ExecuteAsync(Request, Cancellation);
        JsonDataTable Packet = ReadPacket<JsonDataTable>(Response, "Table");
        LookupDef Definition = fRegistryFinder.FindLookup(Field.LookupSource)
            ?? throw new KeyNotFoundException($"Lookup '{Field.LookupSource}' was not found.");
        LookupSource Source = new();
        Source.Initialize(Definition);
        Source.ClearList();
        List<LookupItem> Items = Source.GetList();

        using (DataTable tblChoices = new())
        {
            BuildPacketColumns(tblChoices, Packet);
            Packet.RowsTo(tblChoices);
            foreach (DataRow Row in tblChoices.Rows)
            {
                object Key = Row["Id"];
                bool IsNull = Key == DBNull.Value;
                Items.Add(new LookupItem(IsNull ? null : Key, Row.Field<string>("Name"), IsNull));
            }
        }

        return Source;
    }
    /// <summary>
    /// Executes the locator registered for the supplied field.
    /// </summary>
    public async Task<LocatorResult> SearchLocatorAsync(FieldDef Field, LocatorRequest Search, CancellationToken Cancellation = default)
    {
        RemoteRequest Request = CreateReferenceRequest("Locator.Execute", Field);
        Request["KeyValue"] = Search.KeyValue;
        Request["SearchTerm"] = Search.SearchTerm;
        Request["SearchField"] = Search.SearchField;
        Request["IsMultiRow"] = Search.IsMultiRow;
        JsonObject Response = await fApi.ExecuteAsync(Request, Cancellation);
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new InvalidOperationException(Response["ErrorText"]?.GetValue<string>() ?? "The API could not search the locator.");
        }

        LocatorResult Result = new()
        {
            Status = Enum.Parse<LocatorResultStatus>(Response["Status"].GetValue<string>()),
            Message = Response["Message"]?.GetValue<string>(),
        };
        if (Response["Table"] != null)
        {
            JsonDataTable Packet = ReadPacket<JsonDataTable>(Response, "Table");
            MemTable tblMatches = new(Packet.Name);
            BuildPacketColumns(tblMatches, Packet);
            Packet.RowsTo(tblMatches);
            Result.Table = tblMatches;
        }

        return Result;
    }
    /// <summary>
    /// Loads the FactBox packets for a saved item.
    /// </summary>
    public async Task<List<JsonItemFactBox>> LoadFactBoxesAsync(string Id, CancellationToken Cancellation = default)
    {
        RemoteRequest Request = CreateRequest("DataModule.GetFactBoxes");
        Request["Id"] = Id;
        JsonObject Response = await fApi.ExecuteAsync(Request, Cancellation);
        return ReadPacket<List<JsonItemFactBox>>(Response, "FactBoxes");
    }
    /// <summary>
    /// Sends the edited item and returns the complete response, including the commit status on failure.
    /// </summary>
    public async Task<JsonObject> CommitAsync(JsonDataModule Packet, CancellationToken Cancellation = default)
    {
        RemoteRequest Request = CreateRequest("DataModule.Commit");
        Request["DataModule"] = Packet;
        return await fApi.ExecuteAsync(Request, Cancellation);
    }

    /// <summary>
    /// Sends the working draft and its last field change for recalculation.
    /// </summary>
    internal async Task<JsonDataModule> CalculateAsync(JsonDataModule Packet, string TableName, string FieldName, string RowKey)
    {
        RemoteRequest Request = CreateRequest("Document.Calculate");
        Request["DataModule"] = Packet;
        Request["TableName"] = TableName;
        Request["FieldName"] = FieldName;
        Request["RowKey"] = RowKey;
        return ReadPacket<JsonDataModule>(await fApi.ExecuteAsync(Request), "DataModule");
    }

    /// <summary>
    /// Posts a saved draft and returns its final number.
    /// </summary>
    internal async Task<string> PostAsync(string Id)
    {
        RemoteRequest Request = CreateRequest("Document.Post");
        Request["Id"] = Id;
        return ReadPacket<string>(await fApi.ExecuteAsync(Request), "Code");
    }

    /// <summary>
    /// Retrieves a working draft for a document derived from the saved source.
    /// </summary>
    internal async Task<JsonDataModule> TransformAsync(string Id, string Target)
    {
        RemoteRequest Request = CreateRequest("Document.Transform");
        Request["Id"] = Id;
        Request["TargetModuleName"] = Target;
        return ReadPacket<JsonDataModule>(await fApi.ExecuteAsync(Request), "DataModule");
    }
}
