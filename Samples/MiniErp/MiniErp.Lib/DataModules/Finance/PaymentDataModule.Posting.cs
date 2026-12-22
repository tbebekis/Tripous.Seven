namespace MiniErp.Lib;

public sealed partial class PaymentDataModule
{
    /// <summary>
    /// Rechecks the payment or cancellation and posts its financial effects in the same transaction.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        CheckHeader();
        int Direction = IsCancellation ? -SettlementDirection : SettlementDirection;
        if (!Sys.ToBoolean(DocumentType["AffectsFinancial"]) || !Sys.ToBoolean(DocumentType["AffectsAccounting"])
            || Sys.ToBoolean(DocumentType["IsCancellation"]) != IsCancellation
            || Convert.ToInt32(DocumentType["FinancialDirection"]) != Direction || Convert.ToInt32(DocumentType["AccountingDirection"]) != Direction)
        {
            throw new InvalidOperationException("The payment type has incompatible finance or accounting effects.");
        }

        object PersonId = CurrentRow["PersonId"];
        if (LockRow(Transaction, "Person", PersonId) == null)
        {
            throw new InvalidOperationException("The payment partner does not exist.");
        }
        DataRow SourcePayment = IsCancellation ? LockSourcePayment(Transaction, DocumentType) : null;
        foreach (DataRow Settlement in GetSettlements().OrderBy(Line => Line.Field<string>("FinanceMovementId"), StringComparer.Ordinal))
        {
            CheckSettlement(Settlement, LockRow(Transaction, "FinanceMovement", Settlement["FinanceMovementId"]), Transaction);
        }

        bool IsCash = !CurrentRow.IsNull("CashAccountId");
        string AccountTable = IsCash ? "CashAccount" : "CompanyBankAccount";
        string AccountField = AccountTable + "Id";
        object AccountId = CurrentRow[AccountField];
        DataRow Account = LockRow(Transaction, AccountTable, AccountId);
        if (Account == null || (!IsCancellation && !Sys.ToBoolean(Account["IsActive"])) ||
            !Equals(Account["CurrencyId"], CurrentRow["CurrencyId"]))
        {
            throw new InvalidOperationException("Select an active receiving account in the receipt currency.");
        }

