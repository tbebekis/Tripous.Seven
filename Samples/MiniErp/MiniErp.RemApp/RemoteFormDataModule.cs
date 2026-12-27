namespace MiniErp.RemApp;

/// <summary>
/// Keeps the form's working tables in memory and loads or saves them through the MiniErp API.
/// </summary>
internal sealed class RemoteFormDataModule : IDataModule, IDetailReferenceSource, IFactBoxDataSource
{
    // ● private fields
    readonly DataModuleRemClient fClient;
    readonly string fModuleName;
    readonly TableList fTables = new();
    readonly Dictionary<FieldDef, LookupSource> fLookups = new();
    JsonDataModule fItemPacket;
    long fEditVersion;
    DataRow fChangedRow;
    string fChangedField;

    // ● private
    /// <summary>
    /// Creates a working item table and attaches its detail tables.
    /// </summary>
    MemTable CreateItemTree(TableDef Definition)
    {
        MemTable Table = Definition.CreateWorkingTable();
        fTables.Add(Table);
        foreach (TableDef Detail in Definition.Details)
        {
            Table.AddDetail(CreateItemTree(Detail));
        }

        return Table;
    }
    /// <summary>
    /// Applies a server item to the existing tables so the form keeps its bindings.
    /// </summary>
    void LoadItem(JsonDataModule Packet)
    {
        Dictionary<string, JsonDataTable> Packets = Packet.Tables.ToDictionary(Table => Table.Name);
        foreach (MemTable Table in fTables)
        {
            JsonDataTable Incoming = Packets[Table.TableName];
            if (!Incoming.Columns.Select(Column => Column.Name).SequenceEqual(
                Table.Columns.Cast<DataColumn>().Select(Column => Column.ColumnName), StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"The API returned unexpected columns for {Table.TableName}.");
            }

            using (DataTable tblValidation = Table.Clone())
            {
                Incoming.RowsTo(tblValidation);
            }
        }

        ItemTable.BeginDataLoad();
        try
        {
            ItemTable.ClearAll();
            foreach (MemTable Table in fTables)
            {
                Packets[Table.TableName].RowsTo(Table);
            }
        }
        finally
        {
            ItemTable.EndDataLoad();
        }

        fItemPacket = Packet;
        fChangedRow = null;
        fChangedField = null;
    }

    /// <summary>
    /// Captures the current item tree, or creates an empty one for a new top row.
    /// </summary>
    JsonDataModule BuildWorkingPacket(bool Empty)
    {
        JsonDataModule Packet;
        if (Empty)
        {
            Packet = new JsonDataModule
            {
                Name = fModuleName,
                ItemTableName = ItemTable.TableName,
                State = (int)DataMode.Insert,
            };
        }
        else
        {
            Packet = Json.Deserialize<JsonDataModule>(Json.Serialize(fItemPacket));
        }

        foreach (MemTable Table in fTables)
        {
            if (Empty)
            {
                JsonDataTable Schema = new(Table);
                Schema.Rows.Clear();
                Schema.Deleted.Clear();
                Packet.Tables.Add(Schema);
                continue;
            }

            foreach (DataRow Row in Table.Rows)
            {
                Row.EndEdit();
            }

            JsonDataTable WorkingTable = new(Table);
            JsonDataTable Outgoing = Packet.Tables.Single(Item => Item.Name.IsSameText(Table.TableName));
            Outgoing.Rows = WorkingTable.Rows;
            Outgoing.Deleted = WorkingTable.Deleted;
        }

        return Packet;
    }

    // ● constructor
    /// <summary>
    /// Creates working tables from the shared form definition.
    /// </summary>
    public RemoteFormDataModule(DataModuleRemClient Client, ModuleDef Definition)
    {
        fClient = Client;
        fModuleName = Definition.Name;
        ListTable = new MemTable(Definition.Name);
        ItemTable = CreateItemTree(Definition.Table);
        ItemTable.DetailsActive = true;
        foreach (MemTable Table in fTables)
        {
            Table.ColumnChanged += WorkingColumnChanged;
            Table.RowChanged += WorkingRowsChanged;
            Table.RowDeleted += WorkingRowsChanged;
        }
    }

