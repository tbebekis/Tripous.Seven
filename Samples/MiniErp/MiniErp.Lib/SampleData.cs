namespace MiniErp.Lib;

/// <summary>
/// Loads the TinyERP demonstration dataset and the MiniErp example draft.
/// </summary>
public sealed partial class SampleData
{
    // ● private fields
    const string VersionEntry = "MiniErp.SampleData.Version";
    const int LatestVersion = 2;
    readonly SqlStore fStore;
    readonly DbTransaction fTransaction;

    // ● private
    /// <summary>
    /// Inserts a sample record and returns its generated identity.
    /// </summary>
    string Add(string Table, params (string Name, object Value)[] Fields)
    {
        DataTableDef.ValidateIdentifier(Table);
        string Id = Guid.NewGuid().ToString("D");
        SqlParams Params = new SqlParams().Add("Id", Id);
        List<string> Columns = ["Id"];
        foreach ((string Name, object Value) in Fields)
        {
            DataTableDef.ValidateIdentifier(Name);
            Columns.Add(Name);
            Params.Add(Name, Value);
        }

        string Names = string.Join(", ", Columns);
        string Placeholders = string.Join(", ", Columns.Select(Name => ":" + Name));
        fStore.ExecSql(fTransaction, $"insert into {Table} ({Names}) values ({Placeholders})", Params);
        return Id;
    }
    /// <summary>
    /// Looks up a reference record by its business key.
    /// </summary>
    string FindId(string Table, string Key, string Value)
    {
        DataTableDef.ValidateIdentifier(Table);
        DataTableDef.ValidateIdentifier(Key);
        return Convert.ToString(fStore.SelectResult(fTransaction,
            $"select Id from {Table} where {Key} = :Value", null, new SqlParams().Add("Value", Value)));
    }
    /// <summary>
    /// Adds a draft order for the available sales order workflow.
    /// </summary>
    void LoadDraftOrder(string UserId)
    {
        DateTime Date = DateTime.Today;
        string Country = FindId("Country", "Code", "GR");
        string Jurisdiction = FindId("TaxJurisdiction", "Code", "GR");
        string BusinessGroup = FindId("TaxBusinessGroup", "Code", "REGISTERED");
        string Order = Add("Trade", ("DocumentTypeId", SalesOrderDataModule.DocumentTypeId), ("Code", "DRAFT-SO-SAMPLE-001"),
            ("TradeTypeId", SalesDataModule.SalesType), ("TradeStatusId", (int)TradeStatus.Draft),
            ("TradeDate", Date), ("PersonId", FindId("Person", "Code", "CUST-ACME")), ("CurrencyId", FindId("Currency", "Code", "EUR")),
            ("BranchId", FindId("CompanyBranch", "Code", "MAIN")),
            ("BillingName", "Billing Address"), ("BillingAddressLine1", "10 Ermou Street"),
            ("BillingCity", "Athens"), ("BillingPostalCode", "10563"), ("BillingCountryId", Country),
            ("ShippingName", "Shipping Address"), ("ShippingAddressLine1", "20 Iera Odos"),
            ("ShippingCity", "Athens"), ("ShippingPostalCode", "10435"), ("ShippingCountryId", Country),
            ("TaxBusinessGroupId", BusinessGroup),
            ("OriginTaxJurisdictionId", Jurisdiction), ("DestinationTaxJurisdictionId", Jurisdiction),
            ("WarehouseId", FindId("Warehouse", "Code", "WH-000001")), ("PaymentTermId", FindId("PaymentTerm", "Code", "NET30")),
            ("LinesAmount", 294m), ("NetAmount", 294m), ("CreatedAt", DateTime.UtcNow), ("CreatedBy", UserId));
        TaxResolveArgs Context = new()
        {
            TradeDate = Date,
            TradeType = TradeType.Sales,
            TaxBusinessGroupId = BusinessGroup,
            OriginTaxJurisdictionId = Jurisdiction,
            DestinationTaxJurisdictionId = Jurisdiction,
        };
        decimal Tax = AddOrderLine(Order, 1, "000001", "Coffee Machine", 1m, 250m, "STANDARD", Context);
        Tax += AddOrderLine(Order, 2, "000002", "Espresso Beans", 2m, 22m, "REDUCED", Context);
        fStore.ExecSql(fTransaction, "update Trade set TaxAmount = :Tax, TotalAmount = :Total where Id = :Id",
            new SqlParams().Add("Tax", Tax).Add("Total", 294m + Tax).Add("Id", Order));
    }

