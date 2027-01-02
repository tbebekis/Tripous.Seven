namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers locators for this version.
    /// </summary>
    public override void RegisterLocators()
    {
        RegisterDocumentLocator("Trade", "Code", "SalesOrder");
        RegisterDocumentLocator("Payment", "Code", "CustomerReceipt");
        RegisterDocumentLocator("StockTrade", "Code", "StockTrade");
        RegisterDocumentLocator("StockCount", "Code", "StockCount");
        RegisterDocumentLocator("JournalEntry", "Code", "JournalEntry");
        RegisterDocumentLocator("FinanceMovement", "DocumentCode", "FinanceMovement");
        RegisterDocumentLocator("StockMovement", "DocumentCode", "StockMovement", LocatorActions.ShowList | LocatorActions.View);

        LocatorDef Person = DataRegistry.AddLocator("Person");
        Person.Source = @"
select Id, Code, Name
from Person
where (IsActive is not null and IsActive <> 0)";
        Person.KeyField = "Id";
        Person.Form = "Person";
        Person.Add("Id", DataFieldType.String);
        Person.Add("Code", DataFieldType.String);
        Person.Add("Name", DataFieldType.String);
        Person.AddResultFields("Id", "Code", "Name");
        Person.AddSearchFields("Code", "Name");

        LocatorDef TradeLine = DataRegistry.AddLocator("TradeLine");
        TradeLine.Source = "select Id, ProductCode, ProductName, UnitOfMeasureName from TradeLine";
        TradeLine.KeyField = "Id";
        TradeLine.Add("Id", DataFieldType.String);
        TradeLine.Add("ProductCode", DataFieldType.String);
        TradeLine.Add("ProductName", DataFieldType.String);
        TradeLine.Add("UnitOfMeasureName", DataFieldType.String);
        TradeLine.AddResultFields("Id", "ProductCode", "ProductName", "UnitOfMeasureName");
        TradeLine.AddSearchFields("ProductCode", "ProductName");

        LocatorDef Locator = DataRegistry.AddLocator("PaymentSettlementFinanceMovement");
        Locator.ClassName = typeof(PaymentSettlementFinanceMovementLocator).FullName;
        Locator.AddParameter("PartnerId", DataFieldType.String, "PersonId").SourceScope = LocatorSourceScope.Master;
        Locator.AddParameter("CurrencyId", DataFieldType.String, "CurrencyId").SourceScope = LocatorSourceScope.Master;
        Locator.Source = $@"
select M.Id, M.DocumentCode, M.DocumentDate, M.Amount, M.Amount - coalesce(S.Paid, 0) as OpenAmount
from FinanceMovement M
left join (
    select S.FinanceMovementId, sum(S.Amount) as Paid
    from PaymentSettlement S join Payment P on P.Id = S.PaymentId
    where P.StatusId = {(int)TradeStatus.Posted} and (P.IsCancelled is null or P.IsCancelled = 0)
    group by S.FinanceMovementId
) S on S.FinanceMovementId = M.Id
where :ByKey = 1 or (
    M.SourceTable = 'Trade' and M.TradeTypeId = :PartnerTradeType and M.Direction = :Direction
    and M.PersonId = :PartnerId and M.CurrencyId = :CurrencyId and M.CancellationMovementId is null
    and M.Amount > coalesce(S.Paid, 0)
)";
        Locator.KeyField = "Id";
        Locator.Add("Id", DataFieldType.String);
        Locator.Add("DocumentCode", DataFieldType.String);
        Locator.Add("DocumentDate", DataFieldType.Date);
        Locator.Add("Amount", DataFieldType.Decimal);
        Locator.Add("OpenAmount", DataFieldType.Decimal);
        Locator.AddResultFields("Id", "DocumentCode", "DocumentDate", "Amount", "OpenAmount");
        Locator.AddSearchFields("DocumentCode");
    }

    /// <summary>
    /// Registers a document reference searched by its code.
    /// </summary>
    static void RegisterDocumentLocator(string Table, string CodeField, string Form, LocatorActions AllowedActions = LocatorActions.All)
    {
        LocatorDef Locator = DataRegistry.AddLocator(Table);
        Locator.Source = $"select Id, {CodeField} from {Table}";
        Locator.KeyField = "Id";
        Locator.Form = Form;
        Locator.AllowedActions = AllowedActions;
        Locator.Add("Id", DataFieldType.String);
        Locator.Add(CodeField, DataFieldType.String);
        Locator.AddResultFields("Id", CodeField);
        Locator.AddSearchFields(CodeField);
    }
}
