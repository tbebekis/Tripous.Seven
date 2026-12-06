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

    /// <summary>
    /// Posts the sample order and its delivery, then reopens the delivery.
    /// </summary>
    SalesDeliveryNoteDataModule OpenPostedDelivery()
    {
        SalesOrderDataModule Order = (SalesOrderDataModule)OpenSampleOrder();
        object OrderId = Order.Id;
        Order.Post();
        Assert.True(Order.Edit(OrderId));
        SalesDeliveryNoteDataModule Delivery = Order.CreateDeliveryNote();
        Delivery.Commit(true);
        object Id = Delivery.Id;
        Delivery.Post();
        Assert.True(Delivery.Edit(Id));
        return Delivery;
    }

    /// <summary>
    /// Posts an invoice for all quantities of a posted delivery.
    /// </summary>
    SalesInvoiceDataModule OpenPostedInvoice(SalesDeliveryNoteDataModule Delivery)
    {
        SalesInvoiceDataModule Invoice = Delivery.CreateInvoice();
        Invoice.Commit(true);
        object Id = Invoice.Id;
        Invoice.Post();
        Assert.True(Invoice.Edit(Id));
        return Invoice;
    }

    /// <summary>
    /// Posts a purchase delivery of two bags of espresso beans.
    /// </summary>
    PurchaseDeliveryNoteDataModule OpenPostedPurchaseDelivery()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        PurchaseOrderDataModule Order = (PurchaseOrderDataModule)DataRegistry.Modules.Get("PurchaseOrder").Create(new UserContext(User));
        Order.Insert();
        Order.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'SUP-HELIOS'");
        MemTable tblLines = Order.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        Line["Quantity"] = 2m;
        Line["UnitPrice"] = 15m;
        tblLines.Rows.Add(Line);
        Order.Commit(true);
        object OrderId = Order.Id;
        Order.Post();
        Assert.True(Order.Edit(OrderId));
        PurchaseDeliveryNoteDataModule Delivery = Order.CreateDeliveryNote();
        Delivery.Commit(true);
        object Id = Delivery.Id;
        Delivery.Post();
        Assert.True(Delivery.Edit(Id));
        return Delivery;
    }

    /// <summary>
    /// Posts an invoice for the entire purchase delivery.
    /// </summary>
    PurchaseInvoiceDataModule OpenPostedPurchaseInvoice(PurchaseDeliveryNoteDataModule Delivery)
    {
        PurchaseInvoiceDataModule Invoice = Delivery.CreateInvoice();
        Invoice.Commit(true);
        object Id = Invoice.Id;
        Invoice.Post();
        Assert.True(Invoice.Edit(Id));
        return Invoice;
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
        Assert.Equal(new[] { 1, 2 }, SampleData.GetPendingVersions(fConnection));

        SampleData.Load(fConnection, User.Id);
        SampleData.Load(fConnection, User.Id);

        Assert.False(SampleData.IsPending(fConnection));
        Assert.Empty(SampleData.GetPendingVersions(fConnection));
        Assert.Equal(8, Convert.ToInt32(fStore.SelectResult("select count(*) from Product")));
        Assert.Equal(24, Convert.ToInt32(fStore.SelectResult("select count(*) from PriceList")));
        Assert.Equal(19, Convert.ToInt32(fStore.SelectResult("select count(*) from DocumentType")));
        Assert.Equal(16, Convert.ToInt32(fStore.SelectResult("select count(*) from StockMovement where SourceModule = 'SampleData'")));
        Assert.Equal(16, Convert.ToInt32(fStore.SelectResult("select count(*) from StockBalance")));
        Assert.Equal(0, Convert.ToInt32(fStore.SelectResult("select count(*) from pragma_foreign_key_check")));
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
        Assert.Equal("20 Iera Odos", Order.CurrentRow["ShippingAddressLine1"]);
        Order.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'CUST-NORTH'");
        Assert.Equal("80 Kifisias Avenue", Order.CurrentRow["ShippingAddressLine1"]);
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
    /// Recalculates discounts and taxes before saving and preserves their breakdown after reload.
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
        Assert.Equal(290.268m, Order.CurrentRow.Field<decimal>("TotalAmount"));
        Order.CurrentRow["DiscountAmount"] = 19m;
        Assert.Equal(299.3083m, Order.CurrentRow.Field<decimal>("TotalAmount"));
        Assert.Equal(19m, tblLines.Rows.Cast<DataRow>().Sum(Row => Row.Field<decimal>("DocumentDiscountAmount")));
        Assert.Equal(294m, Convert.ToDecimal(fStore.SelectResult("select LinesAmount from Trade where Code = 'DRAFT-SO-SAMPLE-001'")));

        Order.Commit(true);

        Assert.True(Order.Edit(OrderId));
        Assert.Equal(19m, Order.CurrentRow.Field<decimal>("DiscountAmount"));
        Assert.Equal(299.3083m, Order.CurrentRow.Field<decimal>("TotalAmount"));
        Assert.Equal(54.3083m, Order.CurrentRow.Field<decimal>("TaxAmount"));
        Assert.Equal(2, Order.GetTable("TradeLineTax").Rows.Count);
        Assert.Equal(2, Order.GetTable("TradeTax").Rows.Count);
        Assert.Equal(54.3083m, Order.GetTable("TradeTax").Rows.Cast<DataRow>().Sum(Row => Row.Field<decimal>("TaxAmount")));

    }
    /// <summary>
    /// Resolves intra-community reverse charge and removes tax snapshots for deleted lines.
    /// </summary>
    [Fact]
    public void RebuildsTaxBreakdownAfterChangingDestinationAndDeletingALine()
    {
        DataModule Order = OpenSampleOrder();
        object OrderId = Order.Id;
        Order.CurrentRow["ShippingCountryId"] = fStore.SelectResult("select Id from Country where Code = 'DE'");
        Assert.Equal(0m, Order.CurrentRow.Field<decimal>("TaxAmount"));

        MemTable tblLines = Order.GetTable("TradeLine");
        Assert.Single(tblLines.Rows.Cast<DataRow>(), Row => Row.Field<int>("DisplayOrder") == 1).Delete();
        Order.Commit(true);

        Assert.True(Order.Edit(OrderId));
        DataRow Line = Assert.Single(Order.GetTable("TradeLine").Rows.Cast<DataRow>());
        Assert.True(Convert.ToBoolean(Line["IsReverseCharge"]));
        DataRow Component = Assert.Single(Order.GetTable("TradeLineTax").Rows.Cast<DataRow>());
        Assert.True(Convert.ToBoolean(Component["IsReverseCharge"]));
        Assert.Equal(Line["Id"], Component["TradeLineId"]);
        Assert.False(string.IsNullOrWhiteSpace(Component.Field<string>("TaxClauseText")));
        DataRow Summary = Assert.Single(Order.GetTable("TradeTax").Rows.Cast<DataRow>());
        Assert.Equal(44m, Summary.Field<decimal>("TaxableAmount"));
        Assert.Equal(0m, Summary.Field<decimal>("TaxAmount"));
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
        SelectDef List = Order.ModuleDef.SelectList[0];
        Assert.Equal(1, Order.ListSelect(List));
        Assert.Equal((int)TradeStatus.Draft, Convert.ToInt32(Order.ListTable.Rows[0]["Status"]));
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
        Assert.Equal(1, Order.ListSelect(List));
        Assert.Equal((int)TradeStatus.Posted, Convert.ToInt32(Order.ListTable.Rows[0]["Status"]));
        Assert.Equal(Code, Order.ListTable.Rows[0]["Code"]);
        Assert.True(Order.Edit(Id));
        Assert.True(Order.IsPosted);
        Assert.Equal(2, Order.GetTable("TradeLine").Rows.Count);
        Assert.Throws<InvalidOperationException>(() => Order.Delete(Id));
        Assert.Throws<InvalidOperationException>(() => Order.Commit(true));
        Assert.Throws<InvalidOperationException>(() => Other.Commit(true));
        Assert.Throws<InvalidOperationException>(() => Other.Post());

        Order.Cancel();
        Order.Insert();
        Order.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'CUST-ACME'");
        Order.Commit(true);
        Assert.Equal(2, Order.ListSelect(List));
        Assert.Contains(Order.ListTable.Rows.Cast<DataRow>(), Row => Convert.ToInt32(Row["Status"]) == (int)TradeStatus.Draft);
        Assert.Contains(Order.ListTable.Rows.Cast<DataRow>(), Row => Convert.ToInt32(Row["Status"]) == (int)TradeStatus.Posted);
        Assert.Equal(0, Order.ListSelect("select * from (" + List.SqlText + ") Orders where 1 = 0"));
    }
    /// <summary>
    /// Creates partial deliveries, rejects stale quantities and completes the source order.
    /// </summary>
    [Fact]
    public void PostsSalesDeliveriesAndCompletesTheOrder()
    {
        SalesOrderDataModule Order = Assert.IsType<SalesOrderDataModule>(OpenSampleOrder());
        object OrderId = Order.Id;
        Assert.Throws<InvalidOperationException>(() => Order.CreateDeliveryNote());
        Order.CurrentRow["DiscountPercent"] = 10m;
        Order.Commit(true);
        Order.Post();
        Assert.True(Order.Edit(OrderId));

        SalesDeliveryNoteDataModule Delivery = Order.CreateDeliveryNote();
        SalesDeliveryNoteDataModule Stale = Order.CreateDeliveryNote();
        Assert.Equal(10m, Delivery.CurrentRow.Field<decimal>("DiscountPercent"));
        DataRow Beans = Assert.Single(Delivery.GetTable("TradeLine").Rows.Cast<DataRow>(), Row => Row.Field<decimal>("Quantity") == 2m);
        Beans["Quantity"] = 1m;
        Delivery.Commit(true);
        object DeliveryId = Delivery.Id;
        Stale.Commit(true);
        object StaleId = Stale.Id;
        Assert.StartsWith("DRAFT-SDN-", Delivery.CurrentRow.Field<string>("Code"));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesDeliveryNote'", 0));

        string FirstCode = Delivery.Post();
        Assert.EndsWith("-000001", FirstCode);
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.True(Delivery.IsPosted);
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.True(Stale.Edit(StaleId));
        Assert.Equal(TradeStatus.Draft, Stale.Status);
        Assert.Equal(2, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesDeliveryNote'", 0));
        Assert.Equal(299m, Convert.ToDecimal(fStore.SelectResult(@"
select B.PrimaryQuantity
from StockBalance B
join Product P on P.Id = B.ProductId
join Warehouse W on W.Id = B.WarehouseId
where P.Name = 'Espresso Beans' and W.Code = 'WH-000001'")));

        Assert.True(Order.Edit(OrderId));
        SalesDeliveryNoteDataModule Rest = Order.CreateDeliveryNote();
        DataRow Remaining = Assert.Single(Rest.GetTable("TradeLine").Rows.Cast<DataRow>());
        Assert.Equal(1m, Remaining.Field<decimal>("Quantity"));
        object ProductId = Remaining["ProductId"];
        object WarehouseId = Remaining["WarehouseId"];
        Rest.Commit(true);
        const string SetBalance = "update StockBalance set PrimaryQuantity = :Quantity where ProductId = :ProductId and WarehouseId = :WarehouseId";
        fStore.ExecSql(SetBalance, new SqlParams().Add("ProductId", ProductId).Add("WarehouseId", WarehouseId).Add("Quantity", 0m));
        Assert.Throws<InvalidOperationException>(() => Rest.Post());
        Assert.True(Order.Edit(OrderId));
        Assert.Equal(TradeStatus.Posted, Order.Status);
        Assert.Equal(2, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesDeliveryNote'", 0));
        fStore.ExecSql(SetBalance, new SqlParams().Add("ProductId", ProductId).Add("WarehouseId", WarehouseId).Add("Quantity", 299m));
        Assert.EndsWith("-000002", Rest.Post());

        Assert.True(Order.Edit(OrderId));
        Assert.Equal(TradeStatus.Completed, Order.Status);
        Assert.False(Order.CanCreateDeliveryNote);
        Assert.All(Order.GetTable("TradeLine").Rows.Cast<DataRow>(),
            Row => Assert.Equal(Row.Field<decimal>("Quantity"), Row.Field<decimal>("ExecutedQuantity")));
        Assert.Equal(3, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesDeliveryNote'", 0));
    }

    /// <summary>
    /// Posts partial invoices, rolls back a failed journal, and rejects reinvoicing.
    /// </summary>
    [Fact]
    public void PostsSalesInvoiceWithFinanceAndAccounting()
    {
        SalesDeliveryNoteDataModule Delivery = OpenPostedDelivery();
        object DeliveryId = Delivery.Id;
        SalesInvoiceDataModule Invoice = Delivery.CreateInvoice();
        SalesInvoiceDataModule Stale = Delivery.CreateInvoice();
        DataRow Beans = Assert.Single(Invoice.GetTable("TradeLine").Rows.Cast<DataRow>(), Row => Row.Field<decimal>("Quantity") == 2m);
        Beans["Quantity"] = 1m;
        Invoice.Commit(true);
        Stale.Commit(true);

        fStore.ExecSql("update Account set IsActive = 0 where Code = '70-1000'");
        Assert.Throws<InvalidOperationException>(() => Invoice.Post());
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.True(Delivery.CanCreateInvoice);
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceMovement", 0));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceBalance", 0));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from JournalEntry", 0));

        fStore.ExecSql("update Account set IsActive = 1 where Code = '70-1000'");
        Assert.EndsWith("-000001", Invoice.Post());
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.True(Delivery.CanCreateInvoice);
        Assert.Equal(334.86m, Convert.ToDecimal(fStore.SelectResult("select Amount from FinanceMovement where SourceModule = 'SalesInvoice'")));
        Assert.Equal(3, fStore.IntegerResult("select count(*) from JournalEntryLine", 0));
        Assert.Equal(334.86m, Convert.ToDecimal(fStore.SelectResult("select DebitAmount from JournalEntryLine where DisplayOrder = 10")));
        Assert.Equal(272m, Convert.ToDecimal(fStore.SelectResult("select CreditAmount from JournalEntryLine where DisplayOrder = 20")));
        Assert.Equal(62.86m, Convert.ToDecimal(fStore.SelectResult("select CreditAmount from JournalEntryLine where DisplayOrder = 30")));

        SalesInvoiceDataModule Rest = Delivery.CreateInvoice();
        Assert.Equal(1m, Assert.Single(Rest.GetTable("TradeLine").Rows.Cast<DataRow>()).Field<decimal>("Quantity"));
        Rest.Commit(true);
        Assert.EndsWith("-000002", Rest.Post());
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.False(Delivery.CanCreateInvoice);
        Assert.True(Delivery.CanCreateReturn);
        Assert.Equal(359.72m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(1, fStore.IntegerResult("select count(*) from FinanceBalance", 0));
        Assert.Equal(2, fStore.IntegerResult("select count(*) from JournalEntry", 0));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesInvoice'", 0));
    }

    /// <summary>
    /// Returns delivered goods to stock and rejects a second return against the same source quantities.
    /// </summary>
    [Fact]
    public void PostsSalesReturnAndRestoresStock()
    {
        SalesDeliveryNoteDataModule Delivery = OpenPostedDelivery();
        object DeliveryId = Delivery.Id;
        SalesReturnDataModule Return = Delivery.CreateReturn();
        SalesReturnDataModule Stale = Delivery.CreateReturn();
        Return.Commit(true);
        Stale.Commit(true);

        Assert.EndsWith("-000001", Return.Post());
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.False(Delivery.CanCreateReturn);
        Assert.True(Delivery.CanCreateInvoice);
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceMovement", 0));
        Assert.Equal(2, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesReturn' and Direction = 1", 0));
        Assert.Equal(300m, Convert.ToDecimal(fStore.SelectResult(@"
select B.PrimaryQuantity
from StockBalance B
join Product P on P.Id = B.ProductId
join Warehouse W on W.Id = B.WarehouseId
where P.Name = 'Espresso Beans' and W.Code = 'WH-000001'")));
    }

    /// <summary>
    /// Credits invoice quantities and prevents both over-crediting and cancellation of a credited invoice.
    /// </summary>
    [Fact]
    public void PostsSalesCreditNoteAndRejectsStaleCorrections()
    {
        SalesInvoiceDataModule Invoice = OpenPostedInvoice(OpenPostedDelivery());
        object InvoiceId = Invoice.Id;
        SalesCreditNoteDataModule Credit = Invoice.CreateCreditNote();
        SalesCreditNoteDataModule StaleCredit = Invoice.CreateCreditNote();
        SalesCancellationDataModule StaleCancellation = Invoice.CreateCancellation();
        DataRow Beans = Assert.Single(Credit.GetTable("TradeLine").Rows.Cast<DataRow>(), Row => Row.Field<decimal>("Quantity") == 2m);
        Beans["Quantity"] = 1m;
        Credit.Commit(true);
        StaleCredit.Commit(true);
        StaleCancellation.Commit(true);

        Assert.EndsWith("-000001", Credit.Post());
        Assert.Throws<InvalidOperationException>(() => StaleCredit.Post());
        Assert.Throws<InvalidOperationException>(() => StaleCancellation.Post());
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.False(Invoice.CanCreateCancellation);
        Assert.True(Invoice.CanCreateCreditNote);
        Assert.Equal(24.86m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(-1, fStore.IntegerResult("select Direction from FinanceMovement where SourceModule = 'SalesCreditNote'", 0));
        Assert.Equal(334.86m, Convert.ToDecimal(fStore.SelectResult(@"
select CreditAmount from JournalEntryLine where SourceModule = 'SalesCreditNote' and DisplayOrder = 30")));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesCreditNote'", 0));

        SalesCreditNoteDataModule Rest = Invoice.CreateCreditNote();
        Assert.Equal(1m, Assert.Single(Rest.GetTable("TradeLine").Rows.Cast<DataRow>()).Field<decimal>("Quantity"));
        Rest.Commit(true);
        Assert.EndsWith("-000002", Rest.Post());
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
    }

    /// <summary>
    /// Cancels an entire invoice, links the financial and accounting reversals and releases the delivery.
    /// </summary>
    [Fact]
    public void PostsSalesCancellationAndReleasesDeliveryQuantities()
    {
        SalesDeliveryNoteDataModule Delivery = OpenPostedDelivery();
        object DeliveryId = Delivery.Id;
        SalesInvoiceDataModule Invoice = OpenPostedInvoice(Delivery);
        object InvoiceId = Invoice.Id;
        SalesCancellationDataModule Cancellation = Invoice.CreateCancellation();
        SalesCancellationDataModule Duplicate = Invoice.CreateCancellation();
        DataRow FirstLine = Cancellation.GetTable("TradeLine").Rows[0];
        decimal Quantity = FirstLine.Field<decimal>("Quantity");
        FirstLine["Quantity"] = Quantity / 2m;
        Cancellation.Commit(true);
        object CancellationId = Cancellation.Id;
        Duplicate.Commit(true);

        Assert.Throws<InvalidOperationException>(() => Cancellation.Post());
        Assert.True(Cancellation.Edit(CancellationId));
        Cancellation.GetTable("TradeLine").Rows[0]["Quantity"] = Quantity;
        Cancellation.Commit(true);
        Assert.EndsWith("-000001", Cancellation.Post());
        Assert.Throws<InvalidOperationException>(() => Duplicate.Post());

        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(TradeStatus.Cancelled, Invoice.Status);
        Assert.False(Invoice.CanCreateCreditNote);
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(1, fStore.IntegerResult(@"
select count(*) from FinanceMovement F join FinanceMovement R on R.Id = F.CancellationMovementId
where F.SourceModule = 'SalesInvoice' and R.CancelledMovementId = F.Id", 0));
        Assert.Equal(1, fStore.IntegerResult(@"
select count(*) from JournalEntry J join JournalEntry R on R.Id = J.CancellationDocumentId
where J.SourceModule = 'SalesInvoice' and J.StatusId = 3 and R.CancelledDocumentId = J.Id", 0));
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.True(Delivery.CanCreateInvoice);
        Assert.All(Delivery.GetTable("TradeLine").Rows.Cast<DataRow>(), Line => Assert.Equal(0m, Line.Field<decimal>("InvoicedQuantity")));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesCancellation'", 0));
    }

    /// <summary>
    /// Settles an invoice in two receipts and posts both finance movements and the corresponding journal.
    /// </summary>
    [Fact]
    public void PostsPartialCustomerReceiptsAndRejectsStaleSettlement()
    {
        SalesInvoiceDataModule Invoice = OpenPostedInvoice(OpenPostedDelivery());
        Assert.True(Invoice.CanCreateCustomerReceipt);
        PaymentDataModule First = Invoice.CreateCustomerReceipt();
        PaymentDataModule Stale = Invoice.CreateCustomerReceipt();
        DataRow Settlement = Assert.Single(First.GetTable("PaymentSettlement").Rows.Cast<DataRow>());
        Assert.Equal(359.72m, Settlement.Field<decimal>("Amount"));
        Assert.Equal(359.72m, First.CurrentRow.Field<decimal>("SettledAmount"));
        Settlement["Amount"] = 100m;
        First.Commit(true);
        object ReceiptId = First.Id;
        Assert.Equal(100m, First.CurrentRow.Field<decimal>("Amount"));
        Assert.Equal(0m, First.CurrentRow.Field<decimal>("UnappliedAmount"));
        Stale.Commit(true);

        fStore.ExecSql("update Account set IsActive = 0 where Code = '10-2000'");
        Assert.Throws<InvalidOperationException>(() => First.Post());
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceMovement where SourceTable = 'Payment'", 0));
        Assert.Equal(359.72m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where PersonId is not null")));
        fStore.ExecSql("update Account set IsActive = 1 where Code = '10-2000'");

        Assert.EndsWith("-000001", First.Post());
        Assert.True(First.Edit(ReceiptId));
        Assert.True(First.IsPosted);
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.Equal(2, fStore.IntegerResult("select count(*) from FinanceMovement where SourceTable = 'Payment'", 0));
        Assert.Equal(259.72m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where PersonId is not null")));
        Assert.Equal(100m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where CompanyBankAccountId is not null")));
        Assert.Equal(100m, Convert.ToDecimal(fStore.SelectResult(@"
select L.DebitAmount from JournalEntryLine L join Account A on A.Id = L.AccountId
where L.SourceTable = 'Payment' and A.Code = '10-2000'")));
        Assert.Equal(100m, Convert.ToDecimal(fStore.SelectResult(@"
select L.CreditAmount from JournalEntryLine L join Account A on A.Id = L.AccountId
where L.SourceTable = 'Payment' and A.Code = '10-3000'")));

        PaymentDataModule Second = Invoice.CreateCustomerReceipt();
        Assert.Equal(259.72m, Second.CurrentRow.Field<decimal>("Amount"));
        LocatorDef Definition = DataRegistry.Locators.Get("PaymentSettlementFinanceMovement");
        LocatorRequest Browse = new();
        Browse.Context.Params["ConnectionName"] = fConnection.Name;
        Browse.Context.Params["Row"] = Assert.Single(Second.GetTable("PaymentSettlement").Rows.Cast<DataRow>());
        Locator Locator = TypeStore.CreateInstance<Locator>(Definition.ClassName);
        LocatorResult Result = Locator.Execute(Definition, Browse);
        Assert.Equal(LocatorResultStatus.SingleResult, Result.Status);
        using (MemTable tblResult = Result.Table)
        {
            Assert.Equal(259.72m, Convert.ToDecimal(tblResult.Rows[0]["OpenAmount"]));
        }
        Second.CurrentRow["CompanyBankAccountId"] = DBNull.Value;
        Second.CurrentRow["CashAccountId"] = fStore.SelectResult(@"
select A.Id from CashAccount A join Currency C on C.Id = A.CurrencyId
where C.Code = 'EUR' and A.IsActive = 1 order by A.Code");
        Second.Commit(true);
        Assert.EndsWith("-000002", Second.Post());
        Assert.False(Invoice.CanCreateCustomerReceipt);
        Assert.Throws<InvalidOperationException>(() => Invoice.CreateCustomerReceipt());
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where PersonId is not null")));
        Assert.Equal(259.72m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where CashAccountId is not null")));
        Assert.Equal(259.72m, Convert.ToDecimal(fStore.SelectResult(@"
select L.DebitAmount from JournalEntryLine L join Account A on A.Id = L.AccountId
where L.SourceTable = 'Payment' and A.Code = '10-1000'")));
    }

    /// <summary>
    /// Reverses a customer receipt, restores invoice availability and rejects a duplicate cancellation.
    /// </summary>
    [Fact]
    public void CancelsCustomerReceiptAndReopensInvoiceSettlement()
    {
        SalesInvoiceDataModule Invoice = OpenPostedInvoice(OpenPostedDelivery());
        PaymentDataModule Receipt = Invoice.CreateCustomerReceipt();
        Assert.Throws<InvalidOperationException>(() => Receipt.CreateCancellation());
        Receipt.Commit(true);
        object ReceiptId = Receipt.Id;
        Receipt.Post();
        Assert.False(Invoice.CanCreateCustomerReceipt);
        Assert.True(Receipt.Edit(ReceiptId));

        PaymentDataModule InvalidCancellation = Receipt.CreateCancellation();
        InvalidCancellation.CurrentRow["Amount"] = 1m;
        Assert.Throws<InvalidOperationException>(() => InvalidCancellation.Commit(true));
        PaymentDataModule Cancellation = Receipt.CreateCancellation();
        PaymentDataModule Duplicate = Receipt.CreateCancellation();
        Assert.Equal(359.72m, Cancellation.CurrentRow.Field<decimal>("Amount"));
        Assert.Equal(359.72m, Cancellation.CurrentRow.Field<decimal>("UnappliedAmount"));
        Assert.Empty(Cancellation.GetTable("PaymentSettlement").Rows.Cast<DataRow>());
        Cancellation.Commit(true);
        Duplicate.Commit(true);

        fStore.ExecSql("update Account set IsActive = 0 where Code = '10-3000'");
        Assert.Throws<InvalidOperationException>(() => Cancellation.Post());
        Assert.False(Invoice.CanCreateCustomerReceipt);
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceMovement where SourceModule = 'CustomerReceiptCancellation'", 0));
        Assert.Equal(359.72m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where CompanyBankAccountId is not null")));
        fStore.ExecSql("update Account set IsActive = 1 where Code = '10-3000'");

        Assert.StartsWith("CREC-CANCEL-", Cancellation.Post());
        Assert.Throws<InvalidOperationException>(() => Duplicate.Post());
        Assert.True(Receipt.Edit(ReceiptId));
        Assert.Equal(TradeStatus.Cancelled, Receipt.Status);
        Assert.False(Receipt.CanCreateCancellation);
        Assert.Equal(359.72m, Invoice.CreateCustomerReceipt().CurrentRow.Field<decimal>("Amount"));
        Assert.Equal(359.72m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where PersonId is not null")));
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where CompanyBankAccountId is not null")));
        Assert.Equal(2, fStore.IntegerResult(@"
select count(*) from FinanceMovement F join FinanceMovement R on R.Id = F.CancellationMovementId
where F.SourceModule = 'CustomerReceipt' and R.CancelledMovementId = F.Id and F.Direction = -R.Direction", 0));
        Assert.Equal(1, fStore.IntegerResult(@"
select count(*) from JournalEntry J join JournalEntry R on R.Id = J.CancellationDocumentId
where J.SourceModule = 'CustomerReceipt' and J.StatusId = 3 and R.CancelledDocumentId = J.Id", 0));
        Assert.Equal(359.72m, Convert.ToDecimal(fStore.SelectResult(@"
select L.CreditAmount from JournalEntryLine L join Account A on A.Id = L.AccountId
where L.SourceModule = 'CustomerReceiptCancellation' and A.Code = '10-2000'")));
    }

    /// <summary>
    /// Receives a purchase order in two deliveries at net acquisition cost.
    /// </summary>
    [Fact]
    public void PostsPurchaseDeliveriesUsingNetCost()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        PurchaseOrderDataModule Order = (PurchaseOrderDataModule)DataRegistry.Modules.Get("PurchaseOrder").Create(new UserContext(User));
        Order.Insert();
        Order.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'SUP-HELIOS'");
        Assert.Equal(fStore.SelectResult("select Id from Warehouse where Code = 'WH-000001'"), Order.CurrentRow["WarehouseId"]);

        MemTable tblLines = Order.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        Line["Quantity"] = 10m;
        tblLines.Rows.Add(Line);
        Assert.Equal(11.2m, Line.Field<decimal>("UnitPrice"));
        Line["UnitPrice"] = 15m;
        Line["DiscountPercent"] = 10m;
        Order.Commit(true);
        object Id = Order.Id;
        Assert.Equal(17.55m, Order.CurrentRow.Field<decimal>("TaxAmount"));
        Assert.Throws<InvalidOperationException>(() => Order.CreateDeliveryNote());
        Assert.StartsWith("PO-", Order.Post());
        Assert.True(Order.Edit(Id));

        PurchaseDeliveryNoteDataModule First = Order.CreateDeliveryNote();
        PurchaseDeliveryNoteDataModule Stale = Order.CreateDeliveryNote();
        DataRow Receiving = Assert.Single(First.GetTable("TradeLine").Rows.Cast<DataRow>());
        Assert.Equal(15m, Receiving.Field<decimal>("UnitPrice"));
        Receiving["Quantity"] = 4m;
        First.Commit(true);
        Stale.Commit(true);
        Assert.StartsWith("PDN-", First.Post());
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.Equal(54m, Convert.ToDecimal(fStore.SelectResult(@"
select CostAmount from StockMovement where SourceModule = 'PurchaseDeliveryNote' and Direction = 1")));

        Assert.True(Order.Edit(Id));
        Assert.Equal(TradeStatus.Posted, Order.Status);
        PurchaseDeliveryNoteDataModule Rest = Order.CreateDeliveryNote();
        Assert.Equal(6m, Assert.Single(Rest.GetTable("TradeLine").Rows.Cast<DataRow>()).Field<decimal>("Quantity"));
        Rest.Commit(true);
        Assert.EndsWith("-000002", Rest.Post());
        Assert.True(Order.Edit(Id));
        Assert.Equal(TradeStatus.Completed, Order.Status);
        Assert.False(Order.CanCreateDeliveryNote);
        DataRow Balance = fStore.SelectResults(@"
select B.PrimaryQuantity, B.TotalCostAmount, B.AverageUnitCost
from StockBalance B join Product P on P.Id = B.ProductId join Warehouse W on W.Id = B.WarehouseId
where P.Name = 'Espresso Beans' and W.Code = 'WH-000001'");
        Assert.Equal(310m, Convert.ToDecimal(Balance["PrimaryQuantity"]));
        Assert.Equal(3495m, Convert.ToDecimal(Balance["TotalCostAmount"]));
        Assert.Equal(11.2742m, Convert.ToDecimal(Balance["AverageUnitCost"]));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceMovement", 0));
    }

    /// <summary>
    /// Posts the supplier payable and purchase journal and rejects reinvoicing.
    /// </summary>
    [Fact]
    public void PostsPurchaseInvoiceWithSupplierPayable()
    {
        PurchaseDeliveryNoteDataModule Delivery = OpenPostedPurchaseDelivery();
        object DeliveryId = Delivery.Id;
        PurchaseInvoiceDataModule Invoice = Delivery.CreateInvoice();
        PurchaseInvoiceDataModule Stale = Delivery.CreateInvoice();
        Invoice.Commit(true);
        Stale.Commit(true);

        fStore.ExecSql("update Account set IsActive = 0 where Code = '20-1000'");
        Assert.Throws<InvalidOperationException>(() => Invoice.Post());
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.True(Delivery.CanCreateInvoice);
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceMovement", 0));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from JournalEntry", 0));
        fStore.ExecSql("update Account set IsActive = 1 where Code = '20-1000'");

        Assert.StartsWith("PINV-", Invoice.Post());
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.False(Delivery.CanCreateInvoice);
        Assert.True(Delivery.CanCreateReturn);
        Assert.Equal(-33.9m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(-1, fStore.IntegerResult("select Direction from FinanceMovement where SourceModule = 'PurchaseInvoice'", 0));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'PurchaseInvoice'", 0));

        const string JournalSql = @"
select L.DebitAmount, L.CreditAmount from JournalEntryLine L join Account A on A.Id = L.AccountId
where L.SourceModule = 'PurchaseInvoice' and A.Code = :Code";
        DataRow Expense = fStore.SelectResults(JournalSql, new SqlParams().Add("Code", "60-1000"));
        DataRow Vat = fStore.SelectResults(JournalSql, new SqlParams().Add("Code", "10-5000"));
        DataRow Payable = fStore.SelectResults(JournalSql, new SqlParams().Add("Code", "20-1000"));
        Assert.Equal(30m, Convert.ToDecimal(Expense["DebitAmount"]));
        Assert.Equal(3.9m, Convert.ToDecimal(Vat["DebitAmount"]));
        Assert.Equal(33.9m, Convert.ToDecimal(Payable["CreditAmount"]));
    }

    /// <summary>
    /// Returns received stock at the current average cost and rejects a duplicate return.
    /// </summary>
    [Fact]
    public void PostsPurchaseReturnUsingAverageCost()
    {
        PurchaseDeliveryNoteDataModule Delivery = OpenPostedPurchaseDelivery();
        object DeliveryId = Delivery.Id;
        PurchaseReturnDataModule Return = Delivery.CreateReturn();
        PurchaseReturnDataModule Duplicate = Delivery.CreateReturn();
        Return.Commit(true);
        Duplicate.Commit(true);

        Assert.StartsWith("PRET-", Return.Post());
        Assert.Throws<InvalidOperationException>(() => Duplicate.Post());
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.False(Delivery.CanCreateReturn);
        Assert.True(Delivery.CanCreateInvoice);

        DataRow Movement = fStore.SelectResults("select Direction, UnitCost, CostAmount from StockMovement where SourceModule = 'PurchaseReturn'");
        Assert.Equal(-1, Convert.ToInt32(Movement["Direction"]));
        Assert.Equal(11.2252m, Convert.ToDecimal(Movement["UnitCost"]));
        Assert.Equal(22.4504m, Convert.ToDecimal(Movement["CostAmount"]));
        Assert.Equal(300m, Convert.ToDecimal(fStore.SelectResult(@"
select B.PrimaryQuantity
from StockBalance B join Product P on P.Id = B.ProductId join Warehouse W on W.Id = B.WarehouseId
where P.Name = 'Espresso Beans' and W.Code = 'WH-000001'")));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from FinanceMovement", 0));
    }

    /// <summary>
    /// Reduces the supplier payable for part of an invoice and rejects overlapping corrections.
    /// </summary>
    [Fact]
    public void PostsPartialPurchaseCreditNote()
    {
        PurchaseInvoiceDataModule Invoice = OpenPostedPurchaseInvoice(OpenPostedPurchaseDelivery());
        object InvoiceId = Invoice.Id;
        PurchaseCreditNoteDataModule Credit = Invoice.CreateCreditNote();
        PurchaseCreditNoteDataModule Stale = Invoice.CreateCreditNote();
        PurchaseCancellationDataModule Cancellation = Invoice.CreateCancellation();
        Assert.Single(Credit.GetTable("TradeLine").Rows.Cast<DataRow>())["Quantity"] = 1m;
        Credit.Commit(true);
        Stale.Commit(true);
        Cancellation.Commit(true);

        Assert.StartsWith("PCN-", Credit.Post());
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.Throws<InvalidOperationException>(() => Cancellation.Post());
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.False(Invoice.CanCreateCancellation);
        Assert.True(Invoice.CanCreateCreditNote);
        Assert.Equal(-16.95m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(1, fStore.IntegerResult("select Direction from FinanceMovement where SourceModule = 'PurchaseCreditNote'", 0));
        Assert.Equal(16.95m, Convert.ToDecimal(fStore.SelectResult(@"
select L.DebitAmount from JournalEntryLine L join Account A on A.Id = L.AccountId
where L.SourceModule = 'PurchaseCreditNote' and A.Code = '20-1000'")));
        Assert.Equal(1m, Assert.Single(Invoice.CreateCreditNote().GetTable("TradeLine").Rows.Cast<DataRow>()).Field<decimal>("Quantity"));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'PurchaseCreditNote'", 0));
    }

    /// <summary>
    /// Cancels a purchase invoice in full and allows the purchase delivery to be invoiced again.
    /// </summary>
    [Fact]
    public void PostsPurchaseCancellationAndReleasesDelivery()
    {
        PurchaseDeliveryNoteDataModule Delivery = OpenPostedPurchaseDelivery();
        object DeliveryId = Delivery.Id;
        PurchaseInvoiceDataModule Invoice = OpenPostedPurchaseInvoice(Delivery);
        object InvoiceId = Invoice.Id;
        PurchaseCancellationDataModule Cancellation = Invoice.CreateCancellation();
        PurchaseCancellationDataModule Duplicate = Invoice.CreateCancellation();
        Cancellation.Commit(true);
        Duplicate.Commit(true);

        fStore.ExecSql("update Account set IsActive = 0 where Code = '10-5000'");
        Assert.Throws<InvalidOperationException>(() => Cancellation.Post());
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(TradeStatus.Posted, Invoice.Status);
        Assert.Equal(-33.9m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        fStore.ExecSql("update Account set IsActive = 1 where Code = '10-5000'");

        Assert.EndsWith("-000001", Cancellation.Post());
        Assert.Throws<InvalidOperationException>(() => Duplicate.Post());
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(TradeStatus.Cancelled, Invoice.Status);
        Assert.False(Invoice.CanCreateCreditNote);
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(1, fStore.IntegerResult(@"
select count(*) from FinanceMovement F join FinanceMovement R on R.Id = F.CancellationMovementId
where F.SourceModule = 'PurchaseInvoice' and R.CancelledMovementId = F.Id and F.Direction = -R.Direction", 0));
        Assert.Equal(1, fStore.IntegerResult(@"
select count(*) from JournalEntry J join JournalEntry R on R.Id = J.CancellationDocumentId
where J.SourceModule = 'PurchaseInvoice' and J.StatusId = 3 and R.CancelledDocumentId = J.Id", 0));
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.True(Delivery.CanCreateInvoice);
        Assert.Equal(2m, Assert.Single(Delivery.CreateInvoice().GetTable("TradeLine").Rows.Cast<DataRow>()).Field<decimal>("Quantity"));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'PurchaseCancellation'", 0));
    }

    /// <summary>
    /// Pays a purchase invoice in part, reverses the payment, and releases the settlement amount.
    /// </summary>
    [Fact]
    public void PostsAndCancelsSupplierPayment()
    {
        PurchaseInvoiceDataModule Invoice = OpenPostedPurchaseInvoice(OpenPostedPurchaseDelivery());
        Assert.True(Invoice.CanCreateSupplierPayment);
        PaymentDataModule Payment = Invoice.CreateSupplierPayment();
        PaymentDataModule Stale = Invoice.CreateSupplierPayment();
        DataRow Settlement = Assert.Single(Payment.GetTable("PaymentSettlement").Rows.Cast<DataRow>());
        Assert.Equal(33.9m, Settlement.Field<decimal>("Amount"));
        Settlement["Amount"] = 10m;
        Payment.Commit(true);
        object PaymentId = Payment.Id;
        Stale.Commit(true);

        Assert.StartsWith("SPAY-", Payment.Post());
        Assert.Throws<InvalidOperationException>(() => Stale.Post());
        Assert.True(Payment.Edit(PaymentId));
        Assert.Equal(-23.9m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where PersonId is not null")));
        Assert.Equal(-10m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where CompanyBankAccountId is not null")));
        const string JournalSql = @"
select L.DebitAmount, L.CreditAmount from JournalEntryLine L join Account A on A.Id = L.AccountId
where L.SourceModule = :Module and A.Code = :Code";
        DataRow Payable = fStore.SelectResults(JournalSql, new SqlParams().Add("Module", "SupplierPayment").Add("Code", "20-1000"));
        DataRow Bank = fStore.SelectResults(JournalSql, new SqlParams().Add("Module", "SupplierPayment").Add("Code", "10-2000"));
        Assert.Equal(10m, Convert.ToDecimal(Payable["DebitAmount"]));
        Assert.Equal(10m, Convert.ToDecimal(Bank["CreditAmount"]));

        PaymentDataModule Rest = Invoice.CreateSupplierPayment();
        Assert.Equal(23.9m, Rest.CurrentRow.Field<decimal>("Amount"));
        LocatorDef Definition = DataRegistry.Locators.Get("PaymentSettlementFinanceMovement");
        LocatorRequest Browse = new();
        Browse.Context.Params["ConnectionName"] = fConnection.Name;
        Browse.Context.Params["Row"] = Assert.Single(Rest.GetTable("PaymentSettlement").Rows.Cast<DataRow>());
        LocatorResult Result = TypeStore.CreateInstance<Locator>(Definition.ClassName).Execute(Definition, Browse);
        Assert.Equal(LocatorResultStatus.SingleResult, Result.Status);
        using (MemTable tblResult = Result.Table)
        {
            Assert.Equal(23.9m, Convert.ToDecimal(tblResult.Rows[0]["OpenAmount"]));
        }

        PaymentDataModule Cancellation = Payment.CreateCancellation();
        PaymentDataModule Duplicate = Payment.CreateCancellation();
        Cancellation.Commit(true);
        Duplicate.Commit(true);
        Assert.StartsWith("SPAY-CANCEL-", Cancellation.Post());
        Assert.Throws<InvalidOperationException>(() => Duplicate.Post());
        Assert.True(Payment.Edit(PaymentId));
        Assert.Equal(TradeStatus.Cancelled, Payment.Status);
        Assert.Equal(-33.9m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where PersonId is not null")));
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance where CompanyBankAccountId is not null")));
        DataRow ReversedPayable = fStore.SelectResults(JournalSql, new SqlParams().Add("Module", "SupplierPaymentCancellation").Add("Code", "20-1000"));
        DataRow ReversedBank = fStore.SelectResults(JournalSql, new SqlParams().Add("Module", "SupplierPaymentCancellation").Add("Code", "10-2000"));
        Assert.Equal(10m, Convert.ToDecimal(ReversedPayable["CreditAmount"]));
        Assert.Equal(10m, Convert.ToDecimal(ReversedBank["DebitAmount"]));
        Assert.Equal(2, fStore.IntegerResult(@"
select count(*) from FinanceMovement F join FinanceMovement R on R.Id = F.CancellationMovementId
where F.SourceModule = 'SupplierPayment' and R.CancelledMovementId = F.Id and F.Direction = -R.Direction", 0));
        Assert.Equal(33.9m, Invoice.CreateSupplierPayment().CurrentRow.Field<decimal>("Amount"));
        Assert.EndsWith("-000002", Stale.Post());
        Assert.False(Invoice.CanCreateSupplierPayment);
    }

    /// <summary>
    /// Posts a transfer in two legs and reverses it using the original cost.
    /// </summary>
    [Fact]
    public void PostsAndCancelsStockTransfer()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        object Main = fStore.SelectResult("select Id from Warehouse where Code = 'WH-000001'");
        object Retail = fStore.SelectResult("select Id from Warehouse where Code = 'WH-000002'");
        StockTradeDataModule Transfer = CreateStockDraft(User, StockTradeOperation.Transfer, Main, 10m);
        Transfer.CurrentRow["ToWarehouseId"] = Retail;
        Transfer.Commit(true);
        object TransferId = Transfer.Id;
        Assert.StartsWith("STK-", Transfer.Post());
        Assert.True(Transfer.Edit(TransferId));
        Assert.Equal(112m, Transfer.CurrentRow.Field<decimal>("TotalCostAmount"));
        Assert.Equal(290m, GetBeansBalance(Main));
        Assert.Equal(50m, GetBeansBalance(Retail));

        StockTradeDataModule Receipt = CreateStockDraft(User, StockTradeOperation.Receipt, Retail, 2m, 30m);
        Receipt.Commit(true);
        Receipt.Post();

        StockTradeDataModule Cancellation = Transfer.CreateCancellation();
        StockTradeDataModule Duplicate = Transfer.CreateCancellation();
        Assert.Equal(Retail, Cancellation.CurrentRow["WarehouseId"]);
        Assert.Equal(Main, Cancellation.CurrentRow["ToWarehouseId"]);
        Cancellation.Commit(true);
        object CancellationId = Cancellation.Id;
        Duplicate.Commit(true);
        Cancellation.Post();
        Assert.Throws<InvalidOperationException>(() => Duplicate.Post());
        Assert.True(Transfer.Edit(TransferId));
        Assert.Equal(TradeStatus.Cancelled, Transfer.Status);
        Assert.True(Cancellation.Edit(CancellationId));
        Assert.Equal(112m, Cancellation.CurrentRow.Field<decimal>("TotalCostAmount"));
        Assert.Equal(300m, GetBeansBalance(Main));
        Assert.Equal(42m, GetBeansBalance(Retail));
        Assert.Equal(5, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'StockTrade'", 0));
    }

    /// <summary>
    /// Values receipts at entered cost and issues at average cost without partial posting on insufficient stock.
    /// </summary>
    [Fact]
    public void PostsStockReceiptsAndIssuesAtTheirApplicableCosts()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        object Main = fStore.SelectResult("select Id from Warehouse where Code = 'WH-000001'");
        StockTradeDataModule Receipt = CreateStockDraft(User, StockTradeOperation.Receipt, Main, 10m, 15m);
        Receipt.Commit(true);
        object ReceiptId = Receipt.Id;
        Assert.EndsWith("-000001", Receipt.Post());
        Assert.True(Receipt.Edit(ReceiptId));
        Assert.Equal(150m, Receipt.CurrentRow.Field<decimal>("TotalCostAmount"));

        StockTradeDataModule Issue = CreateStockDraft(User, StockTradeOperation.Issue, Main, 1000m);
        Issue.Commit(true);
        object IssueId = Issue.Id;
        Assert.Throws<InvalidOperationException>(() => Issue.Post());
        Assert.Equal(310m, GetBeansBalance(Main));
        Assert.True(Issue.Edit(IssueId));
        Assert.Equal(TradeStatus.Draft, Issue.Status);
        Assert.Single(Issue.GetTable("StockTradeLine").Rows.Cast<DataRow>())["Quantity"] = 5m;
        Issue.Commit(true);
        Assert.EndsWith("-000002", Issue.Post());
        Assert.True(Issue.Edit(IssueId));
        Assert.Equal(56.613m, Issue.CurrentRow.Field<decimal>("TotalCostAmount"));
        Assert.Equal(305m, GetBeansBalance(Main));
        Assert.Equal(2, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'StockTrade'", 0));
    }

    /// <summary>
    /// Creates a stock draft for espresso beans in the specified warehouse.
    /// </summary>
    StockTradeDataModule CreateStockDraft(AppUser User, StockTradeOperation Operation, object Warehouse, decimal Quantity, decimal UnitCost = 0m, string ProductName = "Espresso Beans")
    {
        StockTradeDataModule Stock = (StockTradeDataModule)DataRegistry.Modules.Get("StockTrade").Create(new UserContext(User));
        Stock.Insert();
        Stock.CurrentRow["OperationTypeId"] = (int)Operation;
        Stock.CurrentRow["WarehouseId"] = Warehouse;
        MemTable tblLines = Stock.GetTable("StockTradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = :Name", null, new SqlParams().Add("Name", ProductName));
        Line["Quantity"] = Quantity;
        Line["UnitCost"] = UnitCost;
        tblLines.Rows.Add(Line);
        return Stock;
    }

    /// <summary>
    /// Returns the espresso bean quantity in the specified warehouse.
    /// </summary>
    decimal GetBeansBalance(object Warehouse)
    {
        return Convert.ToDecimal(fStore.SelectResult(@"
select B.PrimaryQuantity from StockBalance B join Product P on P.Id = B.ProductId
where P.Name = 'Espresso Beans' and B.WarehouseId = :Warehouse", 0m,
            new SqlParams().Add("Warehouse", Warehouse)));
    }

    /// <summary>
    /// Posts positive and negative count adjustments and omits unchanged stock.
    /// </summary>
    [Fact]
    public void PostsStockCountDifferencesUsingTheCountDate()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        StockCountDataModule Count = (StockCountDataModule)DataRegistry.Modules.Get("StockCount").Create(new UserContext(User));
        Count.Insert();
        DateTime CountDate = DateTime.Today.AddDays(-2);
        Count.CurrentRow["CountDate"] = CountDate;

        DataRow Beans = AddStockCountLine(Count, "Espresso Beans", 305m);
        Assert.Equal(300m, Beans.Field<decimal>("SystemQuantity"));
        Beans["UnitCost"] = 14m;
        Assert.Equal(70m, Beans.Field<decimal>("DifferenceCostAmount"));
        AddStockCountLine(Count, "Coffee Machine", 98m)["UnitCost"] = 99m;
        AddStockCountLine(Count, "Laptop Computer 14", 50m);
        Count.Commit(true);
        object Id = Count.Id;
        Assert.StartsWith("SC-", Count.Post());
        Assert.True(Count.Edit(Id));
        Assert.Equal(TradeStatus.Posted, Count.Status);
        Assert.Equal(2, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'StockCount'", 0));

        const string MovementSql = @"
select M.Direction, M.PrimaryQuantity, M.CostAmount, M.MovementDate
from StockMovement M join Product P on P.Id = M.ProductId
where M.SourceModule = 'StockCount' and P.Name = :Product";
        DataRow Increase = fStore.SelectResults(MovementSql, new SqlParams().Add("Product", "Espresso Beans"));
        DataRow Decrease = fStore.SelectResults(MovementSql, new SqlParams().Add("Product", "Coffee Machine"));
        Assert.Equal(1, Convert.ToInt32(Increase["Direction"]));
        Assert.Equal(5m, Convert.ToDecimal(Increase["PrimaryQuantity"]));
        Assert.Equal(70m, Convert.ToDecimal(Increase["CostAmount"]));
        Assert.Equal(CountDate, Convert.ToDateTime(Increase["MovementDate"]).Date);
        Assert.Equal(-1, Convert.ToInt32(Decrease["Direction"]));
        Assert.Equal(2m, Convert.ToDecimal(Decrease["PrimaryQuantity"]));
        Assert.Equal(350m, Convert.ToDecimal(Decrease["CostAmount"]));
        Assert.Equal(305m, GetBeansBalance(Count.CurrentRow["WarehouseId"]));
        Assert.Throws<InvalidOperationException>(() => Count.Commit(true));
    }

    /// <summary>
    /// Rejects stock changes after a count and rolls back earlier adjustments and numbering.
    /// </summary>
    [Fact]
    public void RejectsStaleStockCountWithoutPartialAdjustment()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        StockCountDataModule Count = (StockCountDataModule)DataRegistry.Modules.Get("StockCount").Create(new UserContext(User));
        Count.Insert();
        object Warehouse = Count.CurrentRow["WarehouseId"];
        using (DataTable tblProducts = fStore.Select("select Name from Product where Name in ('Coffee Machine', 'Espresso Beans') order by Id"))
        {
            string First = tblProducts.Rows[0].Field<string>("Name");
            string Second = tblProducts.Rows[1].Field<string>("Name");
            DataRow FirstLine = AddStockCountLine(Count, First, 0m);
            FirstLine["CountedQuantity"] = FirstLine.Field<decimal>("SystemQuantity") + 1m;
            DataRow SecondLine = AddStockCountLine(Count, Second, 0m);
            decimal Original = SecondLine.Field<decimal>("SystemQuantity");
            SecondLine["CountedQuantity"] = Original + 2m;
            DataRow Duplicate = AddStockCountLine(Count, Second, 0m);
            Assert.Throws<InvalidOperationException>(() => Count.Commit(true));
            Assert.Equal(0, fStore.IntegerResult("select count(*) from StockCount", 0));
            Duplicate.Delete();
            Count.Commit(true);
            object CountId = Count.Id;

            StockTradeDataModule Receipt = CreateStockDraft(User, StockTradeOperation.Receipt, Warehouse, 1m, 12m, Second);
            Receipt.Commit(true);
            Receipt.Post();

            Assert.True(Count.Edit(CountId));
            Assert.Equal(Original, Assert.Single(Count.GetTable("StockCountLine").Rows.Cast<DataRow>(),
                Row => Row.Field<string>("ProductName") == Second).Field<decimal>("SystemQuantity"));
            Assert.Contains("Stock changed", Assert.Throws<InvalidOperationException>(() => Count.Post()).Message);
            Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'StockCount'", 0));
            Assert.Equal(1, fStore.IntegerResult("select NextNumber from SYS_NUMBER_SERIES where Code = 'StockCount'", 0));
            Assert.True(Count.Edit(CountId));
            Assert.Equal(TradeStatus.Draft, Count.Status);
        }
    }

    /// <summary>
    /// Adds a count line with a selected product and entered physical quantity.
    /// </summary>
    DataRow AddStockCountLine(StockCountDataModule Count, string ProductName, decimal Quantity)
    {
        MemTable tblLines = Count.GetTable("StockCountLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = :Name", null, new SqlParams().Add("Name", ProductName));
        Line["CountedQuantity"] = Quantity;
        tblLines.Rows.Add(Line);
        return Line;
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
        Assert.Equal(1, Convert.ToInt32(fStore.SelectResult("select NextNumber from SYS_NUMBER_SERIES where Code = 'SalesOrder'")));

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