    /// <summary>
    /// Adds a sample line and the tax breakdown resolved from the sample rules.
    /// </summary>
    decimal AddOrderLine(string OrderId, int Position, string ProductCode, string ProductName, decimal Quantity, decimal Price,
        string ProductTaxGroup, TaxResolveArgs Context)
    {
        decimal Amount = Quantity * Price;
        Context.TaxProductGroupId = FindId("TaxProductGroup", "Code", ProductTaxGroup);
        Context.TaxableAmount = Amount;
        TaxResult Tax = new TaxResolver(fStore, fTransaction).Resolve(Context);
        object ProductId = FindId("Product", "Code", ProductCode);
        DataRow Unit = fStore.SelectResults(fTransaction, @"
select U.Id, U.Name from Product P join UnitOfMeasure U on U.Id = P.PrimaryUnitOfMeasureId
where P.Id = :Id", new SqlParams().Add("Id", ProductId));
        string Line = Add("TradeLine", ("TradeId", OrderId), ("DisplayOrder", Position), ("ProductId", ProductId),
            ("UnitOfMeasureId", Unit["Id"]), ("UnitOfMeasureName", Unit["Name"]), ("PrimaryUnitQuantity", Quantity),
            ("ProductCode", ProductCode), ("ProductName", ProductName), ("Quantity", Quantity), ("UnitPrice", Price),
            ("TaxProductGroupId", Context.TaxProductGroupId), ("TaxPercent", Tax.TaxPercent), ("TaxAmount", Tax.TaxAmount),
            ("GrossAmount", Amount), ("NetAmount", Amount), ("NetUnitPrice", Price), ("TotalAmount", Amount + Tax.TaxAmount));
        foreach (TaxComponent Component in Tax.Components)
        {
            Add("TradeLineTax", ("TradeLineId", Line), ("TaxRuleId", Component.TaxRuleId), ("TaxRateId", Component.TaxRateId),
                ("TaxJurisdictionId", Component.TaxJurisdictionId), ("SequenceNo", Component.SequenceNo),
                ("TaxCalculationTypeId", (int)Component.TaxCalculationType), ("TaxRatePercent", Component.TaxRatePercent),
                ("TaxableAmount", Component.TaxableAmount), ("TaxAmount", Component.TaxAmount));
            Add("TradeTax", ("TradeId", OrderId), ("TaxRuleId", Component.TaxRuleId), ("TaxRateId", Component.TaxRateId),
                ("TaxRatePercent", Component.TaxRatePercent), ("TaxableAmount", Component.TaxableAmount),
                ("TaxAmount", Component.TaxAmount), ("TotalAmount", Component.TaxableAmount + Component.TaxAmount));
        }
        return Tax.TaxAmount;
    }

    // ● constructor
    /// <summary>
    /// Uses the caller's transaction for the sample data load.
    /// </summary>
    SampleData(SqlStore Store, DbTransaction Transaction)
    {
        fStore = Store;
        fTransaction = Transaction;
    }

    // ● static public
    /// <summary>
    /// Returns whether any sample data versions remain to be installed in this database.
    /// </summary>
    static public bool IsPending(DbConnectionInfo Connection)
    {
        return GetPendingVersions(Connection).Length > 0;
    }

    /// <summary>
    /// Returns the sample data versions that have not been installed.
    /// </summary>
    static public int[] GetPendingVersions(DbConnectionInfo Connection)
    {
        int Installed = Math.Clamp(new DbIni(Connection).ReadInteger(VersionEntry, 0), 0, LatestVersion);
        return Enumerable.Range(Installed + 1, LatestVersion - Installed).ToArray();
    }
    /// <summary>
    /// Applies pending data versions and records their completion in the same transaction.
    /// </summary>
    static public void Load(DbConnectionInfo Connection, string UserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(UserId);
        SqlStore Store = new(Connection);
        using (SqlTransactionContext Context = Store.BeginTransactionContext())
        {
            Load(Connection, Context.Transaction, UserId);
            Context.Commit();
        }
    }
    /// <summary>
    /// Installs the sample rows, draft and version marker in the caller's prepared database.
    /// </summary>
    static public void Load(DbConnectionInfo Connection, DbTransaction Transaction, string UserId)
    {
        ArgumentNullException.ThrowIfNull(Transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(UserId);
        DbIni Ini = new(Connection, EnsureTable: false);
        int Installed = Ini.ReadInteger(Transaction, VersionEntry, 0);
        if (Installed >= LatestVersion)
        {
            return;
        }

        SampleData Installer = new(new SqlStore(Connection), Transaction);
        Installer.LoadTinyErpData(Installed, UserId);
        if (Installed < 2)
        {
            Installer.LoadDraftOrder(UserId);
        }
        Ini.WriteInteger(Transaction, VersionEntry, LatestVersion);
    }
}
