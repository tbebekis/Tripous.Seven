namespace MiniErp.Lib;

public sealed partial class PaymentDataModule
{
    /// <summary>
    /// Checks the original payment before saving a cancellation draft.
    /// </summary>
    protected override void TableSet_TransactionStageCommit(object Sender, TransactionEventArgs Args)
    {
        base.TableSet_TransactionStageCommit(Sender, Args);
        if (IsCancellation && Args.Stage == TransactionStage.Post && Args.ExecTime == ExecTime.Before)
        {
            DataRow DocumentType = Store.SelectResults(Args.Transaction,
                "select CancellationTargetId from DocumentType where Id = :Id",
                new SqlParams().Add("Id", CurrentRow["DocumentTypeId"]));
            LockSourcePayment(Args.Transaction, DocumentType);
        }
    }

    /// <summary>
    /// Locks and validates the original payment and verifies the draft reverses it in full.
    /// </summary>
    DataRow LockSourcePayment(DbTransaction Transaction, DataRow DocumentType)
    {
        DataRow Source = CurrentRow.IsNull("CancelledPaymentId")
            ? null
            : LockRow(Transaction, "Payment", CurrentRow["CancelledPaymentId"]);
        if (Source == null || DocumentType == null || !Equals(Source["DocumentTypeId"], DocumentType["CancellationTargetId"])
            || Convert.ToInt32(Source["StatusId"]) != (int)TradeStatus.Posted || Convert.ToBoolean(Source["IsCancelled"])
            || !Source.IsNull("CancellationPaymentId") || !Source.IsNull("CancelledPaymentId"))
        {
            throw new InvalidOperationException("Only a posted, uncancelled payment can be reversed.");
        }

        string[] Fields = ["PersonId", "PaymentMethodId", "CashAccountId", "CompanyBankAccountId", "CurrencyId"];
        if (GetSettlements().Any() || Fields.Any(Field => !Equals(Source[Field], CurrentRow[Field]))
            || Convert.ToDecimal(Source["Amount"]) != CurrentRow.Field<decimal>("Amount")
            || Convert.ToDecimal(Source["ExchangeRate"]) != CurrentRow.Field<decimal>("ExchangeRate"))
        {
            throw new InvalidOperationException("The cancellation must preserve the original payment accounts, customer, currency and amount.");
        }
        return Source;
    }

    /// <summary>
    /// Links the reversing movements and journal, and excludes the receipt from posted settlements.
    /// </summary>
    void ReverseSourcePayment(DbTransaction Transaction, object SourceId, string PartnerMovementId, string AccountMovementId, string JournalId)
    {
        LinkReversingMovement(Transaction, SourceId, PartnerMovementId, PartnerTradeType);
        LinkReversingMovement(Transaction, SourceId, AccountMovementId, TradeType.Financial);

        object SourceJournalId = Store.SelectResult(Transaction, @"
select Id from JournalEntry where SourceTable = 'Payment' and SourceId = :SourceId", null,
            new SqlParams().Add("SourceId", SourceId));
        if (Sys.IsNull(SourceJournalId))
        {
            throw new InvalidOperationException("The original payment journal entry is missing.");
        }
        Store.ExecSql(Transaction, "update JournalEntry set CancelledDocumentId = :SourceId where Id = :Id",
            new SqlParams().Add("SourceId", SourceJournalId).Add("Id", JournalId));

        DateTime Now = DateTime.UtcNow;
        Store.ExecSql(Transaction, @"
update JournalEntry
set StatusId = :Status, CancellationDocumentId = :Cancellation, IsCancelled = 1, CancelledAt = :Now, CancelledBy = :User
where Id = :Id", new SqlParams().Add("Status", (int)TradeStatus.Cancelled).Add("Cancellation", JournalId)
            .Add("Now", Now).Add("User", CurrentUserId).Add("Id", SourceJournalId));
        Store.ExecSql(Transaction, @"
update Payment
set StatusId = :Status, CancellationPaymentId = :Cancellation, IsCancelled = 1, CancelledAt = :Now, CancelledBy = :User
where Id = :Id", new SqlParams().Add("Status", (int)TradeStatus.Cancelled).Add("Cancellation", Id)
            .Add("Now", Now).Add("User", CurrentUserId).Add("Id", SourceId));
    }

    /// <summary>
    /// Adds reciprocal links between a source movement and its reversal.
    /// </summary>
    void LinkReversingMovement(DbTransaction Transaction, object SourceId, string ReversalId, TradeType Kind)
    {
        object SourceMovementId = Store.SelectResult(Transaction, @"
select Id from FinanceMovement
where SourceTable = 'Payment' and SourceId = :SourceId and TradeTypeId = :Kind and CancellationMovementId is null", null,
            new SqlParams().Add("SourceId", SourceId).Add("Kind", (int)Kind));
        if (Sys.IsNull(SourceMovementId))
        {
            throw new InvalidOperationException("An original payment finance movement is missing or already reversed.");
        }
        Store.ExecSql(Transaction, "update FinanceMovement set CancelledMovementId = :SourceId where Id = :Id",
            new SqlParams().Add("SourceId", SourceMovementId).Add("Id", ReversalId));
        Store.ExecSql(Transaction, "update FinanceMovement set CancellationMovementId = :ReversalId where Id = :Id",
            new SqlParams().Add("ReversalId", ReversalId).Add("Id", SourceMovementId));
    }
}