        string PersonMovement = PostMovement(Transaction, Code, "PersonId", PersonId, PartnerTradeType, -Direction);
        string AccountMovement = PostMovement(Transaction, Code, AccountField, AccountId, TradeType.Financial, Direction);
        string Journal = PostJournal(Transaction, Code, IsCash ? "10-1000" : "10-2000", Direction);
        if (SourcePayment != null)
        {
            ReverseSourcePayment(Transaction, SourcePayment["Id"], PersonMovement, AccountMovement, Journal);
        }
    }

    /// <summary>
    /// Records a payment movement and updates its owner balance.
    /// </summary>
    string PostMovement(DbTransaction Transaction, string Code, string OwnerField, object OwnerId, TradeType Kind, int Direction)
    {
        DataTableDef.ValidateIdentifier(OwnerField);
        string MovementId = Guid.NewGuid().ToString("D");
        DateTime Date = DateTime.Today;
        decimal Amount = RoundAmount(CurrentRow.Field<decimal>("Amount"));
        object CurrencyId = CurrentRow["CurrencyId"];
        Store.ExecSql(Transaction, $@"
insert into FinanceMovement
    (Id, TradeTypeId, DocumentTypeId, DocumentCode, {OwnerField}, CurrencyId, ExchangeRate,
     MovementDate, DocumentDate, Direction, Amount, SourceModule, SourceTable, SourceId, Remarks, CreatedAt, CreatedBy)
values
    (:Id, :TradeTypeId, :DocumentTypeId, :Code, :OwnerId, :CurrencyId, :Rate,
     :Date, :DocumentDate, :Direction, :Amount, :Module, 'Payment', :SourceId, :Remarks, :Now, :User)",
            new SqlParams().Add("Id", MovementId).Add("TradeTypeId", (int)Kind).Add("DocumentTypeId", CurrentRow["DocumentTypeId"])
                .Add("Code", Code).Add("OwnerId", OwnerId).Add("CurrencyId", CurrencyId).Add("Rate", CurrentRow["ExchangeRate"])
                .Add("Date", Date).Add("DocumentDate", CurrentRow["PaymentDate"]).Add("Direction", Direction).Add("Amount", Amount)
                .Add("Module", ModuleDef.Name).Add("SourceId", Id).Add("Remarks", $"Generated from {Code}")
                .Add("Now", DateTime.UtcNow).Add("User", CurrentUserId));

        SqlParams Key = new SqlParams().Add("Kind", (int)Kind).Add("CurrencyId", CurrencyId).Add("OwnerId", OwnerId);
        object BalanceId = Store.SelectResult(Transaction, $@"
select Id from FinanceBalance
where TradeTypeId = :Kind and CurrencyId = :CurrencyId and {OwnerField} = :OwnerId", null, Key);
        decimal SignedAmount = RoundAmount(Direction * Amount);
        DataRow Balance = Sys.IsNull(BalanceId) ? null : LockRow(Transaction, "FinanceBalance", BalanceId);
        if (Balance == null)
        {
            Store.ExecSql(Transaction, $@"
insert into FinanceBalance (Id, TradeTypeId, CurrencyId, {OwnerField}, Balance, LastMovementDate, LastMovementId)
values (:Id, :Kind, :CurrencyId, :OwnerId, :Balance, :Date, :MovementId)", Key
                .Add("Id", Guid.NewGuid().ToString("D")).Add("Balance", SignedAmount).Add("Date", Date).Add("MovementId", MovementId));
        }
        else
        {
            Store.ExecSql(Transaction, @"
update FinanceBalance set Balance = :Balance, LastMovementDate = :Date, LastMovementId = :MovementId
where Id = :Id", new SqlParams().Add("Id", BalanceId).Add("Balance", RoundAmount(Convert.ToDecimal(Balance["Balance"]) + SignedAmount))
                .Add("Date", Date).Add("MovementId", MovementId));
        }
        return MovementId;
    }

    /// <summary>
    /// Posts the receipt journal or its reversal.
    /// </summary>
    string PostJournal(DbTransaction Transaction, string Code, string CashBankAccountCode, int Direction)
    {
        string EntryId = Guid.NewGuid().ToString("D");
        decimal Amount = CurrentRow.Field<decimal>("Amount");
        DateTime Now = DateTime.UtcNow;
        Store.ExecSql(Transaction, @"
insert into JournalEntry
    (Id, Code, EntryDate, StatusId, TotalDebit, TotalCredit, SourceModule, SourceTable, SourceId,
     DocumentTypeId, DocumentCode, DocumentDate, TradeTypeId, Remarks, IsLocked, CreatedAt, CreatedBy, PostedAt, PostedBy)
values
    (:Id, :EntryCode, :EntryDate, :StatusId, :Amount, :Amount, :Module, 'Payment', :SourceId,
     :DocumentTypeId, :Code, :DocumentDate, :TradeTypeId, :Remarks, 1, :Now, :User, :Now, :User)",
            new SqlParams().Add("Id", EntryId).Add("EntryCode", $"JE-{Code}").Add("EntryDate", DateTime.Today)
                .Add("StatusId", (int)TradeStatus.Posted).Add("Amount", Amount).Add("Module", ModuleDef.Name).Add("SourceId", Id)
                .Add("DocumentTypeId", CurrentRow["DocumentTypeId"]).Add("Code", Code).Add("DocumentDate", CurrentRow["PaymentDate"])
                .Add("TradeTypeId", (int)TradeType.Financial).Add("Remarks", $"Generated from {Code}").Add("Now", Now).Add("User", CurrentUserId));
        string PartnerAccount = IsSupplierPayment ? "20-1000" : "10-3000";
        if (Direction == 1)
        {
            string CashRemark = IsCancellation ? "Cash or bank reversal" : "Payment received";
            string PartnerRemark = IsCancellation ? "Supplier payment cancellation" : "Customer receivable settlement";
            InsertJournalLine(Transaction, EntryId, Code, 10, CashBankAccountCode, Amount, 0m, CashRemark);
            InsertJournalLine(Transaction, EntryId, Code, 20, PartnerAccount, 0m, Amount, PartnerRemark);
        }
        else
        {
            string PartnerRemark = IsCancellation ? "Customer receipt cancellation" : "Supplier payable settlement";
            string CashRemark = IsCancellation ? "Cash or bank reversal" : "Payment sent";
            InsertJournalLine(Transaction, EntryId, Code, 10, PartnerAccount, Amount, 0m, PartnerRemark);
            InsertJournalLine(Transaction, EntryId, Code, 20, CashBankAccountCode, 0m, Amount, CashRemark);
        }
        return EntryId;
    }

    /// <summary>
    /// Writes a receipt journal line for an active posting account.
    /// </summary>
    void InsertJournalLine(DbTransaction Transaction, string EntryId, string Code, int DisplayOrder, string AccountCode,
        decimal Debit, decimal Credit, string Remarks)
    {
        object AccountId = Store.SelectResult(Transaction,
            @"
select Id
from Account
where Code = :Code
    and (IsPosting is not null and IsPosting <> 0)
    and (IsActive is not null and IsActive <> 0)", null,
            new SqlParams().Add("Code", AccountCode));
        if (Sys.IsNull(AccountId))
        {
            throw new InvalidOperationException($"Active posting account '{AccountCode}' is required.");
        }
        Store.ExecSql(Transaction, @"
insert into JournalEntryLine
    (Id, JournalEntryId, DisplayOrder, AccountId, DebitAmount, CreditAmount, CurrencyId, ExchangeRate,
     ReferenceNo, Remarks, SourceModule, SourceTable, SourceId)
values
    (:Id, :EntryId, :DisplayOrder, :AccountId, :Debit, :Credit, :CurrencyId, :Rate,
     :Code, :Remarks, :Module, 'Payment', :SourceId)",
            new SqlParams().Add("Id", Guid.NewGuid().ToString("D")).Add("EntryId", EntryId).Add("DisplayOrder", DisplayOrder)
                .Add("AccountId", AccountId).Add("Debit", Debit).Add("Credit", Credit)
                .Add("CurrencyId", CurrentRow["CurrencyId"]).Add("Rate", CurrentRow["ExchangeRate"]).Add("Code", Code)
                .Add("Remarks", Remarks).Add("Module", ModuleDef.Name).Add("SourceId", Id));
    }
}
