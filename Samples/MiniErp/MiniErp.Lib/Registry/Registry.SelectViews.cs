namespace MiniErp.Lib;

static public partial class Registry
{
    // ● private
    /// <summary>
    /// Registers the standalone sales and purchase views.
    /// </summary>
    static void RegisterSelectViews()
    {
        TypeStore.Register(typeof(InvoiceByMonthView));
        RegisterInvoiceView("SalesByCustomer", "Sales by Customer", "SalesInvoice", false);
        RegisterInvoiceView("SalesByMonth", "Sales by Month", "SalesInvoice", true);
        RegisterInvoiceView("PurchasesBySupplier", "Purchases by Supplier", "PurchaseInvoice", false);
        RegisterInvoiceView("PurchasesByMonth", "Purchases by Month", "PurchaseInvoice", true);
    }
    /// <summary>
    /// Registers an invoice view by trading partner or month, with amounts kept by currency.
    /// </summary>
    static void RegisterInvoiceView(string Name, string Title, string Module, bool ByMonth)
    {
        if (DataRegistry.SelectViews.Find(Name) != null)
        {
            return;
        }

        string Columns = ByMonth
            ? "T.TradeDate as InvoiceDate, C.Code as CurrencyCode, T.NetAmount, T.TaxAmount, T.TotalAmount"
            : @"P.Code as PartnerCode, P.Name as PartnerName, C.Code as CurrencyCode,
                count(*) as DocumentCount, round(sum(T.NetAmount), 4) as NetAmount,
                round(sum(T.TaxAmount), 4) as TaxAmount,
                cast(round(sum(T.TotalAmount), 4) as decimal(28, 4)) as TotalAmount";
        string GroupBy = ByMonth ? "" : "group by P.Code, P.Name, C.Code";
        string SqlText = $@"
                select {Columns}
                from Trade T
                join DocumentType D on D.Id = T.DocumentTypeId
                join Person P on P.Id = T.PersonId
                join Currency C on C.Id = T.CurrencyId
                where D.ModuleName = '{Module}' and T.TradeStatusId = {(int)TradeStatus.Posted}
                    and (T.IsCancelled is null or T.IsCancelled = 0)
                {GroupBy}";
        SelectViewDef View = DataRegistry.AddSelectView(Name, SqlText, TitleKey: Title,
            ClassName: ByMonth ? typeof(InvoiceByMonthView).FullName : null);
        SelectDef Select = View.Select;
        Select.AddFilter("CurrencyCode", ConditionOp: ConditionOp.Equal, TitleKey: "Currency");
        if (ByMonth)
        {
            Select.AddFilter("FromDate", "InvoiceDate", DataFieldType.Date, ConditionOp: ConditionOp.GreaterOrEqual, TitleKey: "From date");
            Select.AddFilter("ToDate", "InvoiceDate", DataFieldType.Date, ConditionOp: ConditionOp.LessOrEqual, TitleKey: "To date");
        }
        else
        {
            Select.AddFilter("PartnerCode", ConditionOp: ConditionOp.Contains, TitleKey: "Code");
            Select.AddFilter("PartnerName", ConditionOp: ConditionOp.Contains, TitleKey: "Name");
            Select.AddFilter("TotalAmount", FilterDataType: DataFieldType.Decimal,
                ConditionOp: ConditionOp.GreaterOrEqual, TitleKey: "Minimum total");
        }
    }
}
