namespace MiniErp.Lib;

/// <summary>
/// Loads the tables used by the MiniErp dashboard.
/// </summary>
public sealed class AppDashboard : DashboardBase
{
    // ● private
    /// <summary>
    /// Adds the amounts by currency for a metric, with a zero for an empty result.
    /// </summary>
    static void AddMetric(DataTable tblMetrics, string Name, DataRow[] Rows, string AmountField)
    {
        if (Rows.Length == 0)
        {
            tblMetrics.Rows.Add(Name, "", 0m);
        }
        foreach (DataRow Row in Rows)
        {
            tblMetrics.Rows.Add(Name, Row["CurrencyCode"], Convert.ToDecimal(Row[AmountField], CultureInfo.InvariantCulture));
        }
    }
    /// <summary>
    /// Loads the top trading partners independently for each currency.
    /// </summary>
    static void AddRankedTable(SqlStore Store, List<DataTable> Tables, string Name, string ViewName, int Limit)
    {
        string Sql = DataRegistry.SelectViews.Get(ViewName).Select.SqlText;
        // Keep each currency ranked independently so unlike amounts are never compared.
        AddTable(Store, Tables, Name, $@"
            select Ranked.PartnerCode, Ranked.PartnerName, Ranked.CurrencyCode, Ranked.DocumentCount, Ranked.TotalAmount
            from (
                select X.*, row_number() over (partition by X.CurrencyCode order by X.TotalAmount desc, X.PartnerCode) as RankNumber
                from ({Sql}) X
            ) Ranked
            where Ranked.RankNumber <= {Limit}
            order by Ranked.CurrencyCode, Ranked.RankNumber");
    }
    /// <summary>
    /// Loads a query result and adds it to the dashboard tables.
    /// </summary>
    static void AddTable(SqlStore Store, List<DataTable> Tables, string Name, string Sql)
    {
        DataTable tbl = Store.Select(Sql);
        tbl.TableName = Name;
        Tables.Add(tbl);
    }

    // ● public
    /// <summary>
    /// Returns dashboard metrics, ranked trading partners, stock and financial tables.
    /// </summary>
    public override IReadOnlyList<DataTable> Load()
    {
        SqlStore Store = SqlStores.CreateDefaultSqlStore();
        List<DataTable> Tables = [];
        try
        {
            AddTable(Store, Tables, "InvoiceTotals", $@"
                select D.ModuleName as DocumentType, C.Code as CurrencyCode,
                    count(*) as DocumentCount, round(sum(T.TotalAmount), 4) as TotalAmount
                from Trade T
                join DocumentType D on D.Id = T.DocumentTypeId
                join Currency C on C.Id = T.CurrencyId
                where D.ModuleName in ('SalesInvoice', 'PurchaseInvoice')
                    and T.TradeStatusId = {(int)TradeStatus.Posted} and (T.IsCancelled is null or T.IsCancelled = 0)
                group by D.ModuleName, C.Code
                order by D.ModuleName, C.Code");
            AddTable(Store, Tables, "StockValue", @"
                select W.Code as WarehouseCode, W.Name as WarehouseName,
                    round(sum(B.TotalCostAmount), 4) as StockValue
                from StockBalance B
                join Warehouse W on W.Id = B.WarehouseId
                group by W.Code, W.Name
                order by W.Code");
            AddTable(Store, Tables, "FinanceBalances", @"
                select B.TradeTypeId, C.Code as CurrencyCode, round(sum(B.Balance), 4) as Balance
                from FinanceBalance B
                join Currency C on C.Id = B.CurrencyId
                group by B.TradeTypeId, C.Code
                order by B.TradeTypeId, C.Code");
            AddRankedTable(Store, Tables, "TopCustomers", "SalesByCustomer", 10);
            AddRankedTable(Store, Tables, "TopSuppliers", "PurchasesBySupplier", 10);
            AddTable(Store, Tables, "StockSnapshot", Db.GetDefaultConnectionInfo().GetSqlProvider().ApplyRowLimit(@"
                select P.Code as ProductCode, P.Name as ProductName, W.Code as WarehouseCode,
                    W.Name as WarehouseName, B.PrimaryQuantity, B.TotalCostAmount
                from StockBalance B
                join Product P on P.Id = B.ProductId
                join Warehouse W on W.Id = B.WarehouseId
                order by B.TotalCostAmount desc, P.Code, W.Code", 20));

            DataTable tblMetrics = new("Metrics");
            Tables.Add(tblMetrics);
            tblMetrics.Columns.Add("Metric", typeof(string));
            tblMetrics.Columns.Add("Currency", typeof(string));
            tblMetrics.Columns.Add("Amount", typeof(decimal));
            AddMetric(tblMetrics, "Sales", Tables[0].Select("DocumentType = 'SalesInvoice'"), "TotalAmount");
            AddMetric(tblMetrics, "Purchases", Tables[0].Select("DocumentType = 'PurchaseInvoice'"), "TotalAmount");
            tblMetrics.Rows.Add("Stock Value", "", Tables[1].Rows.Cast<DataRow>()
                .Sum(Row => Convert.ToDecimal(Row["StockValue"], CultureInfo.InvariantCulture)));

            using (DataTable tblFinance = Store.Select($@"
                select X.Metric, X.CurrencyCode, round(sum(X.Balance), 4) as Balance
                from (
                    select case
                        when B.PersonId is not null and B.TradeTypeId = {(int)TradeType.Sales} then 'Receivables'
                        when B.PersonId is not null and B.TradeTypeId = {(int)TradeType.Purchases} then 'Payables'
                        when B.PersonId is null and (B.CashAccountId is not null or B.CompanyBankAccountId is not null)
                            then 'Cash / Bank'
                        end as Metric, C.Code as CurrencyCode, B.Balance
                    from FinanceBalance B join Currency C on C.Id = B.CurrencyId
                ) X
                where X.Metric is not null
                group by X.Metric, X.CurrencyCode
                order by X.CurrencyCode"))
            {
                AddMetric(tblMetrics, "Receivables", tblFinance.Select("Metric = 'Receivables'"), "Balance");
                AddMetric(tblMetrics, "Payables", tblFinance.Select("Metric = 'Payables'"), "Balance");
                AddMetric(tblMetrics, "Cash / Bank", tblFinance.Select("Metric = 'Cash / Bank'"), "Balance");
            }

            tblMetrics.AcceptChanges();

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