    /// <summary>
    /// Tracks the latest field edit and invalidates outstanding previews.
    /// </summary>
    void WorkingColumnChanged(object Sender, DataColumnChangeEventArgs Args)
    {
        fEditVersion++;
        fChangedRow = Args.Row;
        fChangedField = Args.Column.ColumnName;
        if (fModuleName != "StockCount" || Args.Row.RowState == DataRowState.Detached)
        {
            return;
        }

        if (Args.Column.ColumnName == "ProductId" && Args.Row.Table.TableName == "StockCountLine")
        {
            InvalidateCountSnapshot(Args.Row);
        }
        else if (Args.Column.ColumnName == "WarehouseId" && Args.Row.Table == ItemTable)
        {
            foreach (DataRow Line in ItemTable.Details[0].Rows)
            {
                InvalidateCountSnapshot(Line);
            }
        }

    }

    /// <summary>
    /// Clears a stock count snapshot after the warehouse or product changes.
    /// </summary>
    static void InvalidateCountSnapshot(DataRow Line)
    {
        if (Line.RowState != DataRowState.Deleted && !Line.IsNull("UnitOfMeasureId"))
        {
            Line["UnitOfMeasureId"] = DBNull.Value;
            Line["SystemQuantity"] = 0m;
            Line["UnitCost"] = 0m;
            Line["DifferenceQuantity"] = 0m;
            Line["DifferenceCostAmount"] = 0m;
        }
    }

    /// <summary>
    /// Invalidates an outstanding preview after a row changes or is removed.
    /// </summary>
    void WorkingRowsChanged(object Sender, DataRowChangeEventArgs Args)
    {
        fEditVersion++;
    }

    /// <summary>
    /// Applies a calculated draft only while its working revision and editor are still current.
    /// </summary>
    internal async Task CalculateAsync(Func<bool> CanApply)
    {
        JsonDataModule Packet = BuildWorkingPacket(Empty: false);
        JsonDataModule Original = fItemPacket;
        long Version = fEditVersion;
        MemTable Table = fChangedRow?.RowState is DataRowState.Added or DataRowState.Modified or DataRowState.Unchanged
            ? fChangedRow.Table as MemTable : null;
        string RowKey = Table == null ? null : Convert.ToString(fChangedRow[Table.KeyField]);
        JsonDataModule Calculated = await fClient.CalculateAsync(Packet, Table?.TableName,
            Table == null ? null : fChangedField, RowKey);
        if (Version == fEditVersion && ReferenceEquals(Original, fItemPacket) && CanApply())
        {
            LoadItem(Calculated);
        }
    }

    /// <summary>
    /// Posts a saved document through its module.
    /// </summary>
    internal Task<string> PostAsync(string Id)
    {
        return fClient.PostAsync(Id);
    }

    /// <summary>
    /// Retrieves an unsaved transformed draft from the source module.
    /// </summary>
    internal Task<JsonDataModule> TransformAsync(string Id, string Target)
    {
        return fClient.TransformAsync(Id, Target);
    }

    /// <summary>
    /// Supplies a transformed draft for the target form's initial Insert action.
    /// </summary>
    internal JsonDataModule InitialDraft { get; set; }

    /// <summary>
    /// Finds a working table anywhere in the item tree.
    /// </summary>
    public MemTable GetTable(string TableName)
    {
        return fTables.Get(TableName);
    }

