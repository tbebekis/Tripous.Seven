namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    /// <summary>
    /// Creates a payment draft and settlement line for the remaining invoice amount.
    /// </summary>
    protected PaymentDataModule CreateInvoicePayment(string ModuleName)
    {
        DataRow Movement = CanSettleInvoice ? GetFinanceMovement() : null;
        decimal OpenAmount = Movement == null ? 0m : PaymentDataModule.GetOpenAmount(Store, Movement);
        if (OpenAmount <= 0m)
        {
            throw new InvalidOperationException("The posted invoice has no open amount to settle.");
        }

        PaymentDataModule Payment = (PaymentDataModule)DataRegistry.Modules.Get(ModuleName).Create(UserContext);
        Payment.Insert();
        Payment.CurrentRow["PersonId"] = CurrentRow["PersonId"];
        string Partner = TradeType == (int)MiniErp.Common.TradeType.Purchases ? "Supplier" : "Customer";
        Payment.CurrentRow["Person__Code"] = CurrentRow[$"{Partner}__Code"];
        Payment.CurrentRow["Person__Name"] = CurrentRow[$"{Partner}__Name"];
        Payment.CurrentRow["CurrencyId"] = CurrentRow["CurrencyId"];
        DataRow Bank = Payment.FindDefaultBankAccount(CurrentRow.Field<string>("CurrencyId"));
        Payment.CurrentRow["CompanyBankAccountId"] = Bank?["Id"] ?? DBNull.Value;
        Payment.CurrentRow["ExchangeRate"] = CurrentRow["ExchangeRate"];
        Payment.CurrentRow["ExternalRef"] = CurrentRow["Code"];
        Payment.CurrentRow["Amount"] = OpenAmount;
        MemTable tblSettlements = Payment.GetTable("PaymentSettlement");
        DataRow Settlement = tblSettlements.NewRow();
        Settlement["FinanceMovementId"] = Movement["Id"];
        Settlement["FinanceMovement__DocumentCode"] = Movement["DocumentCode"];
        Settlement["Amount"] = OpenAmount;
        tblSettlements.Rows.Add(Settlement);
        return Payment;
    }

    /// <summary>
    /// Indicates whether the invoice has an open amount to settle.
    /// </summary>
    protected bool HasOpenInvoiceAmount => CanSettleInvoice && GetFinanceMovement() is DataRow Movement &&
        PaymentDataModule.GetOpenAmount(Store, Movement) > 0m;

    /// <summary>
    /// Finds the current posted invoice movement eligible for settlement.
    /// </summary>
    DataRow GetFinanceMovement()
    {
        return Store.SelectResults(@"
select M.* from FinanceMovement M
join Trade T on T.Id = M.SourceId
where M.SourceTable = 'Trade' and T.Id = :Id and T.TradeStatusId = :Status and (T.IsCancelled is null or T.IsCancelled = 0)
  and M.PersonId = :PersonId and M.TradeTypeId = :TradeType and M.CancellationMovementId is null",
            new SqlParams().Add("Id", Id).Add("Status", (int)TradeStatus.Posted)
                .Add("PersonId", CurrentRow["PersonId"]).Add("TradeType", TradeType));
    }

    /// <summary>
    /// Indicates whether the loaded invoice can be settled.
    /// </summary>
    bool CanSettleInvoice => Status == TradeStatus.Posted && !HasChanges() && !Sys.ToBoolean(CurrentRow["IsCancelled"]);
}
