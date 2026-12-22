namespace MiniErp.Lib;

public abstract partial class TradeDataModule
{
    /// <summary>
    /// Posts the financial and accounting effects enabled by the trade document type.
    /// </summary>
    protected override void OnDocumentPosted(DbTransaction Transaction, string Code, DataRow DocumentType)
    {
        base.OnDocumentPosted(Transaction, Code, DocumentType);
        if (Sys.ToBoolean(DocumentType["AffectsFinancial"]))
        {
            PostFinanceMovement(Transaction, Code, Convert.ToInt32(DocumentType["FinancialDirection"]));
        }
        if (Sys.ToBoolean(DocumentType["AffectsAccounting"]))
        {
            PostJournalEntry(Transaction, Code, Convert.ToInt32(DocumentType["AccountingDirection"]));
        }
    }

    /// <summary>
    /// Posts the business partner movement and updates their balance in the document currency.
    /// </summary>
    void PostFinanceMovement(DbTransaction Transaction, string Code, int Direction)
    {
        decimal Amount = RoundAmount(CurrentRow.Field<decimal>("TotalAmount"));
        if (Amount <= 0 || Direction is not (-1 or 1))
        {
            throw new InvalidOperationException("The financial movement requires a positive amount and a valid direction.");
        }

        object PersonId = CurrentRow["PersonId"];
        object CurrencyId = CurrentRow["CurrencyId"];
        if (LockRow(Transaction, "Person", PersonId) == null)
        {
            throw new InvalidOperationException("A business partner is required for the financial movement.");
        }

        string MovementId = Guid.NewGuid().ToString("D");
        DateTime Date = DateTime.Today;
        Store.ExecSql(Transaction, @"
insert into FinanceMovement
    (Id, TradeTypeId, DocumentTypeId, DocumentCode, PersonId, CurrencyId, ExchangeRate,
     MovementDate, DocumentDate, Direction, Amount, SourceModule, SourceTable, SourceId, Remarks, CreatedAt, CreatedBy)
values
    (:Id, :TradeTypeId, :DocumentTypeId, :Code, :PersonId, :CurrencyId, :Rate,
     :Date, :DocumentDate, :Direction, :Amount, :Module, 'Trade', :SourceId, :Remarks, :CreatedAt, :UserId)",
            new SqlParams().Add("Id", MovementId).Add("TradeTypeId", TradeType).Add("DocumentTypeId", CurrentRow["DocumentTypeId"])
                .Add("Code", Code).Add("PersonId", PersonId).Add("CurrencyId", CurrencyId).Add("Rate", CurrentRow["ExchangeRate"])
                .Add("Date", Date).Add("DocumentDate", CurrentRow["TradeDate"]).Add("Direction", Direction).Add("Amount", Amount)
                .Add("Module", ModuleDef.Name).Add("SourceId", Id).Add("Remarks", $"Generated from {Code}")
                .Add("CreatedAt", DateTime.UtcNow).Add("UserId", CurrentUserId));
        if (!CurrentRow.IsNull("CancelsTradeId"))
        {
            LinkFinanceCancellation(Transaction, MovementId);
        }

        SqlParams Key = new SqlParams().Add("TradeTypeId", TradeType).Add("CurrencyId", CurrencyId).Add("PersonId", PersonId);
        object BalanceId = Store.SelectResult(Transaction, @"
select Id from FinanceBalance
where TradeTypeId = :TradeTypeId and CurrencyId = :CurrencyId and PersonId = :PersonId
  and CashAccountId is null and CompanyBankAccountId is null", null, Key);
        decimal SignedAmount = RoundAmount(Direction * Amount);
        DataRow Balance = Sys.IsNull(BalanceId) ? null : LockRow(Transaction, "FinanceBalance", BalanceId);
        if (Balance == null)
        {
            Store.ExecSql(Transaction, @"
insert into FinanceBalance (Id, TradeTypeId, CurrencyId, PersonId, Balance, LastMovementDate, LastMovementId)
values (:Id, :TradeTypeId, :CurrencyId, :PersonId, :Balance, :Date, :MovementId)",
                Key.Add("Id", Guid.NewGuid().ToString("D")).Add("Balance", SignedAmount)
                    .Add("Date", Date).Add("MovementId", MovementId));
        }
        else
        {
            decimal NewBalance = RoundAmount(Convert.ToDecimal(Balance["Balance"]) + SignedAmount);
            Store.ExecSql(Transaction, @"
update FinanceBalance set Balance = :Balance, LastMovementDate = :Date, LastMovementId = :MovementId
where Id = :Id", new SqlParams().Add("Balance", NewBalance).Add("Date", Date).Add("MovementId", MovementId).Add("Id", BalanceId));
        }
    }

    /// <summary>
    /// Links the reversing partner movement to the original invoice movement.
    /// </summary>
    void LinkFinanceCancellation(DbTransaction Transaction, string MovementId)
    {
        object OriginalId = Store.SelectResult(Transaction,
            "select Id from FinanceMovement where SourceTable = 'Trade' and SourceId = :SourceId", null,
            new SqlParams().Add("SourceId", CurrentRow["CancelsTradeId"]));
        if (Sys.IsNull(OriginalId))
        {
            throw new InvalidOperationException("The invoice financial movement is missing.");
        }
        Store.ExecSql(Transaction, "update FinanceMovement set CancelledMovementId = :Original where Id = :Id",
            new SqlParams().Add("Original", OriginalId).Add("Id", MovementId));
        Store.ExecSql(Transaction, "update FinanceMovement set CancellationMovementId = :Cancellation where Id = :Id",
            new SqlParams().Add("Cancellation", MovementId).Add("Id", OriginalId));
    }

    /// <summary>
    /// Posts the balanced sales or purchase entry.
    /// </summary>
    void PostJournalEntry(DbTransaction Transaction, string Code, int Direction)
    {
        decimal Total = RoundAmount(CurrentRow.Field<decimal>("TotalAmount"));
        decimal Net = RoundAmount(CurrentRow.Field<decimal>("NetAmount"));
        decimal Tax = RoundAmount(CurrentRow.Field<decimal>("TaxAmount"));
        if (Total <= 0 || Net + Tax != Total || Direction is not (-1 or 1))
        {
            throw new InvalidOperationException("The trade document does not balance for posting.");
        }

        string EntryId = Guid.NewGuid().ToString("D");
        DateTime Now = DateTime.UtcNow;
        Store.ExecSql(Transaction, @"
insert into JournalEntry
    (Id, Code, EntryDate, StatusId, TotalDebit, TotalCredit, SourceModule, SourceTable, SourceId,
     DocumentTypeId, DocumentCode, DocumentDate, TradeTypeId, Remarks, IsLocked, CreatedAt, CreatedBy, PostedAt, PostedBy)
values
    (:Id, :EntryCode, :EntryDate, :StatusId, :Total, :Total, :Module, 'Trade', :SourceId,
     :DocumentTypeId, :Code, :DocumentDate, :TradeTypeId, :Remarks, 1, :Now, :UserId, :Now, :UserId)",
            new SqlParams().Add("Id", EntryId).Add("EntryCode", $"JE-{Code}").Add("EntryDate", DateTime.Today)
                .Add("StatusId", (int)TradeStatus.Posted).Add("Total", Total).Add("Module", ModuleDef.Name).Add("SourceId", Id)
                .Add("DocumentTypeId", CurrentRow["DocumentTypeId"]).Add("Code", Code).Add("DocumentDate", CurrentRow["TradeDate"])
                .Add("TradeTypeId", TradeType).Add("Remarks", $"Generated from {Code}").Add("Now", Now).Add("UserId", CurrentUserId));

        bool Purchase = TradeType == (int)MiniErp.Common.TradeType.Purchases;
        if (Purchase && Direction == -1)
        {
            InsertJournalLine(Transaction, EntryId, Code, 10, "60-1000", Net, 0, "Purchase expense");
            InsertJournalLine(Transaction, EntryId, Code, 20, "10-5000", Tax, 0, "VAT receivable");
            InsertJournalLine(Transaction, EntryId, Code, 30, "20-1000", 0, Total, "Supplier payable");
        }
        else if (Purchase)
        {
            InsertJournalLine(Transaction, EntryId, Code, 10, "20-1000", Total, 0, "Supplier payable reversal");
            InsertJournalLine(Transaction, EntryId, Code, 20, "60-1000", 0, Net, "Purchase reversal");
            InsertJournalLine(Transaction, EntryId, Code, 30, "10-5000", 0, Tax, "VAT receivable reversal");
        }
        else if (Direction == 1)
        {
            InsertJournalLine(Transaction, EntryId, Code, 10, "10-3000", Total, 0, "Customer receivable");
            InsertJournalLine(Transaction, EntryId, Code, 20, "70-1000", 0, Net, "Sales revenue");
            InsertJournalLine(Transaction, EntryId, Code, 30, "20-2000", 0, Tax, "VAT payable");
        }
        else
        {
            InsertJournalLine(Transaction, EntryId, Code, 10, "70-1000", Net, 0, "Sales reversal");
            InsertJournalLine(Transaction, EntryId, Code, 20, "20-2000", Tax, 0, "VAT payable reversal");
            InsertJournalLine(Transaction, EntryId, Code, 30, "10-3000", 0, Total, "Customer receivable reversal");
        }
        if (!CurrentRow.IsNull("CancelsTradeId"))
        {
            LinkJournalCancellation(Transaction, EntryId);
        }
    }

    /// <summary>
    /// Links a reversing journal and marks the original journal as cancelled.
    /// </summary>
    void LinkJournalCancellation(DbTransaction Transaction, string EntryId)
    {
        object OriginalId = Store.SelectResult(Transaction,
            "select Id from JournalEntry where SourceTable = 'Trade' and SourceId = :SourceId", null,
            new SqlParams().Add("SourceId", CurrentRow["CancelsTradeId"]));
        if (Sys.IsNull(OriginalId))
        {
            throw new InvalidOperationException("The invoice journal entry is missing.");
        }
        Store.ExecSql(Transaction, "update JournalEntry set CancelledDocumentId = :Original where Id = :Id",
            new SqlParams().Add("Original", OriginalId).Add("Id", EntryId));
        Store.ExecSql(Transaction, @"
update JournalEntry
set StatusId = :Status, CancellationDocumentId = :Cancellation, IsCancelled = 1, CancelledAt = :Now, CancelledBy = :User
where Id = :Id", new SqlParams().Add("Status", (int)TradeStatus.Cancelled).Add("Cancellation", EntryId)
            .Add("Now", DateTime.UtcNow).Add("User", CurrentUserId).Add("Id", OriginalId));
    }

    /// <summary>
    /// Posts a nonzero journal line to an active posting account.
    /// </summary>
    void InsertJournalLine(DbTransaction Transaction, string EntryId, string Code, int DisplayOrder,
        string AccountCode, decimal Debit, decimal Credit, string Remarks)
    {
        if (Debit == 0 && Credit == 0)
        {
            return;
        }
        object AccountId = Store.SelectResult(Transaction, @"
select Id
from Account
where Code = :Code
    and (IsPosting is not null and IsPosting <> 0)
    and (IsActive is not null and IsActive <> 0)",
            null, new SqlParams().Add("Code", AccountCode));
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
     :Code, :Remarks, :Module, 'Trade', :SourceId)",
            new SqlParams().Add("Id", Guid.NewGuid().ToString("D")).Add("EntryId", EntryId).Add("DisplayOrder", DisplayOrder)
                .Add("AccountId", AccountId).Add("Debit", Debit).Add("Credit", Credit)
                .Add("CurrencyId", CurrentRow["CurrencyId"]).Add("Rate", CurrentRow["ExchangeRate"])
                .Add("Code", Code).Add("Remarks", Remarks).Add("Module", ModuleDef.Name).Add("SourceId", Id));
    }
}
