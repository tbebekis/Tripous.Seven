namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    // ● public
    /// <summary>
    /// Registers locators for this version.
    /// </summary>
    public override void RegisterLocators()
    {
        LocatorDef Locator = DataRegistry.AddLocator("PaymentSettlementFinanceMovement");
        Locator.ClassName = typeof(PaymentSettlementFinanceMovementLocator).FullName;
        Locator.Source = $@"
select M.Id, M.DocumentCode, M.DocumentDate, M.Amount, M.Amount - coalesce(S.Paid, 0) as OpenAmount
from FinanceMovement M
left join (
    select S.FinanceMovementId, sum(S.Amount) as Paid
    from PaymentSettlement S join Payment P on P.Id = S.PaymentId
    where P.StatusId = {(int)TradeStatus.Posted} and P.IsCancelled = 0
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
}
