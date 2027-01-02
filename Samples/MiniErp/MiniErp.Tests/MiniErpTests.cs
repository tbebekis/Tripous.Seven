using Microsoft.AspNetCore.DataProtection;
using Samples.SharedWebLib;
using Tripous.RemoteOps;

namespace MiniErp.Tests;

/// <summary>
/// Exercises MiniErp data workflows using a fresh SQLite database for each test.
/// </summary>
public sealed class MiniErpTests : IDisposable
{
    /// <summary>
    /// Prepares the fixture database with the same setup routine as the application hosts.
    /// </summary>
    sealed class TestDatabase : AppDbBase
    {
        /// <summary>
        /// Prepares the supplied SQLite connection.
        /// </summary>
        public TestDatabase(DbConnectionInfo Connection, bool LoadSampleData)
            : base(LoadSampleData)
        {
            InitializeConnection(Connection);
        }
    }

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

    /// <summary>
    /// Cancels a direct invoice whose line inherits the warehouse from the header.
    /// </summary>
    [Theory]
    [InlineData("SalesInvoice", "CUST-ACME")]
    [InlineData("PurchaseInvoice", "SUP-HELIOS")]
    public void CancelsDirectInvoiceWithInheritedWarehouse(string ModuleName, string PersonCode)
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        TradeDataModule Invoice = (TradeDataModule)DataRegistry.Modules.Get(ModuleName).Create(new UserContext(User));
        Invoice.Insert();
        Invoice.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = :Code", null,
            new SqlParams().Add("Code", PersonCode));
        MemTable tblLines = Invoice.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        Line["Quantity"] = 1m;
        Line["UnitPrice"] = 15m;
        tblLines.Rows.Add(Line);
        Invoice.Commit(true);
        object InvoiceId = Invoice.Id;
        Invoice.Post();
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.False(Invoice.CurrentRow.IsNull("WarehouseId"));
        Assert.True(Assert.Single(tblLines.Rows.Cast<DataRow>()).IsNull("WarehouseId"));

        TradeDataModule Cancellation = Invoice switch
        {
            SalesInvoiceDataModule Sale => Sale.CreateCancellation(),
            PurchaseInvoiceDataModule Purchase => Purchase.CreateCancellation(),
            _ => throw new InvalidOperationException(ModuleName)
        };
        DataRow CancellationLine = Assert.Single(Cancellation.GetTable("TradeLine").Rows.Cast<DataRow>());
        Assert.Equal(Invoice.CurrentRow["WarehouseId"], CancellationLine["WarehouseId"]);
        Cancellation.Commit(true);
        Cancellation.Post();

        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(TradeStatus.Cancelled, Invoice.Status);
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
    }

    /// <summary>
    /// Blocks creation and posting while a full or partial invoice settlement is active.
    /// </summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void InvoiceCancellationRequiresPaymentReversal(bool Sale, bool Partial)
    {
        TradeDataModule Invoice = Sale
            ? OpenPostedInvoice(OpenPostedDelivery())
            : OpenPostedPurchaseInvoice(OpenPostedPurchaseDelivery());
        object InvoiceId = Invoice.Id;
        decimal Total = Invoice.CurrentRow.Field<decimal>("TotalAmount");
        decimal Paid = Partial ? 10m : Total;
        decimal Direction = Sale ? 1m : -1m;
        PaymentDataModule Payment = Sale
            ? ((SalesInvoiceDataModule)Invoice).CreateCustomerReceipt()
            : ((PurchaseInvoiceDataModule)Invoice).CreateSupplierPayment();
        Payment.GetTable("PaymentSettlement").Rows[0]["Amount"] = Paid;
        Payment.Commit(true);
        object PaymentId = Payment.Id;
        TradeDataModule Cancellation = Sale
            ? ((SalesInvoiceDataModule)Invoice).CreateCancellation()
            : ((PurchaseInvoiceDataModule)Invoice).CreateCancellation();
        Cancellation.Commit(true);
        object CancellationId = Cancellation.Id;
        Payment.Post();

        if (Invoice is SalesInvoiceDataModule Sales)
        {
            Assert.False(Sales.CanCreateCancellation);
            Assert.Throws<InvalidOperationException>(() => Sales.CreateCancellation());
        }
        else
        {
            PurchaseInvoiceDataModule Purchase = (PurchaseInvoiceDataModule)Invoice;
            Assert.False(Purchase.CanCreateCancellation);
            Assert.Throws<InvalidOperationException>(() => Purchase.CreateCancellation());
        }
        Assert.Contains("active payments", Assert.Throws<InvalidOperationException>(() => Cancellation.Post()).Message);
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(TradeStatus.Posted, Invoice.Status);
        Assert.True(Invoice.CurrentRow.IsNull("CancelledByTradeId"));
        Assert.True(Cancellation.Edit(CancellationId));
        Assert.Equal(TradeStatus.Draft, Cancellation.Status);
        const string PartnerBalance = "select Balance from FinanceBalance where PersonId is not null";
        const string BankBalance = "select Balance from FinanceBalance where CompanyBankAccountId is not null";
        const string Settled = @"
select sum(S.Amount)
from PaymentSettlement S
join Payment P on P.Id = S.PaymentId
join FinanceMovement M on M.Id = S.FinanceMovementId
where P.StatusId = 2 and P.IsCancelled = 0 and M.SourceTable = 'Trade'
    and M.SourceId = :InvoiceId and M.CancellationMovementId is null";
        SqlParams Params = new SqlParams().Add("InvoiceId", InvoiceId);
        Assert.Equal(Paid, Convert.ToDecimal(fStore.SelectResult(Settled, 0m, Params)));
        Assert.Equal(Direction * (Total - Paid), Convert.ToDecimal(fStore.SelectResult(PartnerBalance)));
        Assert.Equal(Direction * Paid, Convert.ToDecimal(fStore.SelectResult(BankBalance)));

        Assert.True(Payment.Edit(PaymentId));
        PaymentDataModule Reversal = Payment.CreateCancellation();
        Reversal.Commit(true);
        Reversal.Post();
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult(Settled, 0m, Params)));
        Assert.True(Sale ? ((SalesInvoiceDataModule)Invoice).CanCreateCancellation
            : ((PurchaseInvoiceDataModule)Invoice).CanCreateCancellation);
        LocatorDef Definition = DataRegistry.Locators.Get("PaymentSettlementFinanceMovement");
        DataRow Line = Payment.GetTable("PaymentSettlement").Rows[0];
        LocatorRequest Browse = new() { Context = LocatorContext.FromRow(Definition, Line) };
        string Module = Sale ? "CustomerReceipt" : "SupplierPayment";
        Assert.Equal("SingleResult", SearchSettlement(Invoice.UserContext, Module, Browse)["Status"]);
        Cancellation.Post();
        Assert.Equal("NoResult", SearchSettlement(Invoice.UserContext, Module, Browse)["Status"]);
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(TradeStatus.Cancelled, Invoice.Status);
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult(PartnerBalance)));
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult(BankBalance)));
    }

    /// <summary>
    /// Both discount bases are 1554. Reconstructing either amount from 0.0644 percent gives 1.0008.
    /// </summary>
    [Theory]
    [InlineData("SalesInvoice", "CUST-ACME")]
    [InlineData("PurchaseInvoice", "SUP-HELIOS")]
    public void InvoiceCancellationPreservesExactDiscountsAndTaxes(string ModuleName, string PersonCode)
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        TradeDataModule Invoice = (TradeDataModule)DataRegistry.CreateModule(ModuleName, new UserContext(User));
        Invoice.Insert();
        Invoice.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = :Code", null,
            new SqlParams().Add("Code", PersonCode));
        object Product = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        MemTable tblLines = Invoice.GetTable("TradeLine");
        foreach (decimal Price in new[] { 1554m, 1m })
        {
            DataRow Line = tblLines.NewRow();
            Line["ProductId"] = Product;
            Line["Quantity"] = 1m;
            Line["UnitPrice"] = Price;
            tblLines.Rows.Add(Line);
        }
        tblLines.Rows[0]["DiscountAmount"] = 1m;
        Invoice.CurrentRow["DiscountAmount"] = 1m;
        Invoice.Commit(true);
        object InvoiceId = Invoice.Id;
        Invoice.Post();
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(1m, tblLines.Rows[0]["DiscountAmount"]);
        Assert.Equal(1m, Invoice.CurrentRow["DiscountAmount"]);
        TradeDataModule Cancellation = Invoice is SalesInvoiceDataModule Sales
            ? Sales.CreateCancellation()
            : ((PurchaseInvoiceDataModule)Invoice).CreateCancellation();
        Cancellation.Commit(true);
        Assert.Equal(1m, Cancellation.CurrentRow["DiscountAmount"]);
        Assert.Equal(1m, Cancellation.GetTable("TradeLine").Rows[0]["DiscountAmount"]);
        SqlParams Params = new SqlParams().Add("Invoice", InvoiceId).Add("Cancellation", Cancellation.Id);
        Assert.Equal(2, Convert.ToInt32(fStore.SelectResult(@"
select count(*) from TradeLine C
join TradeLine I on I.Id = C.SourceTradeLineId
join TradeLineTax CT on CT.TradeLineId = C.Id
join TradeLineTax IT on IT.TradeLineId = I.Id and IT.TaxRuleId = CT.TaxRuleId
where I.TradeId = :Invoice and C.TradeId = :Cancellation
    and C.DiscountAmount = I.DiscountAmount and C.DocumentDiscountAmount = I.DocumentDiscountAmount
    and CT.TaxableAmount = IT.TaxableAmount and CT.TaxAmount = IT.TaxAmount
    and C.TotalAmount = I.TotalAmount", 0, Params)));
        Assert.Equal(1, Convert.ToInt32(fStore.SelectResult(@"
select count(*) from TradeTax C join TradeTax I on C.TaxRuleId = I.TaxRuleId
where I.TradeId = :Invoice and C.TradeId = :Cancellation
    and C.TaxableAmount = I.TaxableAmount and C.TaxAmount = I.TaxAmount
    and C.TotalAmount = I.TotalAmount", 0, Params)));
        Cancellation.Post();
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Equal(TradeStatus.Cancelled, Invoice.Status);
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
    }

    /// <summary>
    /// Posts a full settlement, credits the settled invoice, and reverses the settlement.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CreditsFullySettledInvoiceAndReversesPayment(bool IsSale)
    {
        TradeDataModule Invoice = IsSale
            ? OpenPostedInvoice(OpenPostedDelivery())
            : OpenPostedPurchaseInvoice(OpenPostedPurchaseDelivery());
        PaymentDataModule Payment = IsSale
            ? ((SalesInvoiceDataModule)Invoice).CreateCustomerReceipt()
            : ((PurchaseInvoiceDataModule)Invoice).CreateSupplierPayment();

        const string PartnerBalanceSql = "select Balance from FinanceBalance where PersonId is not null";
        const string BankBalanceSql = "select Balance from FinanceBalance where CompanyBankAccountId is not null";
        decimal Amount = IsSale ? 359.72m : 33.90m;
        decimal SignedAmount = IsSale ? Amount : -Amount;
        Payment.Commit(true);
        object PaymentId = Payment.Id;
        Payment.Post();
        Assert.True(Payment.Edit(PaymentId));
        Assert.Equal(Amount, Payment.CurrentRow.Field<decimal>("SettledAmount"));
        Assert.Equal(0m, Payment.CurrentRow.Field<decimal>("UnappliedAmount"));
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult(PartnerBalanceSql)));
        Assert.Equal(SignedAmount, Convert.ToDecimal(fStore.SelectResult(BankBalanceSql)));

        TradeDataModule Credit = IsSale
            ? ((SalesInvoiceDataModule)Invoice).CreateCreditNote()
            : ((PurchaseInvoiceDataModule)Invoice).CreateCreditNote();
        Credit.Commit(true);
        Credit.Post();
        Assert.Equal(-SignedAmount, Convert.ToDecimal(fStore.SelectResult(PartnerBalanceSql)));
        Assert.Equal(SignedAmount, Convert.ToDecimal(fStore.SelectResult(BankBalanceSql)));

        PaymentDataModule Cancellation = Payment.CreateCancellation();
        Cancellation.Commit(true);
        string Code = Cancellation.Post();
        Assert.True(Payment.Edit(PaymentId));
        Assert.Equal(TradeStatus.Cancelled, Payment.Status);
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult(PartnerBalanceSql)));
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult(BankBalanceSql)));
        DataRow Journal = fStore.SelectResults(@"
select TotalDebit, TotalCredit from JournalEntry where DocumentCode = :Code", new SqlParams().Add("Code", Code));
        Assert.Equal(Amount, Convert.ToDecimal(Journal["TotalDebit"]));
        Assert.Equal(Amount, Convert.ToDecimal(Journal["TotalCredit"]));
    }

    /// <summary>
    /// Blocks manual invoice lines until a parent and its trading partner are available.
    /// </summary>
    [Fact]
    public async Task RequiresPurchaseInvoiceHeaderBeforeAddingLine()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Invoice = DataRegistry.CreateModule("PurchaseInvoice", new UserContext(User));
        MemTable tblLines = Invoice.GetTable("TradeLine");
        Assert.False(Invoice.CanAddDetailLine(tblLines));

        Invoice.Insert();
        Assert.False(Invoice.CanAddDetailLine(tblLines));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await Invoice.AddDetailAsync(tblLines));
        Assert.Empty(tblLines.Rows.Cast<DataRow>());

        Invoice.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'SUP-HELIOS'");
        Assert.True(Invoice.CanAddDetailLine(tblLines));
        DataModule Server = DataRegistry.CreateModule("PurchaseInvoice", Invoice.UserContext);
        JsonDataTable Defaults = Server.JsonGetRowDefaults("TradeLine", Invoice.Id.ToString(), Invoice.JsonInitialize());
        Assert.Single(Defaults.Rows);
        Assert.Empty(tblLines.Rows);
        Assert.Same(await Invoice.AddDetailAsync(tblLines), Assert.Single(tblLines.Rows.Cast<DataRow>()));
    }

    /// <summary>
    /// Remote defaults must respect the same header requirements as local detail insertion.
    /// </summary>
    [Theory]
    [InlineData("PurchaseInvoice", "TradeLine", "PersonId")]
    [InlineData("SupplierPayment", "PaymentSettlement", "PersonId")]
    [InlineData("StockCount", "StockCountLine", "WarehouseId")]
    [InlineData("StockTrade", "StockTradeLine", "WarehouseId")]
    public void RemoteDefaultsRequireDetailHeader(string ModuleName, string DetailName, string FieldName)
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        UserContext Context = new(User);
        DataModule Client = DataRegistry.CreateModule(ModuleName, Context);
        Client.Insert();
        Client.CurrentRow[FieldName] = DBNull.Value;
        Assert.False(Client.CanAddDetailLine(Client.GetTable(DetailName)));

        DataModule Server = DataRegistry.CreateModule(ModuleName, Context);
        JsonDataModule Working = Client.JsonInitialize();
        Assert.Throws<InvalidOperationException>(() =>
            Server.JsonGetRowDefaults(DetailName, Client.Id.ToString(), Working));
        Assert.Empty(Server.GetTable(DetailName).Rows);
    }

    /// <summary>
    /// Recalculates a working sales order while preserving pending edits and the persisted draft.
    /// </summary>
    [Fact]
    public void RecalculatesWorkingOrderWithoutSaving()
    {
        DataModule Order = OpenSampleOrder();
        JsonDataModule Draft = Order.JsonInitialize();
        JsonDataTable Header = Draft.Tables.Single(Table => Table.Name == "Trade");
        JsonDataTable Lines = Draft.Tables.Single(Table => Table.Name == "TradeLine");
        JsonDataRow Beans = Lines.Rows.Single(Row => Equals(Row.Data[Lines.Columns.FindIndex(Column => Column.Name == "ProductCode")], "000002"));
        string RowKey = (string)Beans.Data[Lines.Columns.FindIndex(Column => Column.Name == "Id")];
        int UnitPrice = Lines.Columns.FindIndex(Column => Column.Name == "UnitPrice");
        int ExternalRef = Header.Columns.FindIndex(Column => Column.Name == "ExternalRef");
        int TotalAmount = Header.Columns.FindIndex(Column => Column.Name == "TotalAmount");
        Beans.Data[UnitPrice] = 30m;
        Beans.State = (int)DataRowState.Modified;
        Assert.Single(Header.Rows).Data[ExternalRef] = "Pending edit";
        Assert.Single(Header.Rows).State = (int)DataRowState.Modified;

        SalesOrderDataModule Preview = (SalesOrderDataModule)DataRegistry.CreateModule("SalesOrder", Order.UserContext);
        JsonDataModule Calculated = Preview.JsonCalculate(Draft, "TradeLine", "UnitPrice", RowKey);
        JsonDataRow CalculatedHeader = Assert.Single(Calculated.Tables.Single(Table => Table.Name == "Trade").Rows);
        Assert.Equal("Pending edit", CalculatedHeader.Data[ExternalRef]);
        Assert.Equal(377.80m, Convert.ToDecimal(CalculatedHeader.Data[TotalAmount]));
        Assert.Equal((int)DataRowState.Modified, CalculatedHeader.State);

        Assert.True(Order.Edit(Order.Id));
        Assert.True(Order.CurrentRow.IsNull("ExternalRef"));
        Assert.Equal(359.72m, Order.CurrentRow.Field<decimal>("TotalAmount"));
    }

    /// <summary>
    /// Uses the primary unit only when the caller supplied no meaningful unit.
    /// </summary>
    [Fact]
    public void ResolvesSalesPriceUnit()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataRow Price = fStore.SelectResults(@"
            select P.ProductId, P.UnitOfMeasureId, P.PriceListTypeId, T.CurrencyId
            from PriceList P
            join PriceListType T on T.Id = P.PriceListTypeId
            join Product A on A.Id = P.ProductId and A.PrimaryUnitOfMeasureId = P.UnitOfMeasureId
            where P.IsActive <> 0 and T.IsActive <> 0 and P.CustomerId is null
                and P.MinQuantity = 1 and P.ValidTo is null
            order by P.Id");
        PriceResolveArgs Args = new()
        {
            TradeType = TradeType.Sales,
            ProductId = Price.Field<string>("ProductId"),
            PriceListTypeId = Price.Field<string>("PriceListTypeId"),
            CurrencyId = Price.Field<string>("CurrencyId"),
            TradeDate = new DateTime(2026, 12, 1),
            Quantity = 1m,
        };
        SalesPriceResolver Resolver = new(fStore);
        string Unit = Price.Field<string>("UnitOfMeasureId");
        List<bool> Found = [Resolver.Resolve(Args).IsFound];
        foreach (string UnitId in new[] { null, "", "  ", Unit, "unknown", " " + Unit })
        {
            Args.UnitOfMeasureId = UnitId;
            Found.Add(Resolver.Resolve(Args).IsFound);
        }
        Assert.Equal(new[] { true, true, true, true, true, false, false }, Found);
    }
    /// <summary>
    /// Checks numeric comparison below, at and above the same invoice total.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FiltersInvoiceMinimum(bool Sales)
    {
        DataModule Invoice = Sales
            ? OpenPostedInvoice(OpenPostedDelivery())
            : OpenPostedPurchaseInvoice(OpenPostedPurchaseDelivery());
        fStore.ExecSql("update Trade set TotalAmount = 5780.88 where Id = :Id", new SqlParams().Add("Id", Invoice.Id));
        SelectViewDef View = DataRegistry.SelectViews.Get(Sales ? "SalesByCustomer" : "PurchasesBySupplier");
        List<int> Counts = [];
        foreach (string Minimum in new[] { "5780.8799", "5780.8800", "5780.8801" })
        {
            using (DataTable tbl = View.Create().Execute(new Dictionary<string, string> { ["TotalAmount"] = Minimum }))
            {
                Counts.Add(tbl.Rows.Count);
            }
        }
        Assert.Equal(new[] { 1, 1, 0 }, Counts);
    }
    /// <summary>
    /// Checks the raw amounts before converting dashboard values to decimal for display.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SumsFractionalInvoices(bool Sales)
    {
        DataModule Delivery = Sales ? OpenPostedDelivery() : OpenPostedPurchaseDelivery();
        DataModule Invoice = Sales
            ? OpenPostedInvoice((SalesDeliveryNoteDataModule)Delivery)
            : OpenPostedPurchaseInvoice((PurchaseDeliveryNoteDataModule)Delivery);
        // Reuse the delivery header as a second posted invoice for this read-only report.
        fStore.ExecSql(@"
            update Trade set DocumentTypeId = :TypeId,
                NetAmount = case when Id = :InvoiceId then 0.07 else 0.14 end,
                TaxAmount = case when Id = :InvoiceId then 0.03 else 0.06 end,
                TotalAmount = case when Id = :InvoiceId then 0.1 else 0.2 end
            where Id in (:InvoiceId, :DeliveryId)", new SqlParams()
            .Add("TypeId", Invoice.CurrentRow["DocumentTypeId"]).Add("InvoiceId", Invoice.Id).Add("DeliveryId", Delivery.Id));
        SelectViewDef View = DataRegistry.SelectViews.Get(Sales ? "SalesByCustomer" : "PurchasesBySupplier");
        List<double> Amounts = [];
        using (DataTable tbl = View.Create().Execute())
        {
            DataRow Row = Assert.Single(tbl.Rows.Cast<DataRow>());
            Assert.Equal(2, Convert.ToInt32(Row["DocumentCount"]));
            Amounts.Add(Convert.ToDouble(Row["NetAmount"]));
            Amounts.Add(Convert.ToDouble(Row["TaxAmount"]));
            Amounts.Add(Convert.ToDouble(Row["TotalAmount"]));
        }
        IReadOnlyList<DataTable> Tables = new AppDashboard().Load();
        try
        {
            foreach (string Name in new[] { "InvoiceTotals", Sales ? "TopCustomers" : "TopSuppliers" })
            {
                DataTable tbl = Tables.Single(Item => Item.TableName == Name);
                Amounts.Add(Convert.ToDouble(Assert.Single(tbl.Rows.Cast<DataRow>())["TotalAmount"]));
            }
        }
        finally
        {
            foreach (DataTable tbl in Tables)
            {
                tbl.Dispose();
            }
        }
        Assert.Equal(new[] { 0.21, 0.09, 0.3, 0.3, 0.3 }, Amounts);
    }

    /// <summary>
    /// Keeps warehouse and receivables sums at the monetary scale in the dashboard.
    /// </summary>
    [Fact]
    public void SumsFractionalDashboardBalances()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        fStore.ExecSql(@"
            update StockBalance set TotalCostAmount = case
                when Id in (select min(Id) from StockBalance group by WarehouseId) then 0.1
                when Id in (select max(Id) from StockBalance group by WarehouseId) then 0.2
                else 0 end");
        fStore.ExecSql($@"
            insert into FinanceBalance (Id, TradeTypeId, CurrencyId, PersonId, Balance)
            select P.Id, {(int)TradeType.Sales}, C.Id, P.Id,
                case when P.Id = (select min(Id) from Person) then 0.1 else 0.2 end
            from Person P cross join Currency C
            where C.Code = 'EUR' and P.Id in ((select min(Id) from Person), (select max(Id) from Person))");

        IReadOnlyList<DataTable> Tables = new AppDashboard().Load();
        try
        {
            DataTable tblStock = Tables.Single(Item => Item.TableName == "StockValue");
            Assert.NotEmpty(tblStock.Rows);
            foreach (DataRow Row in tblStock.Rows)
            {
                Assert.Equal(0.3, Convert.ToDouble(Row["StockValue"]));
            }
            DataTable tblFinance = Tables.Single(Item => Item.TableName == "FinanceBalances");
            Assert.Equal(0.3, Convert.ToDouble(Assert.Single(tblFinance.Rows.Cast<DataRow>())["Balance"]));
            DataTable tblMetrics = Tables.Single(Item => Item.TableName == "Metrics");
            Assert.Equal(0.3m, Assert.Single(tblMetrics.Select("Metric = 'Receivables'")).Field<decimal>("Amount"));
        }
        finally
        {
            foreach (DataTable tbl in Tables)
            {
                tbl.Dispose();
            }
        }
    }

    /// <summary>
    /// Checks the four views and dashboard, including empty aggregate result packets.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ReadsDashboardAndStandaloneViews(bool Sales)
    {
        DataModule Invoice = Sales
            ? OpenPostedInvoice(OpenPostedDelivery())
            : OpenPostedPurchaseInvoice(OpenPostedPurchaseDelivery());
        string Family = Sales ? "Sales" : "Purchases";
        DateTime Date = Convert.ToDateTime(Invoice.CurrentRow["TradeDate"]);
        string DateText = Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        string NextDay = Date.AddDays(1).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        decimal Total = Convert.ToDecimal(Invoice.CurrentRow["TotalAmount"]);
        Assert.Equal(4, DataRegistry.SelectViews.Count);
        foreach (SelectViewDef View in DataRegistry.SelectViews)
        {
            using (DataTable tbl = View.Create().Execute())
            {
                JsonDataTable Packet = new(tbl, Select: View.Select);
                if (View.Name.StartsWith(Family, StringComparison.Ordinal))
                {
                    Assert.Equal(Total, Convert.ToDecimal(Assert.Single(tbl.Rows.Cast<DataRow>())["TotalAmount"]));
                    Assert.Single(Packet.Rows);
                }
                else
                {
                    Assert.Empty(Packet.Rows);
                }
            }
        }

        SelectViewDef ByMonth = DataRegistry.SelectViews.Get($"{Family}ByMonth");
        using (DataTable tbl = ByMonth.Create().Execute(new Dictionary<string, string>
        {
            ["FromDate"] = DateText,
            ["ToDate"] = DateText,
        }))
        {
            Assert.Equal(DateText[..7], Assert.Single(tbl.Rows.Cast<DataRow>())["YearMonth"]);
        }

        using (DataTable tbl = ByMonth.Create().Execute(new Dictionary<string, string> { ["FromDate"] = NextDay }))
        {
            Assert.Empty(tbl.Rows);
        }

        using (DataTable tbl = ByMonth.Create().ExecuteFiltered(new JsonSelectFilters
        {
            new() { SelectName = ByMonth.Select.Name, Name = "FromDate", ConditionOp = "Between", Value = DateText, Value2 = DateText },
            new() { SelectName = ByMonth.Select.Name, Name = "CurrencyCode", ConditionOp = "StartsWith", Value = "INVALID" },
        }))
        {
            Assert.Empty(tbl.Rows);
        }
        using (DataTable tbl = ByMonth.Create().ExecuteFiltered(new JsonSelectFilters
        {
            new() { SelectName = ByMonth.Select.Name, Name = "FromDate", ConditionOp = "Between", BoolOp = "Or", Value = DateText, Value2 = DateText },
            new() { SelectName = ByMonth.Select.Name, Name = "CurrencyCode", ConditionOp = "StartsWith", Value = "INVALID" },
        }))
        {
            Assert.Single(tbl.Rows.Cast<DataRow>());
        }

        IReadOnlyList<DataTable> Tables = new AppDashboard().Load();
        try
        {
            Assert.Equal(new[] { "InvoiceTotals", "StockValue", "FinanceBalances", "TopCustomers", "TopSuppliers", "StockSnapshot", "Metrics" },
                Tables.Select(Table => Table.TableName));
            Assert.Single(Tables[Sales ? 3 : 4].Rows.Cast<DataRow>());
            Assert.NotEmpty(Tables[5].Rows);
            Assert.Equal(6, Tables[6].Rows.Cast<DataRow>().Select(Row => Row.Field<string>("Metric")).Distinct().Count());
            Assert.Equal(Total, Convert.ToDecimal(Assert.Single(Tables[0].Rows.Cast<DataRow>())["TotalAmount"]));
            foreach (DataTable tbl in Tables)
            {
                Assert.NotEmpty(new JsonDataTable(tbl).Columns);
            }
        }
        finally
        {
            foreach (DataTable tbl in Tables)
            {
                tbl.Dispose();
            }
        }
    }

    /// <summary>
    /// Rejects restricted views before constructing them and honors the role hierarchy.
    /// </summary>
    [Fact]
    public void ChecksSelectViewSecurityAtCreation()
    {
        SelectViewDef View = new()
        {
            Name = "Restricted",
            SecurityLevel = UserLevel.Admin,
            Select = new SelectDef { Name = "Restricted", SqlText = "select 1" },
        };
        Assert.Throws<UnauthorizedAccessException>(() => View.Create());
        Assert.Throws<UnauthorizedAccessException>(() => View.Create(new UserContext(new AppUser { UserLevel = UserLevel.User })));

        UserContext Admin = new(new AppUser { UserLevel = UserLevel.Admin });
        UserContext God = new(new AppUser { UserLevel = UserLevel.God });
        Assert.Same(View, View.Create(Admin).Definition);
        Assert.Same(View, View.Create(God).Definition);
    }

    /// <summary>
    /// Saves the startup preference for the active user through Application Settings.
    /// </summary>
    [Fact]
    public void SavesDashboardStartupPreference()
    {
        UserContext Context = new(CreateFirstUser());
        ConfigDialogPacket Before = Json.Deserialize<ConfigDialogPacket>(AppSettings.LoadJson(Context));
        ConfigDialogEntry Entry = Assert.Single(Before.Scopes[ConfigScope.User],
            Item => Item.Definition.Name == AppSettings.OpenDashboardOnStartup);
        Assert.Equal("false", Entry.Value);

        ConfigDialogChanges Changes = new(ConfigScope.User,
            new Dictionary<string, string> { [AppSettings.OpenDashboardOnStartup] = "true" });
        AppSettings.SaveJson(Json.Serialize(Changes), Context);
        Assert.Equal("true", Config.GetValue(AppSettings.OpenDashboardOnStartup, Context));
    }

    // ● constructors
    /// <summary>
    /// Registers the application descriptors once for this test class.
    /// </summary>
    static MiniErpTests()
    {
        TypeStore.RegisterLoadedAssemblies();
        Registry.RegisterDescriptors();
        AppSettings.RegisterDesktopPreferences();
        RemOp.Initialize();
        MiniErpRemoteOps.Initialize();
        RemoteOperations.Register(typeof(MiniErp.WebApi.GetDesktopRegistryOperation));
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
    /// Firebird requires a commit between adding and populating commercial unit columns.
    /// </summary>
    [Fact]
    public void FirebirdCommitsCommercialUnitColumnsBeforeUpdatingProducts()
    {
        Schema Schema = new();
        new SchemaVersion2(SqlProviders.Firebird).Register(Schema);
        SchemaVersion Version = Schema.Find(2);
        foreach (string Field in new[] { "SalesUnitOfMeasureId", "PurchaseUnitOfMeasureId" })
        {
            Assert.Contains(Version.Statements, Sql => Sql.Contains(Field, StringComparison.OrdinalIgnoreCase)
                && Sql.Contains(" ADD ", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(Version.StatementsAfter, Sql => Sql.Contains(Field, StringComparison.OrdinalIgnoreCase)
                && Sql.TrimStart().StartsWith("update Product", StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    /// Upgrades a version 1 database and migrates its commercial unit defaults.
    /// </summary>
    [Fact]
    public void UpgradesVersionOneWithoutReplacingExistingData()
    {
        Schema Schema = Schemas.FindOrAdd(Registry.SchemaDomain, fConnection.Name);
        new SchemaVersion1().Register(Schema);
        Schema.Execute();
        Assert.False(fStore.TableExists("Trade"));

        fStore.ExecSql("insert into Country (Id, Code, Iso2, Name) values ('test-country', 'GR', 'GR', 'Greece')");
        fStore.ExecSql("insert into UnitOfMeasure (Id, Code, Name) values ('base', 'BASE', 'Base')");
        fStore.ExecSql("insert into UnitOfMeasure (Id, Code, Name) values ('case', 'CASE', 'Case')");
        fStore.ExecSql(@"
insert into Product (Id, Code, Name, ProductTypeId, PrimaryUnitOfMeasureId)
values ('product', 'PRODUCT', 'Product', 1, 'base')");
        fStore.ExecSql(@"
insert into ProductUnitOfMeasure (Id, ProductId, UnitId, Ratio, IsSalesDefault, IsPurchaseDefault)
values ('base-link', 'product', 'base', 1, 1, 0), ('case-link', 'product', 'case', 12, 0, 1)");
        Registry.RegisterSchemas(fConnection.Name).Execute();
        Schema.Execute();

        Assert.Equal("Greece", fStore.SelectResult("select Name from Country where Code = 'GR'"));
        Assert.Equal("base", fStore.SelectResult("select SalesUnitOfMeasureId from Product where Id = 'product'"));
        Assert.Equal("case", fStore.SelectResult("select PurchaseUnitOfMeasureId from Product where Id = 'product'"));
        Assert.Equal(0, Convert.ToInt32(fStore.SelectResult(@"
select count(*) from pragma_table_info('ProductUnitOfMeasure')
where name in ('IsSalesDefault', 'IsPurchaseDefault')")));
        Assert.True(fStore.TableExists("TradeLine"));
        Assert.Equal(1, Convert.ToInt32(fStore.SelectResult("select count(*) from DocumentType where ModuleName = 'SalesOrder'")));
        Assert.Null(Schema.Find(3));
        Assert.True(fStore.TableExists("AppUserSession"));
        Assert.True(fStore.TableExists("DataProtectionKey"));
    }

    /// <summary>
    /// Keeps tokens scoped to their application even with a shared provider and database.
    /// </summary>
    [Fact]
    public void SessionTokensAreSpecificToTheApplication()
    {
        AppUser User = CreateFirstUser();
        EphemeralDataProtectionProvider Protection = new();
        ApiSessions Erp = new(fConnection, Protection, "MiniErp");
        ApiSessions Crm = new(fConnection, Protection, "MiniCrm");
        TokenResponse Tokens = Erp.CreateSession(User);

        Assert.Null(Crm.Authenticate(Tokens.AccessToken, out _));
        Assert.Null(Crm.Refresh(Tokens.RefreshToken));
        Assert.NotNull(Erp.Authenticate(Tokens.AccessToken, out _));
        Assert.NotNull(Erp.Refresh(Tokens.RefreshToken));
    }

    /// <summary>
    /// A legacy combined level cannot authorize an existing session or refresh its tokens.
    /// </summary>
    [Fact]
    public void SessionRejectsCombinedLevel()
    {
        AppUser User = CreateFirstUser();
        ApiSessions Sessions = new(fConnection, new EphemeralDataProtectionProvider(), "MiniErp");
        TokenResponse Tokens = Sessions.CreateSession(User);
        Assert.NotNull(Sessions.Authenticate(Tokens.AccessToken, out _));
        fStore.ExecSql("update SYS_APP_USER set UserLevelId = 4100");
        Assert.Null(Sessions.Authenticate(Tokens.AccessToken, out _));
        Assert.Null(Sessions.Refresh(Tokens.RefreshToken));
    }

    /// <summary>
    /// A rejected session insert rolls back LastLoginAt. A later reset revokes a committed login.
    /// </summary>
    [Fact]
    public void PasswordLoginCommitsWithSessionAndResetRevokesIt()
    {
        UserContext Admin = new(CreateFirstUser());
        AppUserAccounts Accounts = new(fConnection);
        ApiSessions Sessions = new(fConnection, new EphemeralDataProtectionProvider(), "MiniErp");
        const string Password = "Staff test password";
        Accounts.CreateUser(Admin, "staff", "Staff", Password);
        fStore.ExecSql(@"
create trigger RejectSession before insert on AppUserSession
begin
    select raise(ignore);
end");
        Assert.Null(Sessions.Login(Accounts, "staff", "wrong", null));
        Assert.Throws<InvalidOperationException>(() => Sessions.Login(Accounts, "staff", Password, null));
        Assert.Equal(0, Convert.ToInt32(fStore.SelectResult(@"
select count(*) from SYS_APP_USER
where UserName = 'staff' and LastLoginAt is not null")));
        fStore.ExecSql("drop trigger RejectSession");

        TokenResponse Tokens = Sessions.Login(Accounts, "staff", Password, null);
        Assert.NotNull(Sessions.Authenticate(Tokens.AccessToken, out UserContext Staff));
        WebApi.WebApiUserSessions Manager = new(fConnection);
        Accounts.ResetPassword(Admin, Staff.CurrentUser.Id, "Replacement password", Manager.RevokeForUser);
        Assert.Null(Sessions.Authenticate(Tokens.AccessToken, out _));
        Assert.Null(Sessions.Refresh(Tokens.RefreshToken));
        Assert.Null(Sessions.Login(Accounts, "staff", Password, null));
        Assert.NotNull(Sessions.Login(Accounts, "staff", "Replacement password", null));
    }
    /// <summary>
    /// Keeps independent session cultures through profile changes and refresh while rechecking access.
    /// </summary>
    [Fact]
    public void SessionCulturesSurviveProfileChangesAndTokenRefresh()
    {
        AppUser User = CreateFirstUser();
        AppUserAccounts Accounts = new(fConnection);
        const string Password = "MiniErp test password";
        ApiSessions Sessions = new(fConnection, new EphemeralDataProtectionProvider(), "MiniErp");
        TokenResponse English = Sessions.Login(Accounts, User.UserName, Password, null);
        TokenResponse Greek = Sessions.Login(Accounts, User.UserName, Password, "el-GR");
        Assert.NotNull(Sessions.Authenticate(English.AccessToken, out UserContext First));
        Assert.NotNull(Sessions.Authenticate(Greek.AccessToken, out UserContext Second));
        Assert.Equal("en-US", First.CurrentUser.CultureCode);
        Assert.Equal("el-GR", Second.CurrentUser.CultureCode);
        Assert.NotEqual(First.SessionId, Second.SessionId);

        fStore.ExecSql("update SYS_APP_USER set CultureCode = 'fr-FR', FullName = 'Updated', IsActive = -1");
        Assert.NotNull(Sessions.Authenticate(English.AccessToken, out First));
        Assert.Equal("Updated", First.CurrentUser.FullName);
        Assert.Equal("en-US", First.CurrentUser.CultureCode);
        English = Sessions.Refresh(English.RefreshToken);
        Greek = Sessions.Refresh(Greek.RefreshToken);
        Assert.NotNull(Sessions.Authenticate(English.AccessToken, out First));
        Assert.NotNull(Sessions.Authenticate(Greek.AccessToken, out Second));
        Assert.Equal("en-US", First.CurrentUser.CultureCode);
        Assert.Equal("el-GR", Second.CurrentUser.CultureCode);
        Assert.Equal("fr-FR", Accounts.Authenticate(User.UserName, Password).CultureCode);

        fStore.ExecSql("update SYS_APP_USER set IsActive = 0");
        Assert.Null(Sessions.Authenticate(English.AccessToken, out _));
        Assert.Null(Sessions.Refresh(Greek.RefreshToken));
    }

    /// <summary>
    /// Verifies that version two includes session storage and repeated registration preserves data.
    /// </summary>
    [Fact]
    public void IncludesSessionTablesInTheStandardSchema()
    {
        DataModule Order = OpenSampleOrder();
        object OrderId = Order.Id;
        Assert.True(fStore.TableExists("AppUserSession"));
        Assert.True(fStore.TableExists("DataProtectionKey"));
        Assert.Equal(3, Convert.ToInt32(fStore.SelectResult(@"
select count(*) from sqlite_master
where type = 'index' and tbl_name = 'AppUserSession'
    and name in ('IX_AppUserSession_AppUserId', 'IX_AppUserSession_ExpiresAt', 'IX_AppUserSession_RevokedAt')")));

        Schema Schema = Registry.RegisterSchemas(fConnection.Name);
        Assert.Null(Schema.Find(3));
        Schema.Execute();
        Schema.Execute();

        Assert.True(fStore.TableExists("AppUserSession"));
        Assert.True(fStore.TableExists("DataProtectionKey"));
        Assert.True(Order.Edit(OrderId));
        Assert.Equal("DRAFT-SO-SAMPLE-001", Order.CurrentRow["Code"]);
    }
    /// <summary>
    /// Applies separate commercial unit defaults and preserves a manually supplied unit.
    /// </summary>
    [Fact]
    public void DefaultsSalesAndPurchaseUnitsIndependently()
    {
        DataModule Sample = OpenSampleOrder();
        object ProductId = fStore.SelectResult("select Id from Product where Name = 'Coffee Machine'");
        SqlParams Product = new SqlParams().Add("Id", ProductId);
        object BaseUnit = fStore.SelectResult("select PrimaryUnitOfMeasureId from Product where Id = :Id", null, Product);
        object CaseUnit = fStore.SelectResult("select UnitId from ProductUnitOfMeasure where ProductId = :Id and Ratio = 12", null, Product);
        ProductDataModule Item = Assert.IsType<ProductDataModule>(DataRegistry.CreateModule("Product", Sample.UserContext));
        Assert.True(Item.Edit(ProductId));
        Item.CurrentRow["SalesUnitOfMeasureId"] = BaseUnit;
        Item.CurrentRow["PurchaseUnitOfMeasureId"] = CaseUnit;
        Item.Commit(true);

        DataModule Sales = DataRegistry.CreateModule("SalesOrder", Sample.UserContext);
        Sales.Insert();
        MemTable tblSales = Sales.GetTable("TradeLine");
        DataRow Sale = tblSales.NewRow();
        tblSales.Rows.Add(Sale);
        Sale["ProductId"] = ProductId;
        Assert.Equal(BaseUnit, Sale["UnitOfMeasureId"]);
        Assert.Equal(1m, Sale.Field<decimal>("UnitRatio"));

        DataModule Purchase = DataRegistry.CreateModule("PurchaseOrder", Sample.UserContext);
        Purchase.Insert();
        fStore.ExecSql("update ProductSupplier set LastCost = 2 where ProductId = :Id", Product);
        MemTable tblPurchases = Purchase.GetTable("TradeLine");
        DataRow Defaulted = tblPurchases.NewRow();
        Defaulted["ProductId"] = ProductId;
        tblPurchases.Rows.Add(Defaulted);
        Assert.Equal(CaseUnit, Defaulted["UnitOfMeasureId"]);
        Assert.Equal(12m, Defaulted.Field<decimal>("UnitRatio"));
        Assert.Equal(24m, Defaulted.Field<decimal>("UnitPrice"));
        Defaulted["UnitOfMeasureId"] = BaseUnit;
        Assert.Equal(2m, Defaulted.Field<decimal>("UnitPrice"));
        Assert.Equal(1m, Defaulted.Field<decimal>("UnitRatio"));
        Assert.Equal("Piece", Defaulted["UnitOfMeasureName"]);
        Defaulted["UnitPrice"] = 3m;
        Defaulted["UnitOfMeasureId"] = CaseUnit;
        Assert.Equal(3m, Defaulted.Field<decimal>("UnitPrice"));
        Assert.Equal(12m, Defaulted.Field<decimal>("UnitRatio"));
        Assert.Equal("Box", Defaulted["UnitOfMeasureName"]);

        DataRow Explicit = tblPurchases.NewRow();
        Explicit["ProductId"] = ProductId;
        Explicit["UnitOfMeasureId"] = BaseUnit;
        tblPurchases.Rows.Add(Explicit);
        Assert.Equal(BaseUnit, Explicit["UnitOfMeasureId"]);
        Assert.Equal(2m, Explicit.Field<decimal>("UnitPrice"));
        Assert.Equal(1m, Explicit.Field<decimal>("UnitRatio"));
        Assert.Equal("Piece", Explicit["UnitOfMeasureName"]);

        Item.CurrentRow["PurchaseUnitOfMeasureId"] = "unrelated-unit";
        Assert.Throws<InvalidOperationException>(() => Item.Commit(true));

        fStore.ExecSql("update ProductUnitOfMeasure set IsActive = 0 where ProductId = :Id and Ratio = 12", Product);
        DataRow Fallback = tblPurchases.NewRow();
        Fallback["ProductId"] = ProductId;
        tblPurchases.Rows.Add(Fallback);
        Assert.Equal(BaseUnit, Fallback["UnitOfMeasureId"]);
    }
    /// <summary>
    /// Switches from pieces to a box and then to a product for which that box is invalid.
    /// </summary>
    [Theory]
    [InlineData("SalesOrder", "local")]
    [InlineData("PurchaseOrder", "local")]
    [InlineData("SalesOrder", "calculate")]
    [InlineData("PurchaseOrder", "calculate")]
    [InlineData("SalesOrder", "commit")]
    [InlineData("PurchaseOrder", "commit")]
    public void ReplacesCommercialUnitOnProductChange(string ModuleName, string Path)
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        UserContext Context = new(User);
        bool Sale = ModuleName == "SalesOrder";
        object Machine = fStore.SelectResult("select Id from Product where Name = 'Coffee Machine'");
        object Beans = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        object Box = GetCaseUnit(Machine);
        object Kilogram = fStore.SelectResult("select PrimaryUnitOfMeasureId from Product where Id = :Id", null,
            new SqlParams().Add("Id", Beans));
        fStore.ExecSql(@"
update Product
set SalesUnitOfMeasureId = :Unit, PurchaseUnitOfMeasureId = :Unit
where Id = :Product", new SqlParams().Add("Unit", Box).Add("Product", Machine));
        fStore.ExecSql("update ProductSupplier set LastCost = 2 where ProductId = :Id", new SqlParams().Add("Id", Machine));
        fStore.ExecSql(@"
insert into PriceList (Id, ProductId, PriceListTypeId, UnitOfMeasureId, MinQuantity, UnitPrice, IsActive)
select 'case-price', :Product, Id, :Unit, 1, 124, 1 from PriceListType where Code = 'RETAIL'",
            new SqlParams().Add("Product", Machine).Add("Unit", Box));

        TradeDataModule Order = (TradeDataModule)DataRegistry.CreateModule(ModuleName, Context);
        Order.Insert();
        Order.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = :Code", null,
            new SqlParams().Add("Code", Sale ? "CUST-ACME" : "SUP-HELIOS"));
        if (Sale)
        {
            Order.CurrentRow["PriceListTypeId"] = fStore.SelectResult("select Id from PriceListType where Code = 'RETAIL'");
        }
        MemTable tblLines = Order.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Laptop Computer 14'");
        Line["Quantity"] = 2m;
        tblLines.Rows.Add(Line);
        Line["UnitPrice"] = 777m;
        Order.Commit(true);

        foreach (object Product in new[] { Machine, Beans })
        {
            bool IsMachine = Equals(Product, Machine);
            object Unit = IsMachine ? Box : Kilogram;
            decimal Ratio = IsMachine ? 12m : 1m;
            decimal Price = IsMachine ? (Sale ? 100m : 24m) : (Sale ? 16.3717m : 11.2m);
            Line = Assert.Single(Order.GetTable("TradeLine").Rows.Cast<DataRow>());
            if (Path == "local")
            {
                Line["ProductId"] = Product;
                Assert.Equal(Unit, Line["UnitOfMeasureId"]);
                Assert.Equal(Ratio, Line["UnitRatio"]);
                Assert.Equal(Price, Line["UnitPrice"]);
                Order.Commit(true);
            }
            else
            {
                JsonDataModule Draft = Order.JsonInitialize();
                JsonDataTable Lines = Draft.Tables.Single(Table => Table.Name == "TradeLine");
                JsonDataRow Changed = Assert.Single(Lines.Rows);
                Changed.Data[Lines.Columns.FindIndex(Column => Column.Name == "ProductId")] = Product;
                Changed.State = (int)DataRowState.Modified;
                if (Path == "calculate")
                {
                    TradeDataModule Preview = (TradeDataModule)DataRegistry.CreateModule(ModuleName, Context);
                    Draft = Preview.JsonCalculate(Draft, "TradeLine", "ProductId", Line.Field<string>("Id"));
                    DataRow Calculated = Assert.Single(Preview.GetTable("TradeLine").Rows.Cast<DataRow>());
                    Assert.Equal(Unit, Calculated["UnitOfMeasureId"]);
                    Assert.Equal(Ratio, Calculated["UnitRatio"]);
                    Assert.Equal(Price, Calculated["UnitPrice"]);
                }
                Order = (TradeDataModule)DataRegistry.CreateModule(ModuleName, Context);
                Order.JsonCommit(Json.Deserialize<JsonDataModule>(Json.Serialize(Draft)));
            }

            DataRow Saved = fStore.SelectResults("select * from TradeLine where TradeId = :Id", new SqlParams().Add("Id", Order.Id));
            Assert.Equal(Product, Saved["ProductId"]);
            Assert.Equal(Unit, Saved["UnitOfMeasureId"]);
            Assert.Equal(IsMachine ? "Box" : "Kilogram", Saved["UnitOfMeasureName"]);
            Assert.Equal(Ratio, Convert.ToDecimal(Saved["UnitRatio"]));
            Assert.Equal(2m * Ratio, Convert.ToDecimal(Saved["PrimaryUnitQuantity"]));
            Assert.Equal(Price, Convert.ToDecimal(Saved["UnitPrice"]));
        }
    }

    /// <summary>
    /// Verifies the operation names used by both hosts and repeated initialization.
    /// </summary>
    [Theory]
    [InlineData("Document.Calculate", typeof(DocumentCalculateOperation))]
    [InlineData("Document.Post", typeof(DocumentPostOperation))]
    [InlineData("Document.Transform", typeof(DocumentTransformOperation))]
    [InlineData("SelectView.Execute", typeof(ReadModelOperation))]
    [InlineData("Dashboard.Load", typeof(ReadModelOperation))]
    public void RegistersSharedOperationsOnce(string Name, Type Handler)
    {
        MiniErpRemoteOps.Initialize();
        Assert.Same(Handler, RemoteOperations.Get(Name));
        Assert.Same(typeof(MiniErpRemoteOps).Assembly, Handler.Assembly);
    }

    /// <summary>
    /// Checks the exported desktop commands and toolbar order for each access level.
    /// </summary>
    [Theory]
    [InlineData(UserLevel.User)]
    [InlineData(UserLevel.Admin)]
    public void DesktopRegistryExportsAuthorizedCommandsInOrder(UserLevel Level)
    {
        AppUser User = new() { Id = Guid.NewGuid().ToString(), IsActive = true, UserLevel = Level };
        RemoteRequest Request = new()
        {
            Id = Guid.NewGuid().ToString(),
            OperationName = "App.GetDesktopRegistry",
            ClientType = RemoteClientType.Desktop,
        };
        RemoteResponse Response = RemoteOperations.Execute(Request, new UserContext(User));
        Assert.True(Response.IsSuccess, Response.ErrorText);
        string[] Names = Response.ToJsonObject()["Commands"].AsArray()
            .Select(Item => Item["Name"].GetValue<string>()).ToArray();
        string[] AdminOnly = ["LogSql", "StringResources", "ConnectionInfo"];
        string[] Expected = MiniErpCommands.Create(Desktop: true)
            .Select(Definition => Definition.Name)
            .Where(Name => Level == UserLevel.Admin || !AdminOnly.Contains(Name)).ToArray();
        Assert.Equal(Expected, Names);
    }

    /// <summary>
    /// Checks the direction of document references on every sales and purchase form.
    /// </summary>
    [Fact]
    public void TradeDocumentLocatorsDescribeTheRelatedDocument()
    {
        ModuleDef[] Documents = DataRegistry.Modules.Where(Item => Item.Table.Name == "Trade").ToArray();
        Assert.Equal(12, Documents.Length);
        foreach (ModuleDef Document in Documents)
        {
            Assert.Equal("Source Document", Document.Table.Fields.Get("SourceId").TitleKey);
            Assert.Equal("Cancels Document", Document.Table.Fields.Get("CancelsTradeId").TitleKey);
            Assert.Equal("Cancelled By Document", Document.Table.Fields.Get("CancelledByTradeId").TitleKey);
        }
    }

    /// <summary>
    /// Checks the common item layout and read-only status across sales and purchase documents.
    /// </summary>
    [Fact]
    public void CommercialDocumentsExposeTheTinyErpItemGroups()
    {
        foreach (string Family in new[] { "Sales", "Purchase" })
        {
            foreach (string Document in new[] { "Order", "DeliveryNote", "Invoice", "Return", "CreditNote", "Cancellation" })
            {
                TableDef Table = DataRegistry.Modules.Get(Family + Document).Table;
                Assert.Equal(new[] { "Totals", "Billing", "Shipping", "Organization", "Relations", "Audit", "Notes" },
                    Table.FieldGroups);
                FieldDef Status = Table.Fields.Get("TradeStatusId");
                Assert.Equal(nameof(TradeStatus), Status.LookupSource);
                Assert.True(Status.Flags.HasFlag(FieldFlags.ReadOnlyUI));
                Assert.False(Status.Flags.HasFlag(FieldFlags.Hidden));
            }
        }
    }

    /// <summary>
    /// Checks the projected text against the referenced IDs and exercises the registered list filter.
    /// </summary>
    void CheckListReference(UserContext Context, string ModuleName, string Alias, string Target, string Field = "Code")
    {
        DataModule Module = DataRegistry.CreateModule(ModuleName, Context);
        SelectDef List = Module.ModuleDef.SelectList[0];
        string Column = $"{Alias}__{Field}";
        string IdField = $"{Alias}Id";
        Assert.Equal(DataColumnType.Text, List.ColumnTypes[IdField]);
        Assert.Equal(DataColumnType.Text, List.ColumnTypes[Column]);
        SqlFilterDef Filter = Module.GetListFilterDefinitions(List).Get(Column);
        Assert.Equal(Column, Filter.FieldName);
        Assert.Equal(DataFieldType.String, Filter.FilterDataType);

        string Sql = Field == "DisplayName"
            ? @"select S.Id, S.SupplierCode, P.Name from ProductSupplier S
                join Product P on P.Id = S.ProductId"
            : $"select Id, {Field} from {Target}";
        using (DataTable tblLabels = fStore.Select(Sql))
        {
            Dictionary<string, string> Labels = tblLabels.Rows.Cast<DataRow>().ToDictionary(
                Row => Row.Field<string>("Id"),
                Row => Field == "DisplayName" ? Row.Field<string>("SupplierCode") ?? Row.Field<string>("Name") : Row.Field<string>(Field));
            Module.ListSelect(List);
            foreach (DataRow Row in Module.ListTable.Rows)
            {
                string Id = Row.Field<string>(IdField);
                Assert.Equal(Id == null ? "" : Labels[Id], Convert.ToString(Row[Column]));
            }
        }

        string Value = Module.ListTable.Rows.Cast<DataRow>().Select(Row => Row.Field<string>(Column))
            .First(Text => !string.IsNullOrEmpty(Text));
        string[] Expected = Module.ListTable.Rows.Cast<DataRow>().Where(Row => Equals(Row[Column], Value))
            .Select(Row => Row.Field<string>("Id")).Order().ToArray();
        if (ModuleName == "FinanceMovement")
        {
            // The partner and bank movements share a document code but have distinct IDs.
            Assert.Equal(2, Expected.Length);
        }
        SqlFilterDefs Filters = new();
        SqlFilterDef Active = Filters.Add(Filter.Name, Filter.FieldName, Filter.FilterDataType, Filter.BoolOp, Filter.ConditionOp);
        Active.Value = Value;
        Assert.Equal(Expected.Length, Module.ListSelect(List, Filters));
        Assert.Equal(Expected, Module.ListTable.Rows.Cast<DataRow>().Select(Row => Row.Field<string>("Id")).Order().ToArray());
        Active.Value = "no-matching-reference";
        Assert.Equal(0, Module.ListSelect(List, Filters));
    }

    /// <summary>
    /// Keeps root rows and filters children by both parent code and parent name.
    /// </summary>
    [Theory]
    [InlineData("Category", "Parent")]
    [InlineData("TaxJurisdiction", "Parent")]
    [InlineData("CostCenter", "ParentCostCenter")]
    [InlineData("Account", "ParentAccount")]
    [InlineData("DocumentType", "CancellationTarget")]
    public void ListsReferenceLabels(string Name, string Alias)
    {
        UserContext Context = OpenSampleOrder().UserContext;
        DataModule Module = DataRegistry.CreateModule(Name, Context);
        Assert.Equal(fStore.IntegerResult($"select count(*) from {Name}", 0), Module.ListSelect(Module.ModuleDef.SelectList[0]));
        Assert.Contains(Module.ListTable.Rows.Cast<DataRow>(), Row => Row.IsNull($"{Alias}Id"));
        CheckListReference(Context, Name, Alias, Name);
        CheckListReference(Context, Name, Alias, Name, "Name");
    }

    /// <summary>
    /// Checks that a project can change its cost center and then clear the optional reference.
    /// </summary>
    [Fact]
    public void ProjectAllowsChangingAndClearingCostCenter()
    {
        DataModule Project = DataRegistry.CreateModule("Project", OpenSampleOrder().UserContext);
        FieldDef Field = Project.ModuleDef.Table.Fields.Get("CostCenterId");
        Assert.Equal("CostCenter", Field.LookupSource);
        Assert.True(Field.IsNullable);

        object ProjectId = fStore.SelectResult("select Id from Project where CostCenterId is not null limit 1");
        Assert.True(Project.Edit(ProjectId));
        object OtherId = fStore.SelectResult("select Id from CostCenter where Id <> :Id limit 1", null,
            new SqlParams().Add("Id", Project.CurrentRow["CostCenterId"]));
        Assert.IsType<string>(OtherId);
        Project.CurrentRow["CostCenterId"] = OtherId;
        Project.Commit(true);
        Assert.True(Project.Edit(ProjectId));
        Assert.Equal(OtherId, Project.CurrentRow["CostCenterId"]);

        Project.CurrentRow["CostCenterId"] = DBNull.Value;
        Project.Commit(true);
        Assert.True(Project.Edit(ProjectId));
        Assert.True(Project.CurrentRow.IsNull("CostCenterId"));
    }

    /// <summary>
    /// Retains assets without a supplier and searches the product name when the supplier code is null.
    /// </summary>
    [Fact]
    public void ListsAssetSupplierLabels()
    {
        UserContext Context = OpenSampleOrder().UserContext;
        DataModule Assets = DataRegistry.CreateModule("Asset", Context);
        Assert.Equal(2, Assets.ListSelect(Assets.ModuleDef.SelectList[0]));
        Assert.Contains(Assets.ListTable.Rows.Cast<DataRow>(), Row => Row.IsNull("SupplierId") && Row.IsNull("Supplier__DisplayName"));
        CheckListReference(Context, "Asset", "Supplier", "ProductSupplier", "DisplayName");
        fStore.ExecSql("update ProductSupplier set SupplierCode = null where Id in (select SupplierId from Asset)");
        CheckListReference(Context, "Asset", "Supplier", "ProductSupplier", "DisplayName");
    }

    /// <summary>
    /// Exercises both stock count reference directions on a pair of saved headers.
    /// </summary>
    [Fact]
    public void ListsStockCountReferences()
    {
        UserContext Context = OpenSampleOrder().UserContext;
        StockCountDataModule Count = (StockCountDataModule)DataRegistry.CreateModule("StockCount", Context);
        Count.Insert();
        AddStockCountLine(Count, "Coffee Machine", 5m);
        Count.Commit(true);
        object First = Count.Id;
        Count.Insert();
        AddStockCountLine(Count, "Coffee Machine", 6m);
        Count.Commit(true);
        fStore.ExecSql("update StockCount set CancelledDocumentId = :First where Id = :Second",
            new SqlParams().Add("First", First).Add("Second", Count.Id));
        fStore.ExecSql("update StockCount set CancellationDocumentId = :Second where Id = :First",
            new SqlParams().Add("First", First).Add("Second", Count.Id));
        CheckListReference(Context, "StockCount", "CancelledDocument", "StockCount");
        CheckListReference(Context, "StockCount", "CancellationDocument", "StockCount");
    }

    /// <summary>
    /// Retains an unrelated order and a stock balance without a last movement.
    /// </summary>
    [Fact]
    public void ListsRowsWithoutDocumentReferences()
    {
        DataModule Order = OpenSampleOrder();
        Assert.Equal(1, Order.ListSelect(Order.ModuleDef.SelectList[0]));
        foreach (string Alias in new[] { "Source", "CancelsTrade", "CancelledByTrade" })
        {
            Assert.True(Order.ListTable.Rows[0].IsNull($"{Alias}Id"));
            Assert.Equal("", Order.ListTable.Rows[0][$"{Alias}__Code"]);
        }

        fStore.ExecSql("update StockBalance set LastMovementId = null where Id = (select min(Id) from StockBalance)");
        DataModule Balances = DataRegistry.CreateModule("StockBalance", Order.UserContext);
        Assert.Equal(16, Balances.ListSelect(Balances.ModuleDef.SelectList[0]));
        DataRow Row = Assert.Single(Balances.ListTable.Rows.Cast<DataRow>(), Item => Item.IsNull("LastMovementId"));
        Assert.Equal("", Row["LastMovement__DocumentCode"]);
    }

    /// <summary>
    /// Checks the audit columns in all document lists against distinct users and the stored item IDs.
    /// </summary>
    [Theory]
    [InlineData("Trade", 12)]
    [InlineData("Payment", 4)]
    [InlineData("StockTrade", 1)]
    [InlineData("StockCount", 1)]
    public void DocumentListsShowAuditUserNames(string Table, int ModuleCount)
    {
        UserContext Context = OpenSampleOrder().UserContext;
        AppUserAccounts Accounts = new(fConnection);
        string[] Fields = Table == "StockCount"
            ? ["CreatedBy", "ModifiedBy"]
            : ["CreatedBy", "ModifiedBy", "PostedBy", "CancelledBy"];
        Dictionary<string, string> Users = new() { ["CreatedBy"] = Context.CurrentUser.UserName };
        foreach (string Field in Fields.Skip(1))
        {
            Users[Field] = $"user{Field}";
            Accounts.CreateUser(Context, Users[Field], Field, "Test user password");
        }

        ModuleDef[] Modules = DataRegistry.Modules.Where(Item => Item.Table.Name == Table).ToArray();
        Assert.Equal(ModuleCount, Modules.Length);
        // Use the sample order as the source of valid master references for each header.
        (string Columns, string Values) = Table switch
        {
            "Trade" => ("PersonId, CurrencyId, TradeDate", "T.PersonId, T.CurrencyId, T.TradeDate"),
            "Payment" => ("PersonId, CurrencyId, PaymentDate, CashAccountId",
                "T.PersonId, T.CurrencyId, T.TradeDate, (select min(Id) from CashAccount)"),
            "StockTrade" => ("WarehouseId, DocumentDate", "T.WarehouseId, T.TradeDate"),
            "StockCount" => ("WarehouseId, CountDate", "T.WarehouseId, T.TradeDate"),
            _ => throw new ArgumentOutOfRangeException(nameof(Table)),
        };
        foreach (ModuleDef Definition in Modules)
        {
            DataModule Module = Definition.Create(Context);
            SelectDef List = Definition.SelectList[0];
            string Id = Guid.NewGuid().ToString("D");
            fStore.ExecSql($@"
                insert into {Table} (Id, DocumentTypeId, Code, CreatedAt, CreatedBy, {Columns})
                select :Id, D.Id, D.Code, T.CreatedAt, T.CreatedBy, {Values}
                from Trade T cross join DocumentType D
                where T.Code = 'DRAFT-SO-SAMPLE-001' and D.ModuleName = :Module",
                new SqlParams().Add("Id", Id).Add("Module", Definition.Name));

            Module.ListSelect(List);
            DataRow Header = Assert.Single(Module.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
            Assert.Equal(Users["CreatedBy"], Header["CreatedBy"]);
            foreach (string Field in Fields.Skip(1))
            {
                Assert.True(Header.IsNull(Field));
                fStore.ExecSql($@"
                    update {Table} set {Field} = (select Id from SYS_APP_USER where UserName = :UserName)
                    where Id = :Id", new SqlParams().Add("UserName", Users[Field]).Add("Id", Id));
            }

            Assert.True(Module.Edit(Id));
            foreach (string Field in Fields)
            {
                object UserId = fStore.SelectResult("select Id from SYS_APP_USER where UserName = :UserName", null,
                    new SqlParams().Add("UserName", Users[Field]));
                Assert.Equal(UserId, Module.CurrentRow[Field]);
                Assert.Equal(DataColumnType.Text, List.ColumnTypes[Field]);
                SqlFilterDef Filter = Module.GetListFilterDefinitions(List).Get(Field);
                Assert.Equal(DataFieldType.String, Filter.FilterDataType);
                SqlFilterDefs Filters = new();
                SqlFilterDef Active = Filters.Add(Filter.Name, Filter.FieldName, Filter.FilterDataType, Filter.BoolOp, Filter.ConditionOp);
                Active.Value = Users[Field];
                Module.ListSelect(List, Filters);
                DataRow Match = Assert.Single(Module.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
                Assert.Equal(Users[Field], Match[Field]);
                Active.Value = UserId;
                Assert.Equal(0, Module.ListSelect(List, Filters));
            }
        }
    }

    /// <summary>
    /// Keeps source descriptions visible while hiding internal reference keys.
    /// </summary>
    [Theory]
    [InlineData("StockMovement")]
    [InlineData("FinanceMovement")]
    [InlineData("StockReservation")]
    [InlineData("JournalEntry")]
    [InlineData("JournalEntryLine")]
    public void SourceReferencesHideOnlyInternalKeys(string Name)
    {
        TableDef Table = Name == "JournalEntryLine"
            ? DataRegistry.Modules.Get("JournalEntry").Table.Details.Get(Name)
            : DataRegistry.Modules.Get(Name).Table;
        Assert.True(Table.Fields.Get("SourceId").IsHidden);
        Assert.False(Table.Fields.Get("SourceModule").IsHidden);
        Assert.False(Table.Fields.Get("SourceTable").IsHidden);
        if (Name == "StockReservation")
        {
            Assert.True(Table.Fields.Get("SourceLineId").IsHidden);
        }
        else if (Name != "JournalEntryLine")
        {
            Assert.False(Table.Fields.Get("DocumentCode").IsHidden);
        }
    }

    /// <summary>
    /// Checks that movement columns and filters distinguish the recorded unit from its current name.
    /// </summary>
    [Fact]
    public void StockMovementDistinguishesRecordedAndCurrentUnits()
    {
        SelectDef Select = DataRegistry.Modules.Get("StockMovement").SelectList[0];
        foreach ((string Field, string Label) in new[]
        {
            ("UnitOfMeasureName", "Recorded Unit"),
            ("UnitOfMeasure__Name", "Current Unit")
        })
        {
            Assert.Contains(Field, Select.ColumnTypes.Keys);
            Assert.Equal(Label, Select.DisplayLabels[Field]);
            Assert.Equal(Label, Assert.Single(Select.FilterDefs, Filter => Filter.FieldName == Field).Title);
        }
    }

    /// <summary>
    /// Checks the document list projections when searches find no matching rows.
    /// </summary>
    [Fact]
    public void DocumentListsLoadEmptyResultsWithTheirConfiguredColumns()
    {
        DataModule Sample = OpenSampleOrder();
        string[] Modules = [
            "SalesOrder", "SalesDeliveryNote", "SalesInvoice", "SalesCreditNote", "SalesReturn", "SalesCancellation",
            "PurchaseOrder", "PurchaseDeliveryNote", "PurchaseInvoice", "PurchaseCreditNote", "PurchaseReturn", "PurchaseCancellation",
            "CustomerReceipt", "CustomerReceiptCancellation", "SupplierPayment", "SupplierPaymentCancellation", "StockTrade", "StockCount"
        ];
        foreach (string Name in Modules)
        {
            DataModule Module = DataRegistry.CreateModule(Name, Sample.UserContext);
            SelectDef Select = Module.ModuleDef.SelectList[0];
            Module.ListSelect(Select);
            Assert.Equal(0, Module.ListSelect("select * from (" + Select.SqlText + ") Documents where 1 = 0"));
            Assert.Contains("TradeStatus", Select.ColumnTypes.Keys);
            foreach (SqlFilterDef Filter in Select.FilterDefs)
            {
                Assert.True(Module.ListTable.Columns.Contains(Filter.FieldName), $"{Name}.{Filter.FieldName}");
            }
        }
    }

    /// <summary>
    /// A failed version write must undo even the administrator and the last sample order.
    /// </summary>
    [Fact]
    public void RetriesFirstAccountAfterLateSampleFailure()
    {
        TestDatabase Database = new(fConnection, true);
        fStore.ExecSql($@"
            create trigger FailSampleVersion before insert on {DbConfig.SysDbIniTableName}
            when NEW.{DbConfig.SysDbIniEntryField} = 'MiniErp.SampleData.Version'
                and exists (select 1 from Trade where Code = 'DRAFT-SO-SAMPLE-001')
            begin
                select raise(abort, 'Sample version failure');
            end");

        DbException Error = Assert.ThrowsAny<DbException>(() => Database.CreateFirstAccount("god", "Test Administrator", "MiniErp test password"));
        Assert.Contains("Sample version failure", Error.Message);
        Assert.False(Database.GetAccounts().HasUsers());
        Assert.True(SampleData.IsPending(fConnection));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from Product", 0));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from Trade", 0));

        fStore.ExecSql("drop trigger FailSampleVersion");
        Assert.NotNull(Database.CreateFirstAccount("god", "Test Administrator", "MiniErp test password"));
        Assert.Null(Database.CreateFirstAccount("other", "Other Administrator", "MiniErp test password"));
        Assert.False(SampleData.IsPending(fConnection));
        Assert.Equal(8, fStore.IntegerResult("select count(*) from Product", 0));
        Assert.Equal(1, fStore.IntegerResult("select count(*) from Trade where Code = 'DRAFT-SO-SAMPLE-001'", 0));
    }
    /// <summary>
    /// Repeated loads see the pending version and leave commit control to the caller.
    /// </summary>
    [Fact]
    public void ReadsUncommittedSampleVersion()
    {
        Registry.RegisterSchemas(fConnection.Name).Execute();
        AppUserAccounts Accounts = new(fConnection);
        using (SqlTransactionContext Context = fStore.BeginTransactionContext())
        {
            AppUser User = Accounts.CreateFirstAdministrator(Context.Transaction, "god", "Test Administrator", "MiniErp test password");
            SampleData.Load(fConnection, Context.Transaction, User.Id);
            SampleData.Load(fConnection, Context.Transaction, User.Id);
            DbIni Ini = new(fConnection, EnsureTable: false);
            Assert.Equal(2, Ini.ReadInteger(Context.Transaction, "MiniErp.SampleData.Version", 0));
            Context.Rollback();
        }

        Assert.False(Accounts.HasUsers());
        Assert.True(SampleData.IsPending(fConnection));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from Product", 0));
    }
    /// <summary>
    /// Checks workspace translations on a fresh installation and preserves user edits on restart.
    /// </summary>
    [Fact]
    public void InstallsWorkspaceTranslationsOnce()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        SysStrResLocalizer Localizer = new(fStore);
        Dictionary<string, string> English = Localizer.GetResources("en-US");
        Dictionary<string, string> Greek = Localizer.GetResources("el-GR");
        Assert.Equal(714, fStore.IntegerResult("select count(*) from SYS_STR_RES", 0));
        Assert.Equal(357, English.Count);
        Assert.Equal("Finance Balances", English["Finance Balances"]);
        Assert.Equal("Οικονομικά υπόλοιπα", Greek["Finance Balances"]);
        Assert.Equal("Πωλητές", Greek["Salespeople"]);
        Assert.Equal("Χώρος εργασίας", Greek["Workspace"]);
        Assert.Equal("Καταγραφή", Greek["Log"]);
        Assert.Equal("Προβολές", Greek["Views"]);
        Assert.Equal("Η καταγραφή SQL ενεργοποιήθηκε", Greek["SQL Statements Logging is now: ON"]);
        Assert.Equal("Η καταγραφή SQL απενεργοποιήθηκε", Greek["SQL Statements Logging is now: OFF"]);

        fStore.ExecSql(@"update SYS_STR_RES set ResValue = 'My workspace'
where ResKey = 'Workspace' and ResValue = 'Workspace'");
        SampleData.Load(fConnection, User.Id);
        Localizer.MarkDirty();
        Assert.Equal("My workspace", Localizer.GetResources("en-US")["Workspace"]);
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
        foreach ((string Table, int Rows) in new[] { ("PersonAddress", 12), ("WarehouseLocation", 2), ("BillOfMaterial", 1) })
        {
            Assert.Equal(Rows, fStore.IntegerResult($"select count(*) from {Table}", 0));
            Assert.Equal(0, fStore.IntegerResult($"select count(*) from pragma_table_info('{Table}') where name = 'Code'", 0));
        }

        Assert.Equal(0, fStore.IntegerResult(@"select count(*) from SYS_NUMBER_SERIES
where Code in ('PersonAddress', 'WarehouseLocation', 'BillOfMaterial')", 0));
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
    /// Applies tax defaults on insert, reloads the tax context after address changes and copies it on transformation.
    /// </summary>
    [Fact]
    public void UsesTaxDefaultsAndRecalculatesAfterAddressChanges()
    {
        SalesOrderDataModule Existing = (SalesOrderDataModule)OpenSampleOrder();
        UserContext Context = Existing.UserContext;
        string ExemptGroup = Convert.ToString(fStore.SelectResult("select Id from TaxBusinessGroup where Code = 'EXEMPT'"));
        object RegisteredGroup = fStore.SelectResult("select Id from TaxBusinessGroup where Code = 'REGISTERED'");
        string Germany = Convert.ToString(fStore.SelectResult("select Id from TaxJurisdiction where Code = 'DE'"));
        object Greece = fStore.SelectResult("select Id from TaxJurisdiction where Code = 'GR'");
        AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string>
            {
                ["Sales.DefaultTaxBusinessGroup"] = ExemptGroup,
                ["Sales.DefaultOriginTaxJurisdiction"] = Germany,
                ["Sales.DefaultDestinationTaxJurisdiction"] = Germany,
            })), Context);

        DataModule Purchase = DataRegistry.CreateModule("PurchaseOrder", Context);
        Purchase.Insert();
        Assert.Equal(RegisteredGroup, Purchase.CurrentRow["TaxBusinessGroupId"]);
        Assert.Equal(Greece, Purchase.CurrentRow["OriginTaxJurisdictionId"]);

        SalesOrderDataModule Sales = Assert.IsType<SalesOrderDataModule>(DataRegistry.CreateModule("SalesOrder", Context));
        Sales.Insert();
        Assert.Equal(ExemptGroup, Sales.CurrentRow["TaxBusinessGroupId"]);
        Assert.Equal(Germany, Sales.CurrentRow["OriginTaxJurisdictionId"]);
        Assert.Equal(Germany, Sales.CurrentRow["DestinationTaxJurisdictionId"]);

        Sales.CurrentRow["PersonId"] = Existing.CurrentRow["PersonId"];
        Assert.Equal(RegisteredGroup, Sales.CurrentRow["TaxBusinessGroupId"]);
        Assert.True(Sales.CurrentRow.IsNull("DestinationTaxJurisdictionId"));
        object OriginalBranch = Sales.CurrentRow["BranchId"];
        Sales.CurrentRow["BranchId"] = DBNull.Value;
        Sales.CurrentRow["BranchId"] = OriginalBranch;
        Assert.True(Sales.CurrentRow.IsNull("OriginTaxJurisdictionId"));

        MemTable tblLines = Sales.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        Line["UnitPrice"] = 20m;
        tblLines.Rows.Add(Line);
        Sales.CurrentRow["ShippingCountryId"] = fStore.SelectResult("select CountryId from TaxJurisdiction where Code = 'DE'");
        Sales.Commit(true);
        object Id = Sales.Id;
        Assert.Equal(Greece, Sales.CurrentRow["OriginTaxJurisdictionId"]);
        Assert.Equal(Germany, Sales.CurrentRow["DestinationTaxJurisdictionId"]);
        Assert.Equal(0m, Sales.CurrentRow.Field<decimal>("TaxAmount"));

        Sales.Post();
        Assert.True(Sales.Edit(Id));
        SalesDeliveryNoteDataModule Delivery = Sales.CreateDeliveryNote();
        Assert.Equal(Greece, Delivery.CurrentRow["OriginTaxJurisdictionId"]);
        Assert.Equal(Germany, Delivery.CurrentRow["DestinationTaxJurisdictionId"]);
    }

    /// <summary>
    /// Applies independent settings to new headers and lines while preserving an existing draft.
    /// </summary>
    [Fact]
    public void UsesConfiguredCommercialDefaultsOnInsert()
    {
        SalesOrderDataModule Existing = (SalesOrderDataModule)OpenSampleOrder();
        UserContext Context = Existing.UserContext;
        object ExistingId = Existing.Id;
        object OriginalWarehouse = Existing.CurrentRow["WarehouseId"];
        string RetailWarehouse = Convert.ToString(fStore.SelectResult("select Id from Warehouse where Code = 'WH-000002'"));
        string Cash = Convert.ToString(fStore.SelectResult("select Id from PaymentMethod where Code = '10'"));
        string ExportPriceList = Convert.ToString(fStore.SelectResult("select Id from PriceListType where Code = 'EXPORT'"));
        AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string>
            {
                ["Sales.DefaultWarehouse"] = RetailWarehouse,
                ["Sales.DefaultPaymentMethod"] = Cash,
                ["Sales.DefaultQuantity"] = "2.5",
                ["Purchases.DefaultPriceListType"] = ExportPriceList,
                ["Purchases.DefaultQuantity"] = "4",
            })), Context);

        Assert.True(Existing.Edit(ExistingId));
        Assert.Equal(OriginalWarehouse, Existing.CurrentRow["WarehouseId"]);

        DataModule Sales = DataRegistry.CreateModule("SalesOrder", Context);
        Sales.Insert();
        Assert.Equal(RetailWarehouse, Sales.CurrentRow["WarehouseId"]);
        Assert.Equal(Cash, Sales.CurrentRow["PaymentMethodId"]);
        Assert.Equal(2.5m, Sales.GetTable("TradeLine").NewRow().Field<decimal>("Quantity"));

        DataModule Purchase = DataRegistry.CreateModule("PurchaseOrder", Context);
        Purchase.Insert();
        Assert.Equal(OriginalWarehouse, Purchase.CurrentRow["WarehouseId"]);
        Assert.Equal(ExportPriceList, Purchase.CurrentRow["PriceListTypeId"]);
        Assert.Equal(4m, Purchase.GetTable("TradeLine").NewRow().Field<decimal>("Quantity"));

        fStore.ExecSql("update Warehouse set IsActive = 0 where Code = 'WH-000002'");
        Sales.Cancel();
        Sales.Insert();
        Assert.Equal(OriginalWarehouse, Sales.CurrentRow["WarehouseId"]);
    }

    /// <summary>
    /// Requires a valid currency and stock warehouse and resolves the primary unit when saving.
    /// </summary>
    [Fact]
    public void RequiresCommercialCurrencyUnitAndStockWarehouse()
    {
        SalesDeliveryNoteDataModule Delivery = OpenPostedDelivery();
        SalesInvoiceDataModule Invoice = Delivery.CreateInvoice();
        object CurrencyId = Invoice.CurrentRow["CurrencyId"];
        Invoice.CurrentRow["CurrencyId"] = DBNull.Value;
        Assert.Contains("CurrencyId", Assert.Throws<TripousBusinessException>(() => Invoice.Commit(true)).Message);
        Invoice.CurrentRow["CurrencyId"] = Guid.NewGuid().ToString();
        Assert.Contains("Select a valid currency", Assert.Throws<InvalidOperationException>(() => Invoice.Commit(true)).Message);
        Invoice.CurrentRow["CurrencyId"] = CurrencyId;

        DataRow InvoiceLine = Invoice.GetTable("TradeLine").Rows[0];
        InvoiceLine["UnitOfMeasureId"] = DBNull.Value;
        Invoice.Commit(true);
        object InvoiceId = Invoice.Id;
        Assert.False(Invoice.GetTable("TradeLine").Rows[0].IsNull("UnitOfMeasureId"));

        fStore.ExecSql("update TradeLine set UnitOfMeasureId = null where TradeId = :Id", new SqlParams().Add("Id", InvoiceId));
        Assert.True(Invoice.Edit(InvoiceId));
        Assert.Contains("Select an applicable unit", Assert.Throws<InvalidOperationException>(() => Invoice.Post()).Message);

        DataModule Standalone = DataRegistry.CreateModule("SalesDeliveryNote", Delivery.UserContext);
        Standalone.Insert();
        Standalone.CurrentRow["PersonId"] = Delivery.CurrentRow["PersonId"];
        object WarehouseId = Standalone.CurrentRow["WarehouseId"];
        Standalone.CurrentRow["WarehouseId"] = DBNull.Value;
        MemTable tblLines = Standalone.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = Delivery.GetTable("TradeLine").Rows[0]["ProductId"];
        Line["UnitPrice"] = 20m;
        tblLines.Rows.Add(Line);
        Assert.Contains("Line 1: Select an active warehouse", Assert.Throws<InvalidOperationException>(() => Standalone.Commit(true)).Message);
        Line["WarehouseId"] = WarehouseId;
        Standalone.Commit(true);
        Assert.Equal(WarehouseId, Standalone.GetTable("TradeLine").Rows[0]["WarehouseId"]);
    }

    /// <summary>
    /// Applies independent zero-price settings when saving and posting sales and purchase drafts.
    /// </summary>
    [Fact]
    public void AllowsZeroUnitPriceOnlyForTheConfiguredTradeFamily()
    {
        SalesOrderDataModule Sales = (SalesOrderDataModule)OpenSampleOrder();
        UserContext Context = Sales.UserContext;
        Sales.GetTable("TradeLine").Rows[0]["UnitPrice"] = 0m;
        Assert.Contains("Unit price must be greater than zero.",
            Assert.Throws<InvalidOperationException>(() => Sales.Commit(true)).Message);

        AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string> { [AppSettings.AllowZeroSalesUnitPrice] = "true" })), Context);
        Sales.Commit(true);

        PurchaseOrderDataModule Purchase = Assert.IsType<PurchaseOrderDataModule>(
            DataRegistry.CreateModule("PurchaseOrder", Context));
        Purchase.Insert();
        Purchase.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'SUP-HELIOS'");
        MemTable tblLines = Purchase.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        Line["Quantity"] = 1m;
        tblLines.Rows.Add(Line);
        Line["UnitPrice"] = 0m;
        Assert.Contains("Unit price must be greater than zero.",
            Assert.Throws<InvalidOperationException>(() => Purchase.Commit(true)).Message);

        AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string>
            {
                [AppSettings.AllowZeroSalesUnitPrice] = "false",
                [AppSettings.AllowZeroPurchaseUnitPrice] = "true",
            })), Context);
        Purchase.Commit(true);
        Assert.StartsWith("PO-", Purchase.Post());
        Assert.Contains("Unit price must be greater than zero.",
            Assert.Throws<InvalidOperationException>(() => Sales.Post()).Message);

        AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string> { [AppSettings.AllowZeroSalesUnitPrice] = "true" })), Context);
        Assert.EndsWith("-000001", Sales.Post());
    }

    /// <summary>
    /// Posts a standalone delivery with an alternate unit and allows negative stock only when configured.
    /// </summary>
    [Fact]
    public void PostsStandaloneDeliveryWithAlternateUnitAndWarehousePolicy()
    {
        SalesOrderDataModule SampleOrder = (SalesOrderDataModule)OpenSampleOrder();
        SalesDeliveryNoteDataModule Delivery = Assert.IsType<SalesDeliveryNoteDataModule>(
            DataRegistry.CreateModule("SalesDeliveryNote", SampleOrder.UserContext));
        Delivery.Insert();
        Delivery.CurrentRow["PersonId"] = SampleOrder.CurrentRow["PersonId"];
        object WarehouseId = Delivery.CurrentRow["WarehouseId"];
        object ProductId = fStore.SelectResult("select Id from Product where Name = 'Coffee Machine'");
        object UnitId = fStore.SelectResult("select UnitId from ProductUnitOfMeasure where ProductId = :ProductId and Ratio = 12",
            null, new SqlParams().Add("ProductId", ProductId));
        decimal StartingStock = Convert.ToDecimal(fStore.SelectResult(@"
select PrimaryQuantity from StockBalance where ProductId = :ProductId and WarehouseId = :WarehouseId",
            null, new SqlParams().Add("ProductId", ProductId).Add("WarehouseId", WarehouseId)));

        MemTable tblLines = Delivery.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = ProductId;
        Line["UnitOfMeasureId"] = UnitId;
        Line["Quantity"] = Math.Floor(StartingStock / 12m) + 1m;
        Line["UnitPrice"] = 120m;
        tblLines.Rows.Add(Line);
        Delivery.Commit(true);

        DataRow SavedLine = Assert.Single(tblLines.Rows.Cast<DataRow>());
        object LineId = SavedLine["Id"];
        decimal Quantity = SavedLine.Field<decimal>("Quantity");
        Assert.Equal(12m, SavedLine.Field<decimal>("UnitRatio"));
        Assert.Throws<InvalidOperationException>(() => Delivery.Post());
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesDeliveryNote'", 0));

        fStore.ExecSql("update Warehouse set AllowNegativeStock = 1 where Id = :Id", new SqlParams().Add("Id", WarehouseId));
        Assert.EndsWith("-000001", Delivery.Post());
        Assert.Throws<InvalidOperationException>(() => Delivery.Post());
        DataRow Movement = fStore.SelectResults("select * from StockMovement where SourceTable = 'TradeLine' and SourceId = :Id",
            new SqlParams().Add("Id", LineId));
        Assert.Equal(Quantity, Convert.ToDecimal(Movement["Quantity"]));
        Assert.Equal(Quantity * 12m, Convert.ToDecimal(Movement["PrimaryQuantity"]));
        Assert.Equal(-1, Convert.ToInt32(Movement["Direction"]));
        Assert.Equal(StartingStock - Quantity * 12m, Convert.ToDecimal(fStore.SelectResult(@"
select PrimaryQuantity from StockBalance where ProductId = :ProductId and WarehouseId = :WarehouseId",
            null, new SqlParams().Add("ProductId", ProductId).Add("WarehouseId", WarehouseId))));
        Assert.Equal(1, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesDeliveryNote'", 0));
    }

    /// <summary>Verifies transformed stock uses the posted source conversion.</summary>
    [Fact]
    public void KeepsSourceUnitRatioAfterProductConversionChanges()
    {
        SalesOrderDataModule Sample = (SalesOrderDataModule)OpenSampleOrder();
        SalesOrderDataModule Order = (SalesOrderDataModule)DataRegistry.CreateModule("SalesOrder", Sample.UserContext);
        Order.Insert();
        Order.CurrentRow["PersonId"] = Sample.CurrentRow["PersonId"];
        object ProductId = fStore.SelectResult("select Id from Product where Name = 'Coffee Machine'");
        SqlParams Product = new SqlParams().Add("Id", ProductId);
        object UnitId = fStore.SelectResult("select UnitId from ProductUnitOfMeasure where ProductId = :Id and Ratio = 12", null, Product);
        MemTable tblLines = Order.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = ProductId;
        Line["UnitOfMeasureId"] = UnitId;
        Line["Quantity"] = 1m;
        Line["UnitPrice"] = 120m;
        tblLines.Rows.Add(Line);
        Order.Commit(true);
        object Id = Order.Id;
        Assert.Equal(12m, tblLines.Rows[0].Field<decimal>("PrimaryUnitQuantity"));
        Order.Post();
        Assert.True(Order.Edit(Id));
        fStore.ExecSql("update ProductUnitOfMeasure set Ratio = 24 where ProductId = :Id and Ratio = 12", Product);
        SalesDeliveryNoteDataModule Delivery = Order.CreateDeliveryNote();
        Delivery.Commit(true);
        DataRow Delivered = Delivery.GetTable("TradeLine").Rows[0];
        Assert.Equal(12m, Delivered.Field<decimal>("UnitRatio"));
        Assert.Equal(12m, Delivered.Field<decimal>("PrimaryUnitQuantity"));
        object LineId = Delivered["Id"];
        Delivery.Post();
        Assert.Equal(12m, Convert.ToDecimal(fStore.SelectResult(@"
select PrimaryQuantity from StockMovement where SourceTable = 'TradeLine' and SourceId = :Id", null,
            new SqlParams().Add("Id", LineId))));
    }

    /// <summary>Requires a tax group regardless of the taxable amount.</summary>
    [Fact]
    public void RequiresTaxBusinessGroupOnZeroPricedOrders()
    {
        SalesOrderDataModule Order = (SalesOrderDataModule)OpenSampleOrder();
        Config.SetValue(AppSettings.AllowZeroSalesUnitPrice, "true", ConfigScope.System, Order.UserContext, fStore);
        Order.CurrentRow["TaxBusinessGroupId"] = DBNull.Value;
        foreach (DataRow Line in Order.GetTable("TradeLine").Rows)
        {
            Line["UnitPrice"] = 0m;
        }
        Assert.Equal("Tax business group is required.", Assert.Throws<InvalidOperationException>(() => Order.Commit(true)).Message);
    }

    /// <summary>
    /// Rejects missing billing and shipping fields on save and on posting an older draft.
    /// </summary>
    [Fact]
    public void RequiresBillingAndShippingAddressesOnOrders()
    {
        SalesOrderDataModule Order = (SalesOrderDataModule)OpenSampleOrder();
        object Id = Order.Id;
        object BillingCity = Order.CurrentRow["BillingCity"];
        object ShippingPostalCode = Order.CurrentRow["ShippingPostalCode"];

        Order.CurrentRow["BillingCity"] = " ";
        Order.CurrentRow["ShippingPostalCode"] = DBNull.Value;
        InvalidOperationException SaveError = Assert.Throws<InvalidOperationException>(() => Order.Commit(true));
        Assert.Contains("Billing city is required.", SaveError.Message);
        Assert.Contains("Shipping postal code is required.", SaveError.Message);
        Order.Cancel();

        fStore.ExecSql("update Trade set BillingCity = null, ShippingPostalCode = null where Id = :Id", new SqlParams().Add("Id", Id));
        Assert.True(Order.Edit(Id));
        InvalidOperationException PostError = Assert.Throws<InvalidOperationException>(() => Order.Post());
        Assert.Contains("Billing city is required.", PostError.Message);
        Assert.Contains("Shipping postal code is required.", PostError.Message);

        Order.CurrentRow["BillingCity"] = BillingCity;
        Order.CurrentRow["ShippingPostalCode"] = ShippingPostalCode;
        Order.Commit(true);
        Assert.EndsWith("-000001", Order.Post());
    }

    /// <summary>
    /// Requires a billing address on invoices and permits an incomplete shipping address.
    /// </summary>
    [Fact]
    public void RequiresOnlyBillingAddressOnInvoices()
    {
        SalesInvoiceDataModule Invoice = OpenPostedDelivery().CreateInvoice();
        object BillingName = Invoice.CurrentRow["BillingName"];
        Invoice.CurrentRow["BillingName"] = DBNull.Value;
        Invoice.CurrentRow["ShippingPostalCode"] = DBNull.Value;
        InvalidOperationException Error = Assert.Throws<InvalidOperationException>(() => Invoice.Commit(true));
        Assert.Equal("Billing name is required.", Error.Message);

        Invoice.CurrentRow["BillingName"] = BillingName;
        Invoice.Commit(true);
        Invoice.Post();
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
        Assert.Equal((int)TradeStatus.Draft, Convert.ToInt32(Order.ListTable.Rows[0]["TradeStatusId"]));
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
        Assert.Equal((int)TradeStatus.Posted, Convert.ToInt32(Order.ListTable.Rows[0]["TradeStatusId"]));
        SqlFilterDefs Filters = new();
        SqlFilterDef StatusFilter = Filters.Add("TradeStatus", "TradeStatus", DataFieldType.String);
        StatusFilter.Value = "Draft";
        Assert.Equal(0, Order.ListSelect(List, Filters));
        StatusFilter.Value = "Posted";
        Assert.Equal(1, Order.ListSelect(List, Filters));
        Assert.Equal("Posted", Order.ListTable.Rows[0]["TradeStatus"]);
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
        Assert.Contains(Order.ListTable.Rows.Cast<DataRow>(), Row => Convert.ToInt32(Row["TradeStatusId"]) == (int)TradeStatus.Draft);
        Assert.Contains(Order.ListTable.Rows.Cast<DataRow>(), Row => Convert.ToInt32(Row["TradeStatusId"]) == (int)TradeStatus.Posted);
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
        object PaymentMethodId = fStore.SelectResult("select Id from PaymentMethod where Code = '10'");
        Order.CurrentRow["PaymentMethodId"] = PaymentMethodId;
        Order.Commit(true);
        Order.Post();
        Assert.True(Order.Edit(OrderId));

        SalesDeliveryNoteDataModule Delivery = Order.CreateDeliveryNote();
        SalesDeliveryNoteDataModule Stale = Order.CreateDeliveryNote();
        Assert.Equal(Order.CurrentRow["Code"], Delivery.CurrentRow["Source__Code"]);
        Assert.Equal("CUST-ACME", Delivery.CurrentRow.Field<string>("Customer__Code"));
        Assert.Equal("Acme Retail SA", Delivery.CurrentRow.Field<string>("Customer__Name"));
        Assert.Equal(PaymentMethodId, Delivery.CurrentRow["PaymentMethodId"]);
        Assert.Equal(10m, Delivery.CurrentRow.Field<decimal>("DiscountPercent"));
        DataRow Beans = Assert.Single(Delivery.GetTable("TradeLine").Rows.Cast<DataRow>(), Row => Row.Field<decimal>("Quantity") == 2m);
        Assert.False(string.IsNullOrWhiteSpace(Beans.Field<string>("ProductCode")));
        object BeansId = Beans["ProductId"];
        string SourceName = Beans.Field<string>("ProductName");
        const string EditedName = "Espresso beans for retail delivery";
        fStore.ExecSql("update Product set Name = :Name where Id = :Id",
            new SqlParams().Add("Name", "Renamed espresso beans").Add("Id", BeansId));
        Beans["ProductName"] = EditedName;
        Beans["Quantity"] = 1m;
        DateTime Date = Delivery.CurrentRow.Field<DateTime>("TradeDate");
        Delivery.CurrentRow["TradeDate"] = DBNull.Value;
        Assert.Throws<TripousBusinessException>(() => Delivery.Commit(true));
        Delivery.CurrentRow["TradeDate"] = Date;
        Delivery.Commit(true);
        object DeliveryId = Delivery.Id;
        Stale.Commit(true);
        object StaleId = Stale.Id;
        Assert.Equal(EditedName, Delivery.GetTable("TradeLine").Rows.Cast<DataRow>()
            .Single(Row => Equals(Row["ProductId"], BeansId)).Field<string>("ProductName"));
        Assert.Equal(SourceName, Stale.GetTable("TradeLine").Rows.Cast<DataRow>()
            .Single(Row => Equals(Row["ProductId"], BeansId)).Field<string>("ProductName"));
        fStore.ExecSql("update Product set Name = :Name where Id = :Id",
            new SqlParams().Add("Name", SourceName).Add("Id", BeansId));
        Assert.StartsWith("DRAFT-SDN-", Delivery.CurrentRow.Field<string>("Code"));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'SalesDeliveryNote'", 0));

        string FirstCode = Delivery.Post();
        Assert.EndsWith("-000001", FirstCode);
        Assert.True(Delivery.Edit(DeliveryId));
        Assert.True(Delivery.IsPosted);
        fStore.ExecSql("update Product set Name = :Name where Id = :Id",
            new SqlParams().Add("Name", "Renamed espresso beans again").Add("Id", BeansId));
        SalesInvoiceDataModule SnapshotInvoice = Delivery.CreateInvoice();
        SnapshotInvoice.Commit(true);
        Assert.Equal(EditedName, SnapshotInvoice.GetTable("TradeLine").Rows.Cast<DataRow>()
            .Single(Row => Equals(Row["ProductId"], BeansId)).Field<string>("ProductName"));
        fStore.ExecSql("update Product set Name = :Name where Id = :Id",
            new SqlParams().Add("Name", SourceName).Add("Id", BeansId));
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
    /// Posts charges in net and payable totals and reverses the same amounts on cancellation.
    /// </summary>
    [Fact]
    public void PostsAndReversesInvoiceCharges()
    {
        SalesDeliveryNoteDataModule Delivery = OpenPostedDelivery();
        SalesInvoiceDataModule Invoice = Delivery.CreateInvoice();
        DataRow Header = Invoice.CurrentRow;
        decimal Subtotal = Header.Field<decimal>("LinesAmount");
        decimal Tax = Header.Field<decimal>("TaxAmount");

        Header["ChargesAmount"] = 12.50m;
        Assert.Equal(Subtotal + 12.50m, Header.Field<decimal>("NetAmount"));
        Assert.Equal(Tax, Header.Field<decimal>("TaxAmount"));
        Assert.Equal(Subtotal + 12.50m + Tax, Header.Field<decimal>("TotalAmount"));

        Invoice.Commit(true);
        object Id = Invoice.Id;
        Invoice.Post();
        Assert.True(Invoice.Edit(Id));
        Assert.Equal(12.50m, Invoice.CurrentRow.Field<decimal>("ChargesAmount"));

        decimal Net = Subtotal + 12.50m;
        decimal Total = Net + Tax;
        Assert.Equal(Total, Convert.ToDecimal(fStore.SelectResult("select Amount from FinanceMovement where SourceModule = 'SalesInvoice'")));
        Assert.Equal(Total, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(Net, Convert.ToDecimal(fStore.SelectResult(@"
select L.CreditAmount from JournalEntryLine L join JournalEntry J on J.Id = L.JournalEntryId
where J.SourceModule = 'SalesInvoice' and L.DisplayOrder = 20")));

        SalesCancellationDataModule Cancellation = Invoice.CreateCancellation();
        Assert.Equal(12.50m, Cancellation.CurrentRow.Field<decimal>("ChargesAmount"));
        Cancellation.CurrentRow["ChargesAmount"] = 1m;
        Cancellation.Commit(true);
        Assert.Throws<InvalidOperationException>(() => Cancellation.Post());
        Assert.Equal(Total, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));

        Cancellation.CurrentRow["ChargesAmount"] = 12.50m;
        Cancellation.Commit(true);
        Cancellation.Post();
        Assert.Equal(0m, Convert.ToDecimal(fStore.SelectResult("select Balance from FinanceBalance")));
        Assert.Equal(Total, Convert.ToDecimal(fStore.SelectResult("select Amount from FinanceMovement where SourceModule = 'SalesCancellation'")));
        Assert.Equal(Net, Convert.ToDecimal(fStore.SelectResult(@"
select L.DebitAmount from JournalEntryLine L join JournalEntry J on J.Id = L.JournalEntryId
where J.SourceModule = 'SalesCancellation' and L.DisplayOrder = 10")));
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

        CheckListReference(Invoice.UserContext, "SalesInvoice", "Source", "Trade");
        CheckListReference(Invoice.UserContext, "SalesInvoice", "CancelledByTrade", "Trade");
        CheckListReference(Invoice.UserContext, "SalesCancellation", "CancelsTrade", "Trade");
    }

    /// <summary>
    /// Saves a product dimension with a child value.
    /// </summary>
    [Fact]
    public void MaintainsProductDimensionsAndValues()
    {
        AppUser User = CreateFirstUser();
        DataModule Dimensions = DataRegistry.CreateModule("ProductDimension", new UserContext(User));
        Dimensions.Insert();
        Dimensions.CurrentRow["Name"] = "Length";
        MemTable tblValues = Dimensions.GetTable("ProductDimensionValue");
        DataRow Value = tblValues.NewRow();
        Value["Name"] = "Long";
        tblValues.Rows.Add(Value);
        Dimensions.Commit(true);

        Assert.True(Dimensions.Edit(Dimensions.Id));
        DataRow Saved = Assert.Single(tblValues.Rows.Cast<DataRow>());
        Assert.Equal(Dimensions.Id, Saved["ProductDimensionId"]);
        Assert.Equal("Long", Saved["Name"]);
        Assert.True(Convert.ToBoolean(Saved["IsActive"]));
    }

    /// <summary>
    /// Saves a tax clause and rate and verifies that the tax rule list resolves both references.
    /// </summary>
    [Fact]
    public void MaintainsTaxClausesRatesAndRules()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        UserContext Context = new(User);

        DataModule Clauses = DataRegistry.CreateModule("TaxClause", Context);
        Clauses.Insert();
        Clauses.CurrentRow["Code"] = "DEMO-TAX";
        Clauses.CurrentRow["Name"] = "Sample Tax Clause";
        Clauses.CurrentRow["ClauseText"] = "Applies to the test rule.";
        Clauses.Commit(true);

        DataModule Rates = DataRegistry.CreateModule("TaxRate", Context);
        Rates.Insert();
        Rates.CurrentRow["Code"] = "DEMO-RATE";
        Rates.CurrentRow["Name"] = "Sample Tax Rate";
        Rates.CurrentRow["TaxPercent"] = 16.25m;
        Rates.Commit(true);

        DataModule Rules = DataRegistry.CreateModule("TaxRule", Context);
        object RuleId = fStore.SelectResult("select Id from TaxRule order by Code");
        Assert.True(Rules.Edit(RuleId));
        Rules.CurrentRow["TaxClauseId"] = Clauses.Id;
        Rules.CurrentRow["TaxRateId"] = Rates.Id;
        Rules.Commit(true);

        SelectDef List = Rules.ModuleDef.SelectList[0];
        Assert.True(Rules.ListSelect(List) > 0);
        DataRow Rule = Assert.Single(Rules.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], RuleId));
        Assert.Equal("DEMO-TAX", Rule["TaxClause__Code"]);
        Assert.Equal("DEMO-RATE", Rule["TaxRate__Code"]);
        Assert.Equal(0, Rules.ListSelect("select * from (" + List.SqlText + ") Rules where 1 = 0"));
        Assert.True(Rates.Edit(Rates.Id));
        Assert.Equal(16.25m, Rates.CurrentRow.Field<decimal>("TaxPercent"));
    }

    /// <summary>
    /// Saves the sales default through application settings and applies it only on insert.
    /// </summary>
    [Fact]
    public void UsesConfiguredSalesPriceListForNewDocuments()
    {
        SalesOrderDataModule Existing = (SalesOrderDataModule)OpenSampleOrder();
        UserContext Context = Existing.UserContext;
        object ExistingId = Existing.Id;
        object OriginalType = Existing.CurrentRow["PriceListTypeId"];
        string RetailId = Convert.ToString(fStore.SelectResult("select Id from PriceListType where Code = 'RETAIL'"));
        object WholesaleId = fStore.SelectResult("select Id from PriceListType where Code = 'WHOLESALE'");
        string ExportId = Convert.ToString(fStore.SelectResult("select Id from PriceListType where Code = 'EXPORT'"));
        fStore.ExecSql("update PriceListType set IsActive = 0 where Code = 'EXPORT'");

        ConfigDialogPacket Settings = Json.Deserialize<ConfigDialogPacket>(AppSettings.LoadJson(Context));
        ConfigDialogEntry Entry = Assert.Single(Settings.Scopes[ConfigScope.System],
            Item => Item.Definition.Name == AppSettings.DefaultSalesPriceListType);
        Assert.Equal("Sales", Entry.Definition.GroupName);
        Assert.Contains(string.Empty, Entry.Choices.Keys);
        Assert.Contains(RetailId, Entry.Choices.Keys);
        Assert.DoesNotContain(ExportId, Entry.Choices.Keys);

        string Changes = Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string> { [AppSettings.DefaultSalesPriceListType] = RetailId }));
        AppSettings.SaveJson(Changes, Context);
        Assert.True(Existing.Edit(ExistingId));
        Assert.Equal(OriginalType, Existing.CurrentRow["PriceListTypeId"]);

        DataModule NewOrder = DataRegistry.CreateModule("SalesOrder", Context);
        NewOrder.Insert();
        Assert.Equal(RetailId, NewOrder.CurrentRow["PriceListTypeId"]);
        NewOrder.Cancel();

        Changes = Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string> { [AppSettings.DefaultSalesPriceListType] = ExportId }));
        Assert.Throws<ArgumentException>(() => AppSettings.SaveJson(Changes, Context));

        fStore.ExecSql("update PriceListType set IsActive = 0 where Code = 'RETAIL'");
        NewOrder.Insert();
        Assert.Equal(WholesaleId, NewOrder.CurrentRow["PriceListTypeId"]);
        NewOrder.Cancel();

        Changes = Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string> { [AppSettings.DefaultSalesPriceListType] = string.Empty }));
        AppSettings.SaveJson(Changes, Context);
        fStore.ExecSql("update PriceListType set IsActive = 1 where Code = 'RETAIL'");
        fStore.ExecSql("update PriceListType set IsActive = 0 where Code = 'WHOLESALE'");
        NewOrder.Insert();
        Assert.Equal(RetailId, NewOrder.CurrentRow["PriceListTypeId"]);
    }

    /// <summary>
    /// Selects the applicable sales price before tax and retains it on a transformed line.
    /// </summary>
    [Fact]
    public void ResolvesSalesPriceByCustomerQuantityAndDate()
    {
        SalesOrderDataModule Order = (SalesOrderDataModule)OpenSampleOrder();
        object Id = Order.Id;
        object CustomerId = Order.CurrentRow["PersonId"];
        MemTable tblLines = Order.GetTable("TradeLine");
        DataRow Beans = Assert.Single(tblLines.Rows.Cast<DataRow>(), Row => Row.Field<string>("ProductName") == "Espresso Beans");

        fStore.ExecSql(@"
insert into PriceList (Id, PriceListTypeId, CustomerId, ProductId, UnitOfMeasureId, MinQuantity, UnitPrice, ValidFrom, ValidTo, IsActive)
select :Id, PL.PriceListTypeId, :Customer, PL.ProductId, PL.UnitOfMeasureId, 3, 33.9, :Start, :End, 1
from PriceList PL
join PriceListType T on T.Id = PL.PriceListTypeId
where T.Code = 'RETAIL' and PL.ProductId = :Product and PL.CustomerId is null and PL.MinQuantity = 1",
            new SqlParams().Add("Id", Guid.NewGuid().ToString("D")).Add("Customer", CustomerId).Add("Product", Beans["ProductId"])
                .Add("Start", new DateTime(2026, 1, 1)).Add("End", new DateTime(2026, 12, 31)));

        Order.CurrentRow["TradeDate"] = new DateTime(2026, 6, 1);
        Order.CurrentRow["PriceListTypeId"] = fStore.SelectResult("select Id from PriceListType where Code = 'RETAIL'");
        Assert.Equal(16.3717m, Beans.Field<decimal>("UnitPrice"));
        Beans["Quantity"] = 3m;
        Assert.Equal(30m, Beans.Field<decimal>("UnitPrice"));

        Order.CurrentRow["TradeDate"] = new DateTime(2027, 1, 1);
        Assert.Equal(16.3717m, Beans.Field<decimal>("UnitPrice"));
        Order.CurrentRow["TradeDate"] = new DateTime(2026, 6, 1);
        Assert.Equal(30m, Beans.Field<decimal>("UnitPrice"));

        object ProductId = Beans["ProductId"];
        Beans["UnitPrice"] = 31m;
        Order.Commit(true);
        Order.Post();
        Assert.True(Order.Edit(Id));
        SalesDeliveryNoteDataModule Delivery = Order.CreateDeliveryNote();
        DataRow DeliveredBeans = Assert.Single(Delivery.GetTable("TradeLine").Rows.Cast<DataRow>(),
            Row => Equals(Row["ProductId"], ProductId));
        DeliveredBeans["Quantity"] = 2m;
        Assert.Equal(31m, DeliveredBeans.Field<decimal>("UnitPrice"));
    }

    /// <summary>
    /// Applies configured resolvers independently for sales and purchases.
    /// </summary>
    [Fact]
    public void UsesConfiguredCommercialResolvers()
    {
        DataModule Sample = OpenSampleOrder();
        UserContext Context = Sample.UserContext;
        const string SalesPrice = "Sales.PriceResolverClassName";
        const string PurchasePrice = "Purchases.PriceResolverClassName";
        const string SalesTax = "Sales.TaxResolverClassName";
        TypeStore.Register(typeof(QuantityPriceResolver));
        TypeStore.Register(typeof(TrackingTaxResolver));
        TrackingTaxResolver.Calls = 0;
        string Settings = Json.Serialize(new ConfigDialogChanges(ConfigScope.System, new Dictionary<string, string>
        {
            [SalesPrice] = typeof(QuantityPriceResolver).FullName,
            [SalesTax] = typeof(TrackingTaxResolver).FullName,
        }));
        AppSettings.SaveJson(Settings, Context);
        Assert.Throws<ArgumentException>(() => AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string> { [PurchasePrice] = typeof(TrackingTaxResolver).FullName })), Context));

        DataRow Sale = Sample.GetTable("TradeLine").Rows[0];
        Sale["Quantity"] = 3m;
        Assert.Equal(30m, Sale.Field<decimal>("UnitPrice"));
        Assert.True(TrackingTaxResolver.Calls > 0);

        int SalesTaxCalls = TrackingTaxResolver.Calls;
        DataModule Purchase = DataRegistry.CreateModule("PurchaseOrder", Context);
        Purchase.Insert();
        Purchase.CurrentRow["PersonId"] = fStore.SelectResult("select Id from Person where Code = 'SUP-HELIOS'");
        MemTable tblLines = Purchase.GetTable("TradeLine");
        DataRow Line = tblLines.NewRow();
        Line["ProductId"] = fStore.SelectResult("select Id from Product where Name = 'Espresso Beans'");
        Line["Quantity"] = 2m;
        tblLines.Rows.Add(Line);
        Assert.Equal(11.2m, Line.Field<decimal>("UnitPrice"));
        Assert.Equal(SalesTaxCalls, TrackingTaxResolver.Calls);

        AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System, new Dictionary<string, string>
        {
            [PurchasePrice] = typeof(QuantityPriceResolver).FullName,
            ["Purchases.TaxResolverClassName"] = typeof(TrackingTaxResolver).FullName,
        })), Context);
        DataRow NewLine = tblLines.NewRow();
        NewLine["ProductId"] = Line["ProductId"];
        NewLine["Quantity"] = 2m;
        tblLines.Rows.Add(NewLine);
        Assert.Equal(20m, NewLine.Field<decimal>("UnitPrice"));
        NewLine["Quantity"] = 3m;
        Assert.Equal(30m, NewLine.Field<decimal>("UnitPrice"));
        Assert.True(TrackingTaxResolver.Calls > SalesTaxCalls);
    }

    /// <summary>
    /// Supplies a quantity-based price for checking the configurable resolver contract.
    /// </summary>
    public sealed class QuantityPriceResolver : IPriceResolver
    {
        readonly SqlStore fStore;

        /// <summary>
        /// Receives the current document store.
        /// </summary>
        public QuantityPriceResolver(SqlStore Store)
        {
            fStore = Store;
        }

        /// <summary>
        /// Prices valid products from the current database.
        /// </summary>
        public PriceResult Resolve(PriceResolveArgs Args)
        {
            object Product = fStore.SelectResult("select Id from Product where Id = :Id", null,
                new SqlParams().Add("Id", Args.ProductId));
            return new PriceResult { IsFound = !Sys.IsNull(Product), UnitPrice = Args.Quantity * 10m };
        }
    }

    /// <summary>
    /// Records use of a custom tax resolver and delegates actual tax rules.
    /// </summary>
    public sealed class TrackingTaxResolver : ITaxResolver
    {
        readonly TaxResolver fResolver;

        /// <summary>
        /// Receives the current document store.
        /// </summary>
        public TrackingTaxResolver(SqlStore Store)
        {
            fResolver = new TaxResolver(Store);
        }

        /// <summary>
        /// Records a calculation and returns the resolved tax.
        /// </summary>
        public TaxResult Resolve(TaxResolveArgs Args)
        {
            Calls++;
            return fResolver.Resolve(Args);
        }

        /// <summary>
        /// Gets or sets the number of calculations observed by the test.
        /// </summary>
        static public int Calls { get; set; }
    }

    /// <summary>
    /// Saves a quantity-tier price and lists its product and price list type.
    /// </summary>
    [Fact]
    public void MaintainsPriceListEntries()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Prices = DataRegistry.CreateModule("PriceList", new UserContext(User));

        Prices.Insert();
        DataRow Product = fStore.SelectResults("select Id, PrimaryUnitOfMeasureId from Product where Name = 'Espresso Beans'");
        Prices.CurrentRow["ProductId"] = Product["Id"];
        Prices.CurrentRow["UnitOfMeasureId"] = Product["PrimaryUnitOfMeasureId"];
        Prices.CurrentRow["PriceListTypeId"] = fStore.SelectResult("select Id from PriceListType order by Code");
        Prices.CurrentRow["MinQuantity"] = 12m;
        Prices.CurrentRow["UnitPrice"] = 18.75m;
        Prices.CurrentRow["ValidFrom"] = new DateTime(2031, 1, 1);
        Prices.Commit(true);

        Assert.True(Prices.Edit(Prices.Id));
        Assert.Equal(12m, Prices.CurrentRow.Field<decimal>("MinQuantity"));
        Assert.Equal(18.75m, Prices.CurrentRow.Field<decimal>("UnitPrice"));
        Assert.True(Prices.CurrentRow.IsNull("CustomerId"));
        Assert.True(Prices.CurrentRow.IsNull("ValidTo"));

        SelectDef List = Prices.ModuleDef.SelectList[0];
        Assert.True(Prices.ListSelect(List) > 0);
        DataRow Listed = Assert.Single(Prices.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Prices.Id));
        Assert.Equal("Espresso Beans", Listed["Product__Name"]);
        Assert.False(string.IsNullOrWhiteSpace(Listed.Field<string>("PriceListType__Name")));
        Assert.Equal(0, Prices.ListSelect("select * from (" + List.SqlText + ") PriceEntries where 1 = 0"));
    }

    /// <summary>
    /// Saves a cash account with its configured currency and branch and exposes it in the active lookup.
    /// </summary>
    [Fact]
    public void MaintainsCashAccountsAndTheirLookup()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Accounts = DataRegistry.CreateModule("CashAccount", new UserContext(User));

        Accounts.Insert();
        Accounts.CurrentRow["Name"] = "Workshop Cash";
        Accounts.CurrentRow["CurrencyId"] = fStore.SelectResult("select Id from Currency where Code = 'EUR'");
        Accounts.CurrentRow["CompanyBranchId"] = fStore.SelectResult("select Id from CompanyBranch order by Code");
        Accounts.CurrentRow["Balance"] = 150m;
        Accounts.Commit(true);
        object Id = Accounts.Id;
        Assert.StartsWith("CASH-", Accounts.CurrentRow.Field<string>("Code"));

        SelectDef List = Accounts.ModuleDef.SelectList[0];
        Assert.True(Accounts.ListSelect(List) > 0);
        DataRow Listed = Assert.Single(Accounts.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
        Assert.Equal("EUR", Listed["Currency__Code"]);
        Assert.False(string.IsNullOrWhiteSpace(Listed.Field<string>("CompanyBranch__Name")));
        Assert.Equal(150m, Convert.ToDecimal(Listed["Balance"]));

        LookupDef Lookup = DataRegistry.Lookups.Get("CashAccount");
        Assert.Contains(fStore.Select(Lookup.SqlText).Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
        Assert.True(Accounts.Edit(Id));
        Accounts.CurrentRow["IsActive"] = false;
        Accounts.Commit(true);
        Assert.DoesNotContain(fStore.Select(Lookup.SqlText).Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
    }

    /// <summary>
    /// Saves a fiscal year and its periods and preserves the closed flags on reload.
    /// </summary>
    [Fact]
    public void MaintainsFiscalYearAndPeriods()
    {
        AppUser User = CreateFirstUser();
        DataModule Years = DataRegistry.CreateModule("FiscalYear", new UserContext(User));
        DateTime Start = new(2031, 1, 1);
        DateTime End = new(2031, 12, 31);

        Years.Insert();
        Years.CurrentRow["Code"] = "FY-2031";
        Years.CurrentRow["Name"] = "Fiscal Year 2031";
        Years.CurrentRow["StartDate"] = Start;
        Years.CurrentRow["EndDate"] = End;
        Years.CurrentRow["IsClosed"] = true;

        MemTable tblPeriods = Years.GetTable("FiscalPeriod");
        DataRow Period = tblPeriods.NewRow();
        Period["Code"] = "FY-2031-01";
        Period["Name"] = "January 2031";
        Period["PeriodNo"] = 1;
        Period["StartDate"] = Start;
        Period["EndDate"] = new DateTime(2031, 1, 31);
        Period["IsClosed"] = true;
        tblPeriods.Rows.Add(Period);
        Years.Commit(true);

        Assert.True(Years.Edit(Years.Id));
        Assert.True(Convert.ToBoolean(Years.CurrentRow["IsClosed"]));
        DataRow SavedPeriod = Assert.Single(tblPeriods.Rows.Cast<DataRow>());
        Assert.Equal(Years.Id, SavedPeriod["YearId"]);
        Assert.True(Convert.ToBoolean(SavedPeriod["IsClosed"]));
        Assert.Equal(Start, SavedPeriod.Field<DateTime>("StartDate"));
        Assert.Equal(1, Years.ListSelect(Years.ModuleDef.SelectList[0]));
    }

    /// <summary>
    /// Saves and reopens entries in the operational reference tables.
    /// </summary>
    [Theory]
    [InlineData("Carrier", true, true)]
    [InlineData("DiscountCategory", false, false)]
    [InlineData("ExpenseCategory", true, false)]
    [InlineData("ProductBrand", false, false)]
    [InlineData("SalesPerson", false, true)]
    [InlineData("StockReason", true, true)]
    [InlineData("SupplierCategory", false, false)]
    public void MaintainsOperationalReference(string Name, bool ManualCode, bool HasActive)
    {
        AppUser User = CreateFirstUser();
        DataModule Module = DataRegistry.CreateModule(Name, new UserContext(User));
        Module.Insert();
        Module.CurrentRow["Name"] = "Example " + Name;
        if (ManualCode)
        {
            Module.CurrentRow["Code"] = "EXAMPLE";
        }
        Module.Commit(true);
        object Id = Module.Id;

        Assert.True(Module.Edit(Id));
        Assert.Equal("Example " + Name, Module.CurrentRow["Name"]);
        if (Name == "SalesPerson")
        {
            Assert.Equal("0001", Module.CurrentRow["Code"]);
        }
        if (HasActive)
        {
            Assert.True(Convert.ToBoolean(Module.CurrentRow["IsActive"]));
            Module.CurrentRow["IsActive"] = false;
            Module.Commit(true);
            Assert.False(Convert.ToBoolean(Module.CurrentRow["IsActive"]));
        }

        Assert.Equal(1, Module.ListSelect(Module.ModuleDef.SelectList[0]));
    }

    /// <summary>
    /// Saves a Version 2 asset with a valid product supplier and audited depreciation history.
    /// </summary>
    [Fact]
    public void MaintainsAssetWithAuditedDepreciationHistory()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Assets = DataRegistry.CreateModule("Asset", new UserContext(User));

        Assets.Insert();
        Assets.CurrentRow["Name"] = "Workshop Machine";
        Assets.CurrentRow["AssetCategoryId"] = fStore.SelectResult("select Id from AssetCategory order by Name");
        Assets.CurrentRow["DepreciationMethodId"] = fStore.SelectResult("select Id from AssetDepreciationMethod order by Name");
        Assets.CurrentRow["AcquisitionDate"] = DateTime.Today;
        Assets.CurrentRow["AcquisitionCost"] = 1200m;
        Assets.CurrentRow["UsefulLifeMonths"] = 24;
        LookupDef Suppliers = DataRegistry.Lookups.Get("AssetProductSupplier");
        object SupplierId = fStore.Select(Suppliers.SqlText).Rows[0]["Id"];
        Assets.CurrentRow["SupplierId"] = SupplierId;

        MemTable tblLines = Assets.GetTable("AssetDepreciationLine");
        DataRow Line = tblLines.NewRow();
        Line["DepreciationDate"] = DateTime.Today;
        Line["DepreciationAmount"] = 50m;
        Line["AccumulatedDepreciation"] = 50m;
        Line["BookValueAfter"] = 1150m;
        tblLines.Rows.Add(Line);
        Assets.Commit(true);
        object Id = Assets.Id;
        Assert.StartsWith("AST-", Assets.CurrentRow.Field<string>("Code"));

        Assert.True(Assets.Edit(Id));
        Assert.Equal(SupplierId, Assets.CurrentRow["SupplierId"]);
        DataRow SavedLine = Assert.Single(tblLines.Rows.Cast<DataRow>());
        Assert.Equal(User.Id, SavedLine["CreatedBy"]);
        Assert.False(SavedLine.IsNull("CreatedAt"));
        Assert.Equal(1150m, SavedLine.Field<decimal>("BookValueAfter"));
        Assert.Equal(DbConfig.SysAppUserTableName, Assets.ModuleDef.Table.Fields.Get("CreatedBy").LookupSource);
        Assert.Equal(DbConfig.SysAppUserTableName, Assets.ModuleDef.Table.Fields.Get("ModifiedBy").LookupSource);
        Assert.Equal(DbConfig.SysAppUserTableName,
            Assert.Single(Assets.ModuleDef.Table.Details).Fields.Get("CreatedBy").LookupSource);
        Assets.CurrentRow["Name"] = "Workshop Machine Updated";
        Assets.Commit(true);

        SelectDef List = Assets.ModuleDef.SelectList[0];
        Assert.Equal(3, Assets.ListSelect(List));
        DataRow Asset = Assert.Single(Assets.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
        Assert.Equal(nameof(AssetStatus.Draft), Asset.Field<string>("AssetStatus"));
        Assert.Equal(User.UserName, Asset.Field<string>("CreatedBy"));
        Assert.Equal(User.UserName, Asset.Field<string>("ModifiedBy"));
        SqlFilterDefs Filters = new();
        Filters.Add("CreatedBy").Value = User.UserName;
        Filters.Add("ModifiedBy").Value = User.UserName;
        Assert.True(Assets.ListSelect(List, Filters) > 0);
        Assert.Contains(Assets.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
        Assert.Equal(0, Assets.ListSelect("select * from (" + List.SqlText + ") Assets where 1 = 0"));
    }

    /// <summary>
    /// Saves a fixed asset with its catalogs and maintenance history.
    /// </summary>
    [Fact]
    public void MaintainsFixedAssetsAndAssetReferenceData()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        UserContext Context = new(User);
        DataModule Categories = DataRegistry.CreateModule("AssetCategory", Context);
        Categories.Insert();
        Categories.CurrentRow["Name"] = "Workshop Equipment";
        Categories.Commit(true);
        object CategoryId = Categories.Id;
        Assert.True(Convert.ToBoolean(Categories.CurrentRow["IsActive"]));

        DataModule Assets = DataRegistry.CreateModule("FixedAsset", Context);
        Assets.Insert();
        Assets.CurrentRow["Name"] = "Workshop Drill";
        Assets.CurrentRow["AssetCategoryId"] = CategoryId;
        Assets.CurrentRow["AssetLocationId"] = fStore.SelectResult("select Id from AssetLocation order by Name");
        Assets.CurrentRow["AssetDepreciationMethodId"] = fStore.SelectResult("select Id from AssetDepreciationMethod order by Name");
        Assets.CurrentRow["PurchaseValue"] = 250m;

        MemTable tblMaintenance = Assets.GetTable("AssetMaintenance");
        DataRow Maintenance = tblMaintenance.NewRow();
        DateTime MaintenanceDate = DateTime.Today;
        Maintenance["MaintenanceDate"] = MaintenanceDate;
        Maintenance["Description"] = "Initial inspection";
        tblMaintenance.Rows.Add(Maintenance);
        Assets.Commit(true);
        object Id = Assets.Id;
        Assert.StartsWith("AST-", Assets.CurrentRow.Field<string>("Code"));

        Assert.True(Assets.Edit(Id));
        Assert.Equal(CategoryId, Assets.CurrentRow["AssetCategoryId"]);
        DataRow SavedMaintenance = Assert.Single(tblMaintenance.Rows.Cast<DataRow>());
        Assert.Equal("Initial inspection", SavedMaintenance["Description"]);
        Assert.Equal(MaintenanceDate, SavedMaintenance.Field<DateTime>("MaintenanceDate"));

        SelectDef List = Assets.ModuleDef.SelectList[0];
        Assert.Equal(3, Assets.ListSelect(List));
        DataRow Listed = Assert.Single(Assets.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
        Assert.Equal("Workshop Equipment", Listed["AssetCategory__Name"]);
        Assert.Equal(0, Assets.ListSelect("select * from (" + List.SqlText + ") Assets where 1 = 0"));
    }

    /// <summary>
    /// Saves a document type configuration and posts using its selected number series.
    /// </summary>
    [Fact]
    public void PostsUsingNumberSeriesSelectedOnDocumentType()
    {
        SalesOrderDataModule Order = (SalesOrderDataModule)OpenSampleOrder();
        DataModule Types = DataRegistry.CreateModule("DocumentType", Order.UserContext);
        LookupDef Modules = DataRegistry.Lookups.Get("ModuleName");
        LookupSource Source = TypeStore.CreateInstance<LookupSource>(Modules.ClassName);
        Source.Initialize(Modules);
        Assert.NotNull(Source.FindItem("SalesOrder"));
        Assert.Null(Source.FindItem("Account"));

        object TypeId = Order.CurrentRow["DocumentTypeId"];
        Assert.True(Types.Edit(TypeId));
        Types.CurrentRow["NumberSeriesId"] = fStore.SelectResult(
            $"select Id from {DbConfig.SysNumberSeriesTableName} where Code = 'PurchaseOrder'");
        Types.Commit(true);

        SelectDef List = Types.ModuleDef.SelectList[0];
        Assert.True(Types.ListSelect(List) > 0);
        DataRow Type = Assert.Single(Types.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], TypeId));
        Assert.Equal("PurchaseOrder", Type.Field<string>("NumberSeries__Code"));
        Assert.Equal(0, Types.ListSelect("select * from (" + List.SqlText + ") Types where 1 = 0"));
        Assert.StartsWith("PO-", Order.Post());
    }

    /// <summary>
    /// Saves an account below a non-posting parent and keeps it out of the posting lookup when disabled.
    /// </summary>
    [Fact]
    public void MaintainsChartOfAccountsAndPostingLookup()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Accounts = DataRegistry.CreateModule("Account", new UserContext(User));

        LookupDef Parents = DataRegistry.Lookups.Get("AccountParent");
        LookupDef Posting = DataRegistry.Lookups.Get("Account");
        DataTable tblParents = fStore.Select(Parents.SqlText);
        object ParentId = Assert.Single(tblParents.Rows.Cast<DataRow>(), Row => Row.Field<string>("Name") == "Assets")["Id"];
        Assert.DoesNotContain(fStore.Select(Posting.SqlText).Rows.Cast<DataRow>(), Row => Equals(Row["Id"], ParentId));

        Accounts.Insert();
        Accounts.CurrentRow["Code"] = "10-9900";
        Accounts.CurrentRow["Name"] = "Clearing Account";
        Accounts.CurrentRow["ParentAccountId"] = ParentId;
        Accounts.CurrentRow["AccountTypeId"] = (int)AccountType.Asset;
        Accounts.CurrentRow["NormalBalanceId"] = (int)NormalBalance.Debit;
        Accounts.Commit(true);
        object Id = Accounts.Id;
        Assert.Contains(fStore.Select(Posting.SqlText).Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));

        Assert.True(Accounts.Edit(Id));
        Assert.Equal(ParentId, Accounts.CurrentRow["ParentAccountId"]);
        Accounts.CurrentRow["IsActive"] = false;
        Accounts.Commit(true);
        Assert.DoesNotContain(fStore.Select(Posting.SqlText).Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));

        SelectDef List = Accounts.ModuleDef.SelectList[0];
        Assert.True(Accounts.ListSelect(List) > 0);
        DataRow AccountRow = Assert.Single(Accounts.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
        Assert.Equal(nameof(AccountType.Asset), AccountRow.Field<string>("AccountType"));
        Assert.Equal(nameof(NormalBalance.Debit), AccountRow.Field<string>("NormalBalance"));
        SqlFilterDefs Filters = new();
        SqlFilterDef AccountTypeFilter = Filters.Add("AccountType", "AccountType", DataFieldType.String);
        AccountTypeFilter.Value = nameof(AccountType.Asset);
        SqlFilterDef BalanceFilter = Filters.Add("NormalBalance", "NormalBalance", DataFieldType.String);
        BalanceFilter.Value = nameof(NormalBalance.Debit);
        Assert.True(Accounts.ListSelect(List, Filters) > 0);
        Assert.Contains(Accounts.ListTable.Rows.Cast<DataRow>(), Row => Equals(Row["Id"], Id));
        Assert.Equal(0, Accounts.ListSelect("select * from (" + List.SqlText + ") Inquiry where 1 = 0"));
    }

    /// <summary>
    /// Validates each journal before writing it and rolls back only the active group.
    /// </summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 0)]
    public void JournalBatchRejectsInvalidLinesAndPreparesValidEntries(int TransLimit, int ExpectedEntries)
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Journal = DataRegistry.CreateModule("JournalEntry", new UserContext(User));
        object DebitAccount = fStore.SelectResult("select Id from Account where Code = '10-2000'");
        object CreditAccount = fStore.SelectResult("select Id from Account where Code = '10-3000'");
        BatchCommitArgs Args = null;
        Args = new BatchCommitArgs(() =>
        {
            Journal.Insert();
            MemTable tblLines = Journal.GetTable("JournalEntryLine");
            DataRow Debit = tblLines.NewRow();
            Debit["AccountId"] = DebitAccount;
            Debit["DebitAmount"] = 100m;
            Debit["ExchangeRate"] = 0m;
            tblLines.Rows.Add(Debit);
            if (Args.Counter == 0)
            {
                DataRow Credit = tblLines.NewRow();
                Credit["AccountId"] = CreditAccount;
                Credit["CreditAmount"] = 100m;
                tblLines.Rows.Add(Credit);
            }
            else
            {
                Debit["CreditAmount"] = 100m;
            }
            Journal.CurrentRow["TotalDebit"] = 777m;
            Journal.CurrentRow["TotalCredit"] = 777m;
            return true;
        }, _ => Args.Counter == 0, TransLimit);

        BatchCommitResult Result = Journal.CommitBatch(Args);
        Assert.Equal(BatchCommitStatus.Failed, Result.Status);
        Assert.Contains("at least two lines", Assert.IsType<InvalidOperationException>(Result.Exception).Message);
        Assert.Equal(ExpectedEntries, Result.CommittedCount);
        Assert.Equal(ExpectedEntries - 1, Result.LastCommittedIteration);
        Assert.Equal(1, Args.PostCounter);
        Assert.False(Journal.IsCommitting);
        Assert.Equal(ExpectedEntries, fStore.IntegerResult("select count(*) from JournalEntry", 0));
        Assert.Equal(ExpectedEntries * 2, fStore.IntegerResult("select count(*) from JournalEntryLine", 0));
        Assert.Equal(ExpectedEntries * 2, fStore.IntegerResult(@"
select count(*)
from JournalEntryLine L
join JournalEntry J on J.Id = L.JournalEntryId
join Currency C on C.Id = L.CurrencyId
where J.TotalDebit = 100 and J.TotalCredit = 100 and C.Code = 'EUR' and L.ExchangeRate = 1", 0));
    }

    /// <summary>
    /// Rejects an unbalanced draft and posts a balanced manual entry with its lines and audit fields.
    /// </summary>
    [Fact]
    public void PostsBalancedManualJournalEntry()
    {
        SalesInvoiceDataModule Invoice = OpenPostedInvoice(OpenPostedDelivery());
        JournalEntryDataModule Journal = Assert.IsType<JournalEntryDataModule>(
            DataRegistry.CreateModule("JournalEntry", Invoice.UserContext));
        SelectDef List = Journal.ModuleDef.SelectList[0];
        Assert.Equal(1, Journal.ListSelect(List));
        Assert.True(Journal.Edit(Journal.ListTable.Rows[0]["Id"]));
        Assert.Equal(TradeStatus.Posted, Journal.Status);
        Assert.NotEmpty(Journal.GetTable("JournalEntryLine").Rows.Cast<DataRow>());
        Assert.Equal(0, Journal.ListSelect("select * from (" + List.SqlText + ") Inquiry where 1 = 0"));

        Journal.Insert();
        MemTable tblLines = Journal.GetTable("JournalEntryLine");
        DataRow Debit = tblLines.NewRow();
        Debit["AccountId"] = fStore.SelectResult("select Id from Account where Code = '10-2000'");
        Debit["DebitAmount"] = 100m;
        tblLines.Rows.Add(Debit);
        DataRow Credit = tblLines.NewRow();
        Credit["AccountId"] = fStore.SelectResult("select Id from Account where Code = '10-3000'");
        Credit["CreditAmount"] = 90m;
        tblLines.Rows.Add(Credit);

        Assert.Equal(100m, Journal.CurrentRow.Field<decimal>("TotalDebit"));
        Assert.Equal(90m, Journal.CurrentRow.Field<decimal>("TotalCredit"));
        Assert.Throws<InvalidOperationException>(() => Journal.Commit(true));
        Credit["CreditAmount"] = 100m;
        Journal.Commit(true);

        object Id = Journal.Id;
        Assert.StartsWith("DRAFT-JE-", Journal.CurrentRow.Field<string>("Code"));
        fStore.ExecSql("update Account set IsActive = 0 where Code = '10-2000'");
        Assert.Throws<InvalidOperationException>(() => Journal.Post());
        fStore.ExecSql("update Account set IsActive = 1 where Code = '10-2000'");
        string Code = Journal.Post();
        Assert.StartsWith("JE-", Code);
        Assert.EndsWith("-000001", Code);
        Assert.True(Journal.Edit(Id));
        Assert.Equal(TradeStatus.Posted, Journal.Status);
        Assert.True(Convert.ToBoolean(Journal.CurrentRow["IsLocked"]));
        Assert.Equal(Invoice.UserContext.CurrentUser.Id, Journal.CurrentRow["PostedBy"]);
        Assert.Equal(100m, Journal.CurrentRow.Field<decimal>("TotalCredit"));
        Assert.Throws<InvalidOperationException>(() => Journal.CheckCanDelete(Id));

        SqlFilterDefs Filters = new();
        SqlFilterDef Type = Filters.Add("TradeType", "TradeType", DataFieldType.String);
        Type.Value = "Accounting";
        SqlFilterDef Status = Filters.Add("TradeStatus", "TradeStatus", DataFieldType.String);
        Status.Value = "Draft";
        Assert.Equal(0, Journal.ListSelect(List, Filters));
        Status.Value = "Posted";
        Assert.Equal(1, Journal.ListSelect(List, Filters));
        Assert.Equal(Id, Journal.ListTable.Rows[0]["Id"]);
        Assert.Equal(Invoice.UserContext.CurrentUser.UserName, Journal.ListTable.Rows[0]["PostedBy"]);
        TableDef Item = Journal.ModuleDef.Table;
        Assert.Equal("DocumentType", Item.Fields.Get("DocumentTypeId").LookupSource);
        Assert.Equal(nameof(TradeStatus), Item.Fields.Get("StatusId").LookupSource);
        Assert.Equal(nameof(TradeType), Item.Fields.Get("TradeTypeId").LookupSource);
        Assert.Equal(DbConfig.SysAppUserTableName, Item.Fields.Get("PostedBy").LookupSource);
        Assert.Equal("JournalEntry", Item.Fields.Get("CancelledDocumentId").Locator);
        Assert.Equal("JournalEntry", Item.Fields.Get("CancellationDocumentId").Locator);
    }

    /// <summary>
    /// Defaults new payments from Finance settings and matches the invoice currency when settling.
    /// </summary>
    [Fact]
    public void UsesFinanceDefaultsAndRespectsInvoiceCurrency()
    {
        SalesInvoiceDataModule Invoice = OpenPostedInvoice(OpenPostedDelivery());
        UserContext Context = Invoice.UserContext;
        string MethodId = Convert.ToString(fStore.SelectResult("select Id from PaymentMethod where Code = '30'"));
        object EuroBankId = fStore.SelectResult("select Id from CompanyBankAccount where Code = 'MAIN-EUR'");
        object UsdId = fStore.SelectResult("select Id from Currency where Code = 'USD'");
        string UsdBankId = Guid.NewGuid().ToString("D");
        fStore.ExecSql(@"
insert into CompanyBankAccount (Id, CompanyId, Code, Name, BankName, Iban, CurrencyId, IsDefault, IsActive)
values (:Id, :CompanyId, 'MAIN-USD', 'USD Account', 'Test Bank', 'TEST-USD', :CurrencyId, 0, 1)",
            new SqlParams().Add("Id", UsdBankId).Add("CompanyId", SystemSchema.DefaultCompanyId).Add("CurrencyId", UsdId));

        AppSettings.SaveJson(Json.Serialize(new ConfigDialogChanges(ConfigScope.System,
            new Dictionary<string, string>
            {
                [AppSettings.DefaultFinancePaymentMethod] = MethodId,
                [AppSettings.DefaultFinanceBankAccount] = UsdBankId,
            })), Context);

        DataModule Payment = DataRegistry.CreateModule("SupplierPayment", Context);
        Payment.Insert();
        Assert.Equal(MethodId, Payment.CurrentRow["PaymentMethodId"]);
        Assert.Equal(UsdBankId, Payment.CurrentRow["CompanyBankAccountId"]);
        Assert.Equal(UsdId, Payment.CurrentRow["CurrencyId"]);

        PaymentDataModule Receipt = Invoice.CreateCustomerReceipt();
        Assert.Equal(MethodId, Receipt.CurrentRow["PaymentMethodId"]);
        Assert.Equal(EuroBankId, Receipt.CurrentRow["CompanyBankAccountId"]);
        Assert.Equal(Invoice.CurrentRow["CurrencyId"], Receipt.CurrentRow["CurrencyId"]);
        Receipt.Commit(true);
        Assert.StartsWith("CREC-", Receipt.Post());
    }

    /// <summary>
    /// Shows a posted receipt in both finance inquiries with its currency and counterparty.
    /// </summary>
    [Fact]
    public void ListsFinanceBalancesAndMovementsForPostedReceipt()
    {
        SalesInvoiceDataModule Invoice = OpenPostedInvoice(OpenPostedDelivery());
        PaymentDataModule Receipt = Invoice.CreateCustomerReceipt();
        DataRow Settlement = Assert.Single(Receipt.GetTable("PaymentSettlement").Rows.Cast<DataRow>());
        Assert.Equal("CUST-ACME", Receipt.CurrentRow.Field<string>("Person__Code"));
        Assert.Equal("Acme Retail SA", Receipt.CurrentRow.Field<string>("Person__Name"));
        Assert.Equal(Invoice.CurrentRow["Code"], Settlement["FinanceMovement__DocumentCode"]);
        Settlement["Amount"] = 100m;
        Receipt.Commit(true);
        string Code = Receipt.Post();

        DataModule Balances = DataRegistry.CreateModule("FinanceBalance", Invoice.UserContext);
        SelectDef BalanceList = Balances.ModuleDef.SelectList[0];
        Assert.Equal(2, Balances.ListSelect(BalanceList));
        DataRow Customer = Assert.Single(Balances.ListTable.Rows.Cast<DataRow>(), Row => !Row.IsNull("PersonId"));
        Assert.Equal(259.72m, Convert.ToDecimal(Customer["Balance"]));
        Assert.Equal("Acme Retail SA", Customer.Field<string>("Person__Name"));
        Assert.False(string.IsNullOrWhiteSpace(Customer.Field<string>("Currency__Code")));
        Assert.Equal(nameof(TradeType.Sales), Customer.Field<string>("TradeType"));
        TableDef BalanceTable = Balances.ModuleDef.Table;
        Assert.Equal(nameof(TradeType), BalanceTable.Fields.Get("TradeTypeId").LookupSource);
        Assert.Equal("Person", BalanceTable.Fields.Get("PersonId").LookupSource);
        Assert.Equal("FinanceMovement", BalanceTable.Fields.Get("LastMovementId").Locator);
        Assert.True(Balances.Edit(Customer["Id"]));
        Assert.Equal(Code, Balances.CurrentRow["LastMovement__DocumentCode"]);
        SqlFilterDefs BalanceFilters = new();
        BalanceFilters.Add("TradeType").Value = nameof(TradeType.Sales);
        BalanceFilters.Add("Person__Name").Value = "Acme Retail SA";
        Assert.Equal(1, Balances.ListSelect(BalanceList, BalanceFilters));

        DataModule Movements = DataRegistry.CreateModule("FinanceMovement", Invoice.UserContext);
        SelectDef MovementList = Movements.ModuleDef.SelectList[0];
        Assert.Equal(3, Movements.ListSelect(MovementList));
        DataRow[] ReceiptMovements = Movements.ListTable.Rows.Cast<DataRow>()
            .Where(Row => Row.Field<string>("DocumentCode") == Code).ToArray();
        Assert.Equal(2, ReceiptMovements.Length);
        Assert.All(ReceiptMovements, Row => Assert.Equal(100m, Convert.ToDecimal(Row["Amount"])));
        Assert.Contains(ReceiptMovements, Row => !string.IsNullOrWhiteSpace(Row.Field<string>("CompanyBankAccount__Name")));
        string UserName = Invoice.UserContext.CurrentUser.UserName;
        Assert.All(ReceiptMovements, Row => Assert.Equal(UserName, Row.Field<string>("CreatedBy")));
        TableDef MovementTable = Movements.ModuleDef.Table;
        Assert.Equal(nameof(TradeType), MovementTable.Fields.Get("TradeTypeId").LookupSource);
        Assert.Equal("DocumentType", MovementTable.Fields.Get("DocumentTypeId").LookupSource);
        Assert.Equal("Person", MovementTable.Fields.Get("PersonId").LookupSource);
        Assert.Equal(DbConfig.SysAppUserTableName, MovementTable.Fields.Get("CreatedBy").LookupSource);
        Assert.Equal("FinanceMovement", MovementTable.Fields.Get("CancelledMovementId").Locator);
        Assert.Equal("FinanceMovement", MovementTable.Fields.Get("CancellationMovementId").Locator);
        SqlFilterDefs MovementFilters = new();
        MovementFilters.Add("CreatedBy").Value = UserName;
        MovementFilters.Add("DocumentCode").Value = Code;
        Assert.Equal(2, Movements.ListSelect(MovementList, MovementFilters));

        Assert.Equal(0, Balances.ListSelect("select * from (" + BalanceList.SqlText + ") Inquiry where 1 = 0"));
        Assert.Equal(0, Movements.ListSelect("select * from (" + MovementList.SqlText + ") Inquiry where 1 = 0"));
    }

    /// <summary>
    /// Sends the same serialized search as the remote editors.
    /// </summary>
    static RemoteResponse SearchSettlement(UserContext User, string Module, LocatorRequest Search)
    {
        RemoteRequest Request = new() { Id = Guid.NewGuid().ToString(), OperationName = "Locator.Execute" };
        Request["ModuleName"] = Module;
        Request["TableName"] = "PaymentSettlement";
        Request["ReferenceField"] = "FinanceMovementId";
        LocatorExecute.SetSearchParams(Request, Search);
        RemoteResponse Response = RemoteOperations.Execute(Json.Deserialize<RemoteRequest>(Json.Serialize(Request)), User);
        Assert.True(Response.IsSuccess, Response.ErrorText);
        return Response;
    }

    /// <summary>
    /// Browses posted invoices from a manually created payment, without a transformed settlement or key.
    /// </summary>
    [Theory]
    [InlineData("CustomerReceipt", "SupplierPayment")]
    [InlineData("SupplierPayment", "CustomerReceipt")]
    public void BrowsesManualSettlement(string Module, string Opposite)
    {
        DataModule Invoice = Module == "CustomerReceipt"
            ? OpenPostedInvoice(OpenPostedDelivery())
            : OpenPostedPurchaseInvoice(OpenPostedPurchaseDelivery());
        UserContext User = Invoice.UserContext;
        DataModule Payment = DataRegistry.CreateModule(Module, User);
        Payment.Insert();
        Payment.CurrentRow["PersonId"] = Invoice.CurrentRow["PersonId"];
        Payment.CurrentRow["CurrencyId"] = Invoice.CurrentRow["CurrencyId"];
        MemTable tblLines = Payment.GetTable("PaymentSettlement");
        DataRow Line = tblLines.NewRow();
        tblLines.Rows.Add(Line);
        LocatorDef Definition = DataRegistry.Locators.Get("PaymentSettlementFinanceMovement");
        RemoteRequest Info = new() { Id = Guid.NewGuid().ToString(), OperationName = "Locator.GetInfo" };
        Info["ModuleName"] = Module;
        Info["TableName"] = "PaymentSettlement";
        Info["ReferenceField"] = "FinanceMovementId";
        RemoteResponse Metadata = RemoteOperations.Execute(Info, User);
        Assert.True(Metadata.IsSuccess, Metadata.ErrorText);
        JsonLocatorDef Descriptor = Json.Deserialize<JsonLocatorDef>(Json.Serialize(Metadata["Locator"]));
        Assert.Equal(new[] { "PersonId", "CurrencyId" }, Descriptor.Parameters.Select(Item => Item.SourceField));
        foreach (JsonLocatorParameter Parameter in Descriptor.Parameters)
        {
            Assert.Equal(LocatorSourceScope.Master, Parameter.SourceScope);
        }
        LocatorContext Input = LocatorContext.FromRow(Definition, Line);
        Assert.Same(Payment.CurrentRow, Input.MasterRow);
        Assert.Equal(2, Input.Parameters.Count);
        Assert.Equal(Invoice.CurrentRow["PersonId"], Input.Parameters["PartnerId"]);
        Assert.Equal(Invoice.CurrentRow["CurrencyId"], Input.Parameters["CurrencyId"]);
        LocatorRequest Search = new() { Context = Input, IsMultiRow = true };
        LocatorResult Local = Locators.Execute(Definition, Search);
        using (MemTable tblMatches = Local.Table)
        {
            Assert.True(Local.HasSingleResult, Local.Message);
            Assert.Equal(Invoice.CurrentRow["Code"], tblMatches.Rows[0]["DocumentCode"]);
        }
        Assert.Equal("SingleResult", SearchSettlement(User, Module, Search)["Status"]);
        Assert.Equal("NoResult", SearchSettlement(User, Opposite, Search)["Status"]);
        Search.SearchTerm = Invoice.CurrentRow.Field<string>("Code");
        Search.SearchField = "DocumentCode";
        Assert.Equal("SingleResult", SearchSettlement(User, Module, Search)["Status"]);
        Assert.Equal("InvalidRequest", SearchSettlement(User, Module, new LocatorRequest())["Status"]);
        foreach (string Field in new[] { "PersonId", "CurrencyId" })
        {
            object Original = Payment.CurrentRow[Field];
            Payment.CurrentRow[Field] = "wrong";
            Assert.False(Input.Matches(Definition, Line));
            Search.Context = LocatorContext.FromRow(Definition, Line);
            Assert.Equal("NoResult", SearchSettlement(User, Module, Search)["Status"]);
            Payment.CurrentRow[Field] = DBNull.Value;
            Search.Context = LocatorContext.FromRow(Definition, Line);
            Assert.Equal("InvalidRequest", SearchSettlement(User, Module, Search)["Status"]);
            Payment.CurrentRow[Field] = Original;
        }
        foreach (string Name in new[] { "SourceModule", "ByKey", "Direction", "PartnerTradeType", "Row", "ConnectionName" })
        {
            RemoteRequest Forged = new() { Id = Guid.NewGuid().ToString(), OperationName = "Locator.Execute" };
            Forged["ModuleName"] = Module;
            Forged["TableName"] = "PaymentSettlement";
            Forged["ReferenceField"] = "FinanceMovementId";
            Forged["Parameters"] = new Dictionary<string, object>(Input.Parameters) { [Name] = 1 };
            Assert.False(RemoteOperations.Execute(Json.Deserialize<RemoteRequest>(Json.Serialize(Forged)), User).IsSuccess);
        }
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
        object MovementId = Settlement["FinanceMovementId"];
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
        LocatorRequest RemoteBrowse = new() { Context = LocatorContext.FromRow(Definition, (DataRow)Browse.Context.Params["Row"]) };
        Assert.Equal("SingleResult", SearchSettlement(Invoice.UserContext, "CustomerReceipt", RemoteBrowse)["Status"]);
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
where C.Code = 'EUR' and (A.IsActive is not null and A.IsActive <> 0) order by A.Code");
        Second.Commit(true);
        Assert.EndsWith("-000002", Second.Post());
        Assert.Equal("NoResult", SearchSettlement(Invoice.UserContext, "CustomerReceipt", RemoteBrowse)["Status"]);
        LocatorRequest Reload = new() { KeyValue = MovementId };
        Assert.Equal("SingleResult", SearchSettlement(Invoice.UserContext, "CustomerReceipt", Reload)["Status"]);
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

        CheckListReference(Invoice.UserContext, "CustomerReceipt", "CancellationPayment", "Payment");
        CheckListReference(Invoice.UserContext, "CustomerReceiptCancellation", "CancelledPayment", "Payment");
        CheckListReference(Invoice.UserContext, "FinanceMovement", "CancelledMovement", "FinanceMovement", "DocumentCode");
        CheckListReference(Invoice.UserContext, "FinanceMovement", "CancellationMovement", "FinanceMovement", "DocumentCode");
        CheckListReference(Invoice.UserContext, "FinanceBalance", "LastMovement", "FinanceMovement", "DocumentCode");
        CheckListReference(Invoice.UserContext, "JournalEntry", "CancelledDocument", "JournalEntry");
        CheckListReference(Invoice.UserContext, "JournalEntry", "CancellationDocument", "JournalEntry");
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
        LocatorRequest RemoteBrowse = new() { Context = LocatorContext.FromRow(Definition, (DataRow)Browse.Context.Params["Row"]) };
        Assert.Equal("SingleResult", SearchSettlement(Invoice.UserContext, "SupplierPayment", RemoteBrowse)["Status"]);
        LocatorResult Result = TypeStore.CreateInstance<Locator>(Definition.ClassName).Execute(Definition, Browse);
        Assert.Equal(LocatorResultStatus.SingleResult, Result.Status);
        using (MemTable tblResult = Result.Table)
        {
            Assert.Equal(23.9m, Convert.ToDecimal(tblResult.Rows[0]["OpenAmount"]));
        }

        PaymentDataModule Cancellation = Payment.CreateCancellation();
        PaymentDataModule Duplicate = Payment.CreateCancellation();
        Assert.Equal("SUP-HELIOS", Cancellation.CurrentRow.Field<string>("Person__Code"));
        Assert.Equal("Helios Supplies OE", Cancellation.CurrentRow.Field<string>("Person__Name"));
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
    /// Chooses an active warehouse within the selected company's warehouses.
    /// </summary>
    [Fact]
    public void DefaultsStockTradeWarehouseForTheActiveCompany()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        DataModule Default = DataRegistry.CreateModule("StockTrade", new UserContext(User));
        Default.Insert();
        object Main = fStore.SelectResult("select Id from Warehouse where Code = 'WH-000001'");
        Assert.Equal(Main, Default.CurrentRow["WarehouseId"]);
        Assert.Equal(DateTime.Today, Default.CurrentRow.Field<DateTime>("DocumentDate"));

        const string CompanyId = "test-company";
        fStore.ExecSql(@"
insert into Company (Id, Code, Name, TaxNumber)
values (:CompanyId, 'TEST-STOCK', 'Stock Test Company', '123456789')",
            new SqlParams().Add("CompanyId", CompanyId));
        fStore.ExecSql(@"
insert into Warehouse (Id, Code, Name, CompanyId, WarehouseTypeId)
values ('test-main', 'TEST-Z', 'Stock Test Main', :CompanyId, :MainType),
       ('test-store-b', 'TEST-B', 'Stock Test Store B', :CompanyId, :StoreType),
       ('test-store-a', 'TEST-A', 'Stock Test Store A', :CompanyId, :StoreType)",
            new SqlParams().Add("CompanyId", CompanyId).Add("MainType", (int)WarehouseType.Main)
                .Add("StoreType", (int)WarehouseType.Store));

        UserContext Context = new(User) { CompanyId = CompanyId };
        DataModule Preferred = DataRegistry.CreateModule("StockTrade", Context);
        Preferred.Insert();
        Assert.Equal("test-main", Preferred.CurrentRow["WarehouseId"]);

        fStore.ExecSql("update Warehouse set IsActive = 0 where Id = 'test-main'");
        DataModule Fallback = DataRegistry.CreateModule("StockTrade", Context);
        Fallback.Insert();
        Assert.Equal("test-store-a", Fallback.CurrentRow["WarehouseId"]);

        fStore.ExecSql("update Warehouse set IsActive = 0 where CompanyId = :CompanyId",
            new SqlParams().Add("CompanyId", CompanyId));
        DataModule Empty = DataRegistry.CreateModule("StockTrade", Context);
        Empty.Insert();
        Assert.True(Empty.CurrentRow.IsNull("WarehouseId"));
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
        string TransferCode = Transfer.Post();
        Assert.StartsWith("STK-", TransferCode);
        Assert.True(Transfer.Edit(TransferId));
        Assert.Equal(112m, Transfer.CurrentRow.Field<decimal>("TotalCostAmount"));
        Assert.Equal(290m, GetBeansBalance(Main));
        Assert.Equal(50m, GetBeansBalance(Retail));
        DataModule Movements = DataRegistry.CreateModule("StockMovement", Transfer.UserContext);
        TableDef MovementTable = Movements.ModuleDef.Table;
        Assert.Equal(nameof(TradeType), MovementTable.Fields.Get("TradeTypeId").LookupSource);
        Assert.Equal("DocumentType", MovementTable.Fields.Get("DocumentTypeId").LookupSource);
        Assert.Equal(DbConfig.SysAppUserTableName, MovementTable.Fields.Get("CreatedBy").LookupSource);
        SqlFilterDefs Filters = new();
        Filters.Add("CreatedBy").Value = User.UserName;
        Filters.Add("DocumentCode").Value = TransferCode;
        Assert.Equal(2, Movements.ListSelect(Movements.ModuleDef.SelectList[0], Filters));
        Assert.All(Movements.ListTable.Rows.Cast<DataRow>(), Row =>
        {
            Assert.Equal(User.UserName, Row.Field<string>("CreatedBy"));
            Assert.Equal(nameof(TradeType.Warehouse), Row.Field<string>("TradeType"));
        });

        StockTradeDataModule Receipt = CreateStockDraft(User, StockTradeOperation.Receipt, Retail, 2m, 30m);
        Receipt.Commit(true);
        Receipt.Post();

        StockTradeDataModule Cancellation = Transfer.CreateCancellation();
        StockTradeDataModule Duplicate = Transfer.CreateCancellation();
        Assert.Equal(Retail, Cancellation.CurrentRow["WarehouseId"]);
        Assert.Equal(Main, Cancellation.CurrentRow["ToWarehouseId"]);
        DataRow CancellationLine = Assert.Single(Cancellation.GetTable("StockTradeLine").Rows.Cast<DataRow>());
        Assert.Equal("000002", CancellationLine.Field<string>("ProductCode"));
        Assert.Equal("Espresso Beans", CancellationLine.Field<string>("ProductName"));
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

        CheckListReference(Transfer.UserContext, "StockTrade", "CancelsStockTrade", "StockTrade");
        CheckListReference(Transfer.UserContext, "StockTrade", "CancelledByStockTrade", "StockTrade");
        CheckListReference(Transfer.UserContext, "StockBalance", "LastMovement", "StockMovement", "DocumentCode");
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

        StockTradeDataModule Cancellation = Issue.CreateCancellation();
        Cancellation.Commit(true);
        string CancellationCode = Cancellation.Post();
        Assert.True(Issue.Edit(IssueId));
        Assert.Equal(TradeStatus.Cancelled, Issue.Status);
        Assert.Equal(310m, GetBeansBalance(Main));
        Assert.Equal(3, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'StockTrade'", 0));
        DataRow Movement = fStore.SelectResults(@"
select Direction, PrimaryQuantity, CostAmount from StockMovement where DocumentCode = :Code",
            new SqlParams().Add("Code", CancellationCode));
        Assert.Equal(1, Convert.ToInt32(Movement["Direction"]));
        Assert.Equal(5m, Convert.ToDecimal(Movement["PrimaryQuantity"]));
        Assert.Equal(56.613m, Convert.ToDecimal(Movement["CostAmount"]));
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
    /// Lists warehouse balances, movements and reservations with their product and warehouse details.
    /// </summary>
    [Fact]
    public void ListsStockInquiriesWithProductAndWarehouseDetails()
    {
        SalesOrderDataModule Order = (SalesOrderDataModule)OpenSampleOrder();
        object OrderId = Order.Id;
        Order.Post();

        // The inquiry reads reservations written by other workflows or imported data.
        fStore.ExecSql(@"
insert into StockReservation
    (Id, ProductId, WarehouseId, ReservedQuantity, SourceModule, SourceTable, SourceId, SourceLineId, CreatedAt)
select L.Id, L.ProductId, coalesce(L.WarehouseId, T.WarehouseId), L.Quantity,
       'SalesOrder', 'Trade', T.Id, L.Id, T.TradeDate
from TradeLine L
join Trade T on T.Id = L.TradeId
where T.Id = :Id", new SqlParams().Add("Id", OrderId));

        foreach (string Name in new[] { "StockBalance", "StockMovement", "StockReservation" })
        {
            DataModule Inquiry = DataRegistry.CreateModule(Name, Order.UserContext);
            SelectDef List = Inquiry.ModuleDef.SelectList[0];
            int Count = Inquiry.ListSelect(List);

            Assert.True(Count > 0, Name);
            Assert.Equal(fStore.IntegerResult("select count(*) from " + Name, 0), Count);
            Assert.All(Inquiry.ListTable.Rows.Cast<DataRow>(), Row =>
            {
                Assert.False(string.IsNullOrWhiteSpace(Row.Field<string>("Product__Code")));
                Assert.False(string.IsNullOrWhiteSpace(Row.Field<string>("Warehouse__Code")));
            });

            Assert.Equal(0, Inquiry.ListSelect("select * from (" + List.SqlText + ") Inquiry where 1 = 0"));
            Assert.Equal(typeof(string), Inquiry.ListTable.Columns["Product__Name"].DataType);
        }
    }

    /// <summary>
    /// A restored count accepts the primary unit or supplies it when missing.
    /// </summary>
    [Theory]
    [InlineData("primary")]
    [InlineData("missing")]
    [InlineData("secondary")]
    public void ValidatesRestoredStockCountUnit(string Unit)
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        UserContext Context = new(User);
        StockCountDataModule Client = (StockCountDataModule)DataRegistry.CreateModule("StockCount", Context);
        Client.Insert();
        DataRow Line = AddStockCountLine(Client, "Coffee Machine", 5m);
        object Primary = Line["UnitOfMeasureId"];
        object Secondary = GetCaseUnit(Line["ProductId"]);
        Assert.NotEqual(Primary, Secondary);
        JsonDataModule Draft = Client.JsonInitialize();
        JsonDataTable Lines = Draft.Tables.Single(Table => Table.Name == "StockCountLine");
        int UnitIndex = Lines.Columns.FindIndex(Column => Column.Name == "UnitOfMeasureId");
        Assert.Single(Lines.Rows).Data[UnitIndex] = Unit switch
        {
            "primary" => Primary,
            "secondary" => Secondary,
            _ => null
        };
        DataModule Server = DataRegistry.CreateModule("StockCount", Context);
        JsonDataModule Restored = Json.Deserialize<JsonDataModule>(Json.Serialize(Draft));
        if (Unit == "secondary")
        {
            InvalidOperationException Error = Assert.Throws<InvalidOperationException>(() => Server.JsonCommit(Restored));
            Assert.Contains("primary unit", Error.Message);
            Assert.Equal(0, fStore.IntegerResult("select count(*) from StockCount", 0));
            Assert.Equal(0, fStore.IntegerResult("select count(*) from StockCountLine", 0));
            return;
        }

        Server.JsonCommit(Restored);
        DataRow Saved = fStore.SelectResults("select UnitOfMeasureId, CountedQuantity, SystemQuantity from StockCountLine");
        Assert.Equal(Primary, Saved["UnitOfMeasureId"]);
        Assert.Equal(5m, Convert.ToDecimal(Saved["CountedQuantity"]));
        Assert.Equal(100m, Convert.ToDecimal(Saved["SystemQuantity"]));
    }

    /// <summary>
    /// Prevents a previously saved count in cases from changing the balance in pieces.
    /// </summary>
    [Fact]
    public void RejectsStoredSecondaryUnitBeforePostingStockCount()
    {
        AppUser User = CreateFirstUser();
        SampleData.Load(fConnection, User.Id);
        StockCountDataModule Count = (StockCountDataModule)DataRegistry.CreateModule("StockCount", new UserContext(User));
        Count.Insert();
        DataRow Line = AddStockCountLine(Count, "Coffee Machine", 5m);
        object ProductId = Line["ProductId"];
        object WarehouseId = Count.CurrentRow["WarehouseId"];
        Count.Commit(true);
        object Id = Count.Id;
        fStore.ExecSql("update StockCountLine set UnitOfMeasureId = :Unit where StockCountId = :Id",
            new SqlParams().Add("Unit", GetCaseUnit(ProductId)).Add("Id", Id));
        Assert.True(Count.Edit(Id));
        Assert.Contains("primary unit", Assert.Throws<InvalidOperationException>(() => Count.Post()).Message);
        Assert.Equal(100m, Convert.ToDecimal(fStore.SelectResult(@"
select PrimaryQuantity from StockBalance
where ProductId = :Product and WarehouseId = :Warehouse", null,
            new SqlParams().Add("Product", ProductId).Add("Warehouse", WarehouseId))));
        Assert.Equal(0, fStore.IntegerResult("select count(*) from StockMovement where SourceModule = 'StockCount'", 0));
        Assert.Equal(1, fStore.IntegerResult("select NextNumber from SYS_NUMBER_SERIES where Code = 'StockCount'", 0));
        Assert.True(Count.Edit(Id));
        Assert.Equal(TradeStatus.Draft, Count.Status);
    }

    /// <summary>
    /// Returns the sample product's alternate unit of twelve pieces.
    /// </summary>
    object GetCaseUnit(object ProductId)
    {
        object Unit = fStore.SelectResult("select UnitId from ProductUnitOfMeasure where ProductId = :Id and Ratio = 12",
            null, new SqlParams().Add("Id", ProductId));
        Assert.NotNull(Unit);
        return Unit;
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
            Assert.Equal($"{Second}: Stock changed after the count was entered. Expected {Original}, current {Original + 1m}.",
                Assert.Throws<InvalidOperationException>(() => Count.Post()).Message);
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