    // ● public
    /// <summary>
    /// Loads lookup lists before the view creates its editors.
    /// </summary>
    public async Task LoadLookupsAsync(ModuleDef Definition)
    {
        foreach (TableDef Table in Definition.GetTables())
        {
            foreach (FieldDef Field in Table.Fields)
            {
                if (Field.IsLookup)
                {
                    fLookups.Add(Field, await fClient.LoadLookupAsync(Field));
                }
            }
        }
    }
    /// <summary>
    /// Returns the loaded lookup choices for a detail field.
    /// </summary>
    public LookupSource GetLookup(FieldDef Field)
    {
        return fLookups[Field];
    }
    /// <summary>
    /// Reloads the choices for a detail field through the API.
    /// </summary>
    public async Task<LookupSource> ReloadLookupAsync(FieldDef Field)
    {
        LookupSource Lookup = await fClient.LoadLookupAsync(Field);
        fLookups[Field] = Lookup;
        return Lookup;
    }
    /// <summary>
    /// Runs a detail locator search through the API.
    /// </summary>
    public Task<LocatorResult> SearchLocatorAsync(FieldDef Field, LocatorRequest Request)
    {
        return fClient.SearchLocatorAsync(Field, Request);
    }
    /// <summary>
    /// Returns copies of the filters declared for this list in the shared module definition.
    /// </summary>
    public SqlFilterDefs GetListFilterDefinitions(SelectDef Select)
    {
        SqlFilterDefs Definitions = new();
        if (Select.FilterDefs != null)
        {
            foreach (SqlFilterDef Filter in Select.FilterDefs)
            {
                Definitions.Add((SqlFilterDef)Filter.Clone());
            }
        }

        return Definitions;
    }
    /// <summary>
    /// Loads the selected list with its active filters and updates the existing list table.
    /// </summary>
    public async Task<int> ListSelectAsync(SelectDef Select, SqlFilterDefs Filters)
    {
        JsonSelectFilters ActiveFilters = new();
        if (Filters != null)
        {
            foreach (SqlFilterDef Filter in Filters)
            {
                ActiveFilters.Add(new JsonSelectFilter
                {
                    SelectName = Select.Name,
                    Name = Filter.Name,
                    BoolOp = Filter.BoolOp.ToString(),
                    ConditionOp = Filter.ConditionOp.ToString(),
                    Value = Filter.Value,
                    Value2 = Filter.Value2,
                });
            }
        }

        JsonDataTable Packet = await fClient.ListAsync(Select.Name, ActiveFilters);
        using (DataTable tblIncoming = new())
        {
            DataModuleRemClient.BuildPacketColumns(tblIncoming, Packet);
            Packet.RowsTo(tblIncoming);
            ListTable.Clear();
            ListTable.Columns.Clear();
            foreach (DataColumn Column in tblIncoming.Columns)
            {
                ListTable.Columns.Add(Column.ColumnName, Column.DataType);
            }

            foreach (DataRow Row in tblIncoming.Rows)
            {
                ListTable.ImportRow(Row);
            }

            ListTable.UpdateCurrentRow();
            return ListTable.Rows.Count;
        }
    }
    /// <summary>
    /// Loads a new item prepared by the server, preserving its Added row state.
    /// </summary>
    public async Task InsertAsync()
    {
        if (HasChanges())
        {
            throw new InvalidOperationException("Cannot insert while the current item has unsaved changes.");
        }

        if (InitialDraft != null)
        {
            LoadItem(InitialDraft);
            InitialDraft = null;
            return;
        }

        JsonDataModule Packet = BuildWorkingPacket(Empty: true);
        JsonDataTable Prepared = await fClient.GetRowDefaultsAsync(ItemTable.TableName, null, Packet);
        JsonDataTable Top = Packet.Tables.Single(Table => Table.Name.IsSameText(ItemTable.TableName));
        Top.Rows = Prepared.Rows;
        LoadItem(Packet);
    }
    /// <summary>
    /// Adds a detail prepared from the current tree and the selected parent.
    /// </summary>
    public async Task<DataRow> AddDetailAsync(MemTable Table)
    {
        MemTable Master = Table.Master;
        DataRow Parent = Master?.CurrentRow;
        if (Parent == null)
        {
            throw new InvalidOperationException("Select the parent row before adding a detail.");
        }

        object ParentKey = Parent[Master.KeyField];
        string ParentId = Convert.ToString(ParentKey, System.Globalization.CultureInfo.InvariantCulture);
        JsonDataModule Working = BuildWorkingPacket(Empty: false);
        JsonDataTable Prepared = await fClient.GetRowDefaultsAsync(Table.TableName, ParentId, Working);
        if (Table.Master != Master || Master.CurrentRow != Parent
            || Parent.RowState is DataRowState.Deleted or DataRowState.Detached
            || !Equals(ParentKey, Parent[Master.KeyField]))
        {
            throw new InvalidOperationException("The parent row changed. Select the intended parent and add the detail again.");
        }

        using (DataTable tblDefaults = Table.Clone())
        {
            Prepared.RowsTo(tblDefaults);
            DataRow Defaults = tblDefaults.Rows.Cast<DataRow>().Single();
            DataRow Row = Table.NewRow();
            foreach (DataColumn Column in tblDefaults.Columns)
            {
                if (!Defaults.IsNull(Column) && !Column.ColumnName.IsSameText(Table.KeyField)
                    && string.IsNullOrEmpty(Column.Expression)
                    && !Table.DetailFields.Contains(Column.ColumnName, StringComparer.OrdinalIgnoreCase))
                {
                    Row[Column.ColumnName] = Defaults[Column];
                }
            }

            Table.Rows.Add(Row);
            return Row;
        }
    }
    /// <summary>
    /// Deletes the selected item through the API.
    /// </summary>
    public async Task DeleteAsync(object RowId)
    {
        string Id = Convert.ToString(RowId, System.Globalization.CultureInfo.InvariantCulture);
        await fClient.DeleteAsync(Id);
    }
    /// <summary>
    /// Sends the version captured from the selected list row to the API.
    /// </summary>
    public async Task DeleteAsync(object RowId, string ExpectedRowVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ExpectedRowVersion);
        string Id = Convert.ToString(RowId, System.Globalization.CultureInfo.InvariantCulture);
        await fClient.DeleteAsync(Id, ExpectedRowVersion: ExpectedRowVersion);
    }
    /// <summary>
    /// Loads the selected item and its detail rows.
    /// </summary>
    public async Task EditAsync(object RowId)
    {
        string Id = Convert.ToString(RowId, System.Globalization.CultureInfo.InvariantCulture);
        JsonDataModule Packet = await fClient.EditAsync(Id);
        LoadItem(Packet);
    }
    /// <summary>
    /// Saves the current item and replaces its working rows on success.
    /// </summary>
    public async Task CommitAsync()
    {
        JsonDataModule Packet = BuildWorkingPacket(Empty: false);
        JsonObject Response = await fClient.CommitAsync(Packet);
        if (Response["IsSuccess"]?.GetValue<bool>() != true)
        {
            throw new RemoteCommitException(Response["ErrorText"]?.GetValue<string>() ?? "The API could not save the item.");
        }

        JsonNode Result = Response["DataModule"];
        JsonDataModule Saved = Json.Deserialize<JsonDataModule>(Result.ToJsonString());
        LoadItem(Saved);
        LastCommittedId = ItemTable.CurrentRow?[ItemTable.KeyField];
    }
    /// <summary>
    /// Loads the server FactBoxes for a saved row.
    /// </summary>
    public Task<List<JsonItemFactBox>> LoadFactBoxesAsync(object RowId)
    {
        string Id = Convert.ToString(RowId, System.Globalization.CultureInfo.InvariantCulture);
        return fClient.LoadFactBoxesAsync(Id);
    }
    /// <summary>
    /// Returns whether any item or detail has pending changes.
    /// </summary>
    public bool HasChanges()
    {
        return ItemTable.HasChangesAll();
    }
    /// <summary>
    /// Rejects edits in the working item tree.
    /// </summary>
    public void Cancel()
    {
        ItemTable.RejectChangesAll();
    }

    // ● properties
    /// <summary>
    /// Gets the stable list table bound to the grid.
    /// </summary>
    public MemTable ListTable { get; }
    /// <summary>
    /// Gets the stable root table of the working item tree.
    /// </summary>
    public MemTable ItemTable { get; }
    /// <summary>
    /// Gets the key returned by the most recent commit.
    /// </summary>
    public object LastCommittedId { get; private set; }
}
