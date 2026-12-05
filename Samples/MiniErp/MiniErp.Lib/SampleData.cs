namespace MiniErp.Lib;

/// <summary>
/// Loads TinyERP demonstration records for the modules available in MiniErp.
/// </summary>
public sealed class SampleData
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
    /// Reuses a matching reference row or inserts the supplied sample record.
    /// </summary>
    string Reference(string Table, (string Name, object Value) Key, params (string Name, object Value)[] Fields)
    {
        string Id = FindId(Table, Key.Name, Convert.ToString(Key.Value, CultureInfo.InvariantCulture));
        return string.IsNullOrEmpty(Id) ? Add(Table, [Key, .. Fields]) : Id;
    }
    /// <summary>
    /// Loads the master records and their details from the TinyERP examples.
    /// </summary>
    void LoadReferenceData()
    {
        string Greece = Reference("Country", ("Code", "GR"), ("Name", "Greece"), ("Iso2", "GR"), ("Iso3", "GRC"));
        string Germany = Reference("Country", ("Code", "DE"), ("Name", "Germany"), ("Iso2", "DE"), ("Iso3", "DEU"));
        Reference("Country", ("Code", "CY"), ("Name", "Cyprus"), ("Iso2", "CY"), ("Iso3", "CYP"));
        string Euro = Reference("Currency", ("Code", "EUR"), ("Name", "Euro"), ("Symbol", "EUR"), ("Decimals", 2));
        Reference("Currency", ("Code", "USD"), ("Name", "US Dollar"), ("Symbol", "USD"), ("Decimals", 2));
        string Piece = Reference("UnitOfMeasure", ("Code", "H87"), ("Name", "Piece"));
        string Kilogram = Reference("UnitOfMeasure", ("Code", "KGM"), ("Name", "Kilogram"));
        string Box = Reference("UnitOfMeasure", ("Code", "BX"), ("Name", "Box"));
        string Greek = Reference(DbConfig.SysLangTableName, ("Code", "EL"), ("Name", "Greek"), ("CultureName", "el-GR"),
            ("IsDefault", 0), ("IsActive", 1));
        string English = Reference(DbConfig.SysLangTableName, ("Code", "EN"), ("Name", "English"), ("CultureName", "en-US"),
            ("IsDefault", 1), ("IsActive", 1));

        string TaxOffice = Reference("TaxOffice", ("Code", "TAX-001"), ("Name", "Athens Central Tax Office"));
        string Registered = Reference("TaxBusinessGroup", ("Code", "REGISTERED"), ("Name", "Registered Business"));
        string Standard = Reference("TaxProductGroup", ("Code", "STANDARD"), ("Name", "Standard Rate"));
        string Reduced = Reference("TaxProductGroup", ("Code", "REDUCED"), ("Name", "Reduced Rate"));
        string Europe = Reference("TaxJurisdiction", ("Code", "EU"), ("Name", "European Union"),
            ("JurisdictionTypeId", (int)TaxJurisdictionType.TaxZone));
        Reference("TaxJurisdiction", ("Code", "GR"), ("Name", "Greece"), ("CountryId", Greece),
            ("ParentId", Europe), ("JurisdictionTypeId", (int)TaxJurisdictionType.Country));
        Reference("TaxJurisdiction", ("Code", "DE"), ("Name", "Germany"), ("CountryId", Germany),
            ("ParentId", Europe), ("JurisdictionTypeId", (int)TaxJurisdictionType.Country));
        Reference("CustomerCategory", ("Name", "Retail"));
        Reference("CustomerCategory", ("Name", "Wholesale"));
        Reference("PaymentMethod", ("Code", "10"), ("Name", "Cash"));
        Reference("PaymentMethod", ("Code", "30"), ("Name", "Credit Transfer"));
        Reference("PaymentTerm", ("Code", "CASH"), ("Name", "Cash Payment"), ("Days", 0));
        Reference("PaymentTerm", ("Code", "NET30"), ("Name", "30 Days"), ("Days", 30));
        Reference("PriceListType", ("Code", "RETAIL"), ("Name", "Retail Prices"), ("CurrencyId", Euro), ("IsDefault", 1));
        Reference("PriceListType", ("Code", "WHOLESALE"), ("Name", "Wholesale Prices"), ("CurrencyId", Euro), ("IsTaxIncluded", 0));

        string Acme = Reference("Person", ("Code", "CUST-ACME"), ("Name", "Acme Retail SA"), ("Title", "Retail Customer"),
            ("CountryId", Greece), ("CurrencyId", Euro), ("LanguageId", Greek), ("TaxNumber", "123456789"),
            ("TaxOfficeId", TaxOffice), ("TaxBusinessGroupId", Registered), ("AddressLine1", "10 Ermou Street"),
            ("City", "Athens"), ("PostalCode", "10563"), ("ContactPerson", "Maria Antoniou"), ("Email", "info@acmeretail.example"));
        string Northwind = Reference("Person", ("Code", "CUST-NORTH"), ("Name", "Northwind Traders Ltd"),
            ("CountryId", Greece), ("CurrencyId", Euro), ("LanguageId", English), ("AddressLine1", "25 Kifisias Avenue"), ("City", "Athens"));
        string Helios = Reference("Person", ("Code", "SUP-HELIOS"), ("Name", "Helios Supplies OE"),
            ("CountryId", Greece), ("CurrencyId", Euro), ("LanguageId", Greek), ("AddressLine1", "8 Piraeus Street"), ("City", "Piraeus"));
        AddPersonRole(Acme, "CUS");
        AddPersonRole(Northwind, "CUS");
        AddPersonRole(Helios, "SUP");
        Add("PersonContact", ("PersonId", Acme), ("ContactTypeId", FindId("ContactType", "Name", "Sales")),
            ("Name", "Maria Antoniou"), ("IsDefault", 1));
        Add("PersonAddress", ("PersonId", Acme), ("AddressTypeId", (int)AddressType.Shipping), ("Code", "ADR-ACME"),
            ("Name", "Acme Shipping"), ("CountryId", Greece), ("City", "Athens"), ("AddressLine1", "10 Ermou Street"), ("IsDefault", 1));
        string Bank = Reference("Bank", ("Code", "BANK-DEMO"), ("Name", "Demo Bank"));
        Add("PersonBankAccount", ("PersonId", Acme), ("BankId", Bank), ("Name", "Operating Account"), ("IsDefault", 1));

        string CostCenter = Reference("CostCenter", ("Code", "SALES"), ("Name", "Sales"));
        Reference("Project", ("Code", "DEMO-ERP"), ("Name", "ERP Installation"), ("CustomerId", Acme),
            ("ProjectStatusId", (int)ProjectStatus.Active), ("CostCenterId", CostCenter));
        string Branch = Reference("CompanyBranch", ("Code", "ATH"), ("CompanyId", SystemSchema.DefaultCompanyId),
            ("Name", "Athens Branch"), ("CountryId", Greece), ("IsPrimary", 1), ("AddressLine1", "1 Central Avenue"), ("City", "Athens"));
        Add("CompanyBankAccount", ("CompanyId", SystemSchema.DefaultCompanyId), ("Code", "MAIN-EUR"),
            ("Name", "Main EUR Account"), ("BankName", "Demo Bank"), ("Iban", "DEMO"), ("CurrencyId", Euro), ("IsDefault", 1));
        string Warehouse = Reference("Warehouse", ("Code", "DEMO-WH"), ("Name", "Main Warehouse"),
            ("CompanyId", SystemSchema.DefaultCompanyId), ("BranchId", Branch), ("WarehouseTypeId", (int)WarehouseType.Main), ("CountryId", Greece));
        Add("WarehouseLocation", ("WarehouseId", Warehouse), ("Code", "LOC-A-01-01"), ("Name", "Zone A Rack 01"),
            ("Zone", "A"), ("Aisle", "01"), ("Rack", "01"), ("Shelf", "01"), ("Bin", "A-01-01"));

        string Coffee = Reference("Category", ("Code", "FOOD-COF"), ("Name", "Coffee"), ("TaxProductGroupId", Reduced));
        string Drinks = Reference("Category", ("Code", "FOOD-DRK"), ("Name", "Drinks"), ("TaxProductGroupId", Standard));
        string Laptops = Reference("Category", ("Code", "ELEC-LAP"), ("Name", "Laptops"), ("TaxProductGroupId", Standard));
        string Group = Reference("ProductGroup", ("Code", "DEMO-COFFEE"), ("Name", "Coffee Products"));
        string Technical = Reference("ProductAttributeGroup", ("Name", "Technical"), ("DisplayOrder", 10));
        string Machine = AddProduct("DEMO-CM", "Coffee Machine", "5200000000011", Drinks, Standard, Piece, 6.500m);
        string Beans = AddProduct("DEMO-BEANS", "Espresso Beans", "5200000000028", Coffee, Reduced, Kilogram, 1.000m);
        AddProduct("DEMO-LAPTOP", "Laptop Computer 14", "5200000000035", Laptops, Standard, Piece, 1.450m);

        Add("ProductGroups", ("ProductId", Machine), ("GroupId", Group));
        Add("ProductCategory", ("ProductId", Machine), ("CategoryId", Coffee));
        Add("ProductUnitOfMeasure", ("ProductId", Beans), ("UnitId", Box), ("Ratio", 10m), ("IsSalesDefault", 1));
        Add("ProductBarcode", ("ProductId", Machine), ("Barcode", "5200000000011"), ("Name", "Retail barcode"), ("IsDefault", 1));
        Add("ProductSupplier", ("ProductId", Machine), ("SupplierId", Helios), ("SupplierCode", "CM-001"), ("LeadDays", 5), ("LastCost", 120m));
        Add("ProductWarehouse", ("ProductId", Machine), ("WarehouseId", Warehouse), ("MinStock", 5m), ("MaxStock", 50m), ("ReorderPoint", 10m));
        Add("ProductAttribute", ("ProductId", Machine), ("ProductAttributeGroupId", Technical), ("Name", "Power"),
            ("TypeId", (int)ProductAttributeType.Integer), ("TextValue", "1450"), ("UnitOfMeasure", "W"));
        Add("ProductImage", ("ProductId", Machine), ("Name", "Catalog Image"), ("DisplayOrder", 10), ("IsDefault", 1));
        Add("ProductImage", ("ProductId", Beans), ("Name", "Package Image"), ("DisplayOrder", 10), ("IsDefault", 1));
        string Bill = Add("BillOfMaterial", ("ProductId", Machine), ("Code", "BOM-CM-001"),
            ("Name", "Coffee Machine Bundle"), ("Quantity", 1m), ("IsDefault", 1));
        Add("BillOfMaterialLine", ("BillOfMaterialId", Bill), ("ProductId", Beans), ("Quantity", 1m));
    }
    /// <summary>
    /// Assigns a role to the sample person if the assignment is missing.
    /// </summary>
    void AddPersonRole(string PersonId, string RoleCode)
    {
        string RoleId = FindId("PersonRoleType", "Code", RoleCode);
        SqlParams Params = new SqlParams().Add("PersonId", PersonId).Add("RoleId", RoleId);
        if (fStore.Int64Result(fTransaction,
            "select count(*) from PersonRole where PersonId = :PersonId and RoleTypeId = :RoleId", 0, Params) == 0)
        {
            Add("PersonRole", ("PersonId", PersonId), ("RoleTypeId", RoleId));
        }
    }
    /// <summary>
    /// Adds a sample product with a code independent of the live number series.
    /// </summary>
    string AddProduct(string Code, string Name, string Barcode, string CategoryId, string TaxGroupId, string UnitId, decimal Weight)
    {
        return Reference("Product", ("Code", Code), ("Name", Name), ("ProductTypeId", (int)ProductType.Goods),
            ("Barcode", Barcode), ("CategoryId", CategoryId), ("TaxProductGroupId", TaxGroupId),
            ("PrimaryUnitOfMeasureId", UnitId), ("Weight", Weight));
    }
    /// <summary>
    /// Adds a draft order for the available sales order workflow.
    /// </summary>
    void LoadDraftOrder(string UserId)
    {
        DateTime Date = DateTime.Today;
        string Order = Add("Trade", ("DocumentTypeId", SalesOrderDataModule.DocumentTypeId), ("Code", "DRAFT-SO-SAMPLE-001"),
            ("TradeTypeId", SalesDataModule.SalesType), ("TradeStatusId", DocumentDataModule.DraftStatus),
            ("TradeDate", Date), ("PersonId", FindId("Person", "Code", "CUST-ACME")), ("CurrencyId", FindId("Currency", "Code", "EUR")),
            ("WarehouseId", FindId("Warehouse", "Code", "DEMO-WH")), ("PaymentTermId", FindId("PaymentTerm", "Code", "NET30")),
            ("LinesAmount", 294m), ("NetAmount", 294m), ("TotalAmount", 294m), ("CreatedAt", DateTime.UtcNow), ("CreatedBy", UserId));
        AddOrderLine(Order, 1, "DEMO-CM", "Coffee Machine", 1m, 250m);
        AddOrderLine(Order, 2, "DEMO-BEANS", "Espresso Beans", 2m, 22m);
    }
    /// <summary>
    /// Adds a line and its initial calculated amounts to the demonstration order.
    /// </summary>
    void AddOrderLine(string OrderId, int Position, string ProductCode, string ProductName, decimal Quantity, decimal Price)
    {
        decimal Amount = Quantity * Price;
        Add("TradeLine", ("TradeId", OrderId), ("DisplayOrder", Position), ("ProductId", FindId("Product", "Code", ProductCode)),
            ("ProductCode", ProductCode), ("ProductName", ProductName), ("Quantity", Quantity), ("UnitPrice", Price),
            ("GrossAmount", Amount), ("NetAmount", Amount), ("NetUnitPrice", Price), ("TotalAmount", Amount));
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
        return new DbIni(Connection).ReadInteger(VersionEntry, 0) < LatestVersion;
    }
    /// <summary>
    /// Applies pending data versions and records their completion in the same transaction.
    /// </summary>
    static public void Load(DbConnectionInfo Connection, string UserId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(UserId);
        DbIni Ini = new(Connection);
        int Installed = Ini.ReadInteger(VersionEntry, 0);
        if (Installed >= LatestVersion)
        {
            return;
        }

        SqlStore Store = new(Connection);
        Store.ExecSql(Transaction =>
        {
            SampleData Installer = new(Store, Transaction);
            if (Installed < 1)
            {
                Installer.LoadReferenceData();
            }
            if (Installed < 2)
            {
                Installer.LoadDraftOrder(UserId);
            }
            Ini.WriteInteger(Transaction, VersionEntry, LatestVersion);
        });
    }
}
