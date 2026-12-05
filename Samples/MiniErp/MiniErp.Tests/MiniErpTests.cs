namespace MiniErp.Tests;

/// <summary>
/// Exercises MiniErp data workflows using a fresh SQLite database for each test.
/// </summary>
public sealed class MiniErpTests : IDisposable
{
    // ● private fields
    readonly string fDatabasePath = Path.Combine(Path.GetTempPath(), $"mini-erp-tests-{Guid.NewGuid():N}.db");
    readonly DbConnectionInfo fConnection;
    readonly SqlStore fStore;

    // ● private
    /// <summary>
    /// Prepares the current application schema and creates the first account.
    /// </summary>
    AppUser CreateFirstUser()
    {
        Registry.RegisterSchemas(fConnection.Name).Execute();
        AppUserAccounts Accounts = new(fConnection);
        return Accounts.CreateFirstAdministrator("god", "Test Administrator", "MiniErp test password");
    }
    /// <summary>
    /// Opens the demonstration draft with the authenticated test account.
    /// </summary>
    DataModule OpenSampleOrder()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Order = DataRegistry.Modules.Get("SalesOrder").Create(new UserContext(User));
        Assert.True(Order.Edit(fStore.SelectResult("select Id from Trade where Code = 'DRAFT-SO-SAMPLE-001'")));
        return Order;
    }

    // ● constructors
    /// <summary>
    /// Registers the application descriptors once for this test class.
    /// </summary>
    static MiniErpTests()
    {
        TypeStore.RegisterLoadedAssemblies();
        Registry.RegisterDescriptors();
    }
    /// <summary>
    /// Creates a private connection and applies the shared system schema.
    /// </summary>
    public MiniErpTests()
    {
        fConnection = new DbConnectionInfo
        {
            Name = DbConfig.DefaultConnectionName,
            ConnectionString = $"Data Source={fDatabasePath};Pooling=False;Foreign Keys=True",
        };
        Db.Connections.Add(fConnection);
        try
        {
            fStore = new SqlStore(fConnection);
            SystemSchema.Register(fConnection.Name).Execute();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    // ● public
    /// <summary>
    /// Applies version 2 to an existing version 1 database and keeps earlier records.
    /// </summary>
    [Fact]
    public void UpgradesVersionOneWithoutReplacingExistingData()
    {
        Schema Schema = Schemas.FindOrAdd(Registry.SchemaDomain, fConnection.Name);
        new SchemaVersion1().Register(Schema);
        Schema.Execute();
        Assert.False(fStore.TableExists("Trade"));

        fStore.ExecSql("insert into Country (Id, Code, Iso2, Name) values ('test-country', 'GR', 'GR', 'Greece')");
        Registry.RegisterSchemas(fConnection.Name).Execute();
        Schema.Execute();

        Assert.Equal("Greece", fStore.SelectResult("select Name from Country where Code = 'GR'"));
        Assert.True(fStore.TableExists("TradeLine"));
        Assert.Equal(1, Convert.ToInt32(fStore.SelectResult("select count(*) from DocumentType where ModuleName = 'SalesOrder'")));
    }
    /// <summary>
    /// Loads sample data once and leaves the sample image payloads empty.
    /// </summary>
    [Fact]
    public void InstallsSampleDataOnce()
    {
        AppUser User = CreateFirstUser();
        Assert.True(SampleData.IsPending(fConnection));

        SampleData.Load(fConnection, User.Id);
        SampleData.Load(fConnection, User.Id);

        Assert.False(SampleData.IsPending(fConnection));
        Assert.Equal(3, Convert.ToInt32(fStore.SelectResult("select count(*) from Product")));
        Assert.Equal(2, Convert.ToInt32(fStore.SelectResult("select count(*) from ProductImage where ImageBlob is null")));
        Assert.Equal(1, Convert.ToInt32(fStore.SelectResult("select count(*) from Trade where Code = 'DRAFT-SO-SAMPLE-001'")));
    }
    /// <summary>
    /// Leaves the database eligible for a retry when a sample order insert fails.
    /// </summary>
    [Fact]
    public void RollsBackSampleDataOnInvalidAuditUser()
    {
        AppUser User = CreateFirstUser();

        Assert.ThrowsAny<DbException>(() => SampleData.Load(fConnection, Guid.NewGuid().ToString("D")));

        Assert.True(SampleData.IsPending(fConnection));
        Assert.Equal(0, Convert.ToInt32(fStore.SelectResult("select count(*) from Product")));
        SampleData.Load(fConnection, User.Id);
        Assert.False(SampleData.IsPending(fConnection));
    }
    /// <summary>
    /// Applies sales defaults, copies customer addresses, and preserves a manual override.
    /// </summary>
    [Fact]
    public void SavesDraftWithDefaultsAndAddressOverride()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Order = DataRegistry.Modules.Get("SalesOrder").Create(new UserContext(User));

        Order.Insert();
        Assert.Equal(fStore.SelectResult("select Id from Currency where Code = 'EUR'"), Order.CurrentRow["CurrencyId"]);
        Assert.Equal(fStore.SelectResult("select Id from PaymentTerm where Code = 'NET30'"), Order.CurrentRow["PaymentTermId"]);

        object AcmeId = fStore.SelectResult("select Id from Person where Code = 'CUST-ACME'");
        Order.CurrentRow["PersonId"] = AcmeId;
        Assert.Equal("10 Ermou Street", Order.CurrentRow["BillingAddressLine1"]);
        Assert.Equal("10 Ermou Street", Order.CurrentRow["ShippingAddressLine1"]);
        Order.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'CUST-NORTH'");
        Assert.True(Order.CurrentRow.IsNull("ShippingAddressLine1"));
        Order.CurrentRow["PersonId"] = AcmeId;
        Order.CurrentRow["ShippingAddressLine1"] = "One-off delivery address";

        MemTable tblLines = Order.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Coffee Machine'");
        Line["Quantity"] = 2m;
        Line["UnitPrice"] = 250m;
        tblLines.Rows.Add(Line);

        object OrderId = Order.Commit(true);

        Assert.True(Order.Edit(OrderId));
        Assert.StartsWith("DRAFT-SO-", Order.CurrentRow.Field<string>("Code"));
        Assert.Equal(User.Id, Order.CurrentRow["CreatedBy"]);
        Assert.Equal("One-off delivery address", Order.CurrentRow["ShippingAddressLine1"]);
        DataRow SavedLine = Assert.Single(Order.GetTable("TradeLine").Rows.Cast<DataRow>());
        Assert.Equal("Coffee Machine", SavedLine["ProductName"]);
        Assert.Equal(500m, SavedLine.Field<decimal>("GrossAmount"));
    }
    /// <summary>
    /// Recalculates line and document totals before Save and preserves them after reload.
    /// </summary>
    [Fact]
    public void RecalculatesAndPersistsDiscounts()
    {
        DataModule Order = OpenSampleOrder();
        object OrderId = Order.Id;
        MemTable tblLines = Order.GetTable("TradeLine");
        DataRow Line = Assert.Single(tblLines.Rows.Cast<DataRow>(), Row => Row.Field<int>("DisplayOrder") == 1);

        Line["DiscountPercent"] = 10m;
        Assert.Equal(25m, Line.Field<decimal>("DiscountAmount"));
        Assert.Equal(269m, Order.CurrentRow.Field<decimal>("LinesAmount"));
        Line["DiscountAmount"] = 30m;
        Assert.Equal(12m, Line.Field<decimal>("DiscountPercent"));
        Assert.Equal(264m, Order.CurrentRow.Field<decimal>("LinesAmount"));

        Order.CurrentRow["DiscountPercent"] = 10m;
        Assert.Equal(26.4m, Order.CurrentRow.Field<decimal>("DiscountAmount"));
        Assert.Equal(237.6m, Order.CurrentRow.Field<decimal>("TotalAmount"));
        Order.CurrentRow["DiscountAmount"] = 19m;
        Assert.Equal(245m, Order.CurrentRow.Field<decimal>("TotalAmount"));
        Assert.Equal(19m, tblLines.Rows.Cast<DataRow>().Sum(Row => Row.Field<decimal>("DocumentDiscountAmount")));
        Assert.Equal(294m, Convert.ToDecimal(fStore.SelectResult("select LinesAmount from Trade where Code = 'DRAFT-SO-SAMPLE-001'")));

        Order.Commit(true);

        Assert.True(Order.Edit(OrderId));
        Assert.Equal(19m, Order.CurrentRow.Field<decimal>("DiscountAmount"));
        Assert.Equal(245m, Order.CurrentRow.Field<decimal>("TotalAmount"));
    }
    /// <summary>
    /// Posts a saved order once, with a final number and an audit record.
    /// </summary>
    [Fact]
    public void PostsSalesOrderAndRejectsStaleDraftEdits()
    {
        SalesOrderDataModule Order = Assert.IsType<SalesOrderDataModule>(OpenSampleOrder());
        SalesOrderDataModule Other = Assert.IsType<SalesOrderDataModule>(Order.ModuleDef.Create(Order.UserContext));
        object Id = Order.Id;
        Assert.True(Other.Edit(Id));
        Other.CurrentRow["ExternalRef"] = "Stale edit";

        string Code = Order.Post();

        Assert.StartsWith("SO-", Code);
        Assert.EndsWith("-000001", Code);
        DataRow Posted = fStore.SelectResults("select Code, TradeStatusId, IsLocked, PostedBy from Trade where Id = :Id",
            new SqlParams().Add("Id", Id));
        Assert.Equal(Code, Posted["Code"]);
        Assert.Equal(2, Convert.ToInt32(Posted["TradeStatusId"]));
        Assert.True(Convert.ToBoolean(Posted["IsLocked"]));
        Assert.Equal(Order.UserContext.CurrentUser.Id, Posted["PostedBy"]);
        Assert.False(Order.Edit(Id));
        Assert.Throws<InvalidOperationException>(() => Other.Commit(true));
        Assert.Throws<InvalidOperationException>(() => Other.Post());
    }
    /// <summary>
    /// Rolls back final numbering when writing the posted order fails.
    /// </summary>
    [Fact]
    public void RetriesPostingWithoutLosingTheFirstFinalNumber()
    {
        SalesOrderDataModule Order = Assert.IsType<SalesOrderDataModule>(OpenSampleOrder());
        fStore.ExecSql(@"
create trigger RejectOrderPost before update on Trade
when NEW.TradeStatusId = 2
begin
    select raise(abort, 'Posting failed for the test');
end");

        Assert.ThrowsAny<DbException>(() => Order.Post());
        Assert.Equal("DRAFT-SO-SAMPLE-001", Order.CurrentRow["Code"]);
        Assert.Equal(0, Convert.ToInt32(fStore.SelectResult("select count(*) from SYS_NUMBER_SERIES where Code = 'SalesOrder'")));

        fStore.ExecSql("drop trigger RejectOrderPost");
        Assert.EndsWith("-000001", Order.Post());
    }
    /// <summary>
    /// Removes the test connection, metadata caches and database.
    /// </summary>
    public void Dispose()
    {
        Db.Connections.Remove(fConnection.Name);
        DbSchemas.Remove(fConnection.Name);
        Schemas.List.RemoveAll(Schema => Schema.ConnectionName == fConnection.Name);
        File.Delete(fDatabasePath);
    }
}
