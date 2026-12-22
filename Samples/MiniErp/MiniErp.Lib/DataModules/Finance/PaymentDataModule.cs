namespace MiniErp.Lib;

/// <summary>
/// Maintains payment drafts and settles posted sales and purchase invoices.
/// </summary>
[TypeStore]
public sealed partial class PaymentDataModule : DocumentDataModule
{
    /// <summary>
    /// Recalculates the settled and unapplied amounts of a restored payment draft.
    /// </summary>
    protected override void RecalculateDraft(DataRow ChangedRow, string FieldName)
    {
        CalculateTotals();
    }

    const string PostedSettlementSql = @"
select sum(S.Amount)
from PaymentSettlement S
join Payment P on P.Id = S.PaymentId
where S.FinanceMovementId = :MovementId and P.StatusId = :Status and (P.IsCancelled is null or P.IsCancelled = 0)
  and (:PaymentId is null or P.Id <> :PaymentId)";

    /// <summary>
    /// Returns the amount still open on a posted invoice movement.
    /// </summary>
    internal static decimal GetOpenAmount(SqlStore Store, DataRow Movement, DbTransaction Transaction = null, object PaymentId = null)
    {
        SqlParams Params = new SqlParams().Add("MovementId", Movement["Id"]).Add("Status", (int)TradeStatus.Posted)
            .Add("PaymentId", PaymentId ?? DBNull.Value);
        object Posted = Transaction == null
            ? Store.SelectResult(PostedSettlementSql, 0m, Params)
            : Store.SelectResult(Transaction, PostedSettlementSql, 0m, Params);
        return RoundAmount(Convert.ToDecimal(Movement["Amount"]) - (Sys.IsNull(Posted) ? 0m : Convert.ToDecimal(Posted)));
    }

    /// <summary>
    /// Rounds payment amounts to four decimal places.
    /// </summary>
    static decimal RoundAmount(decimal Value)
    {
        return Math.Round(Value, 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// Returns active settlement rows in their current order.
    /// </summary>
    IEnumerable<DataRow> GetSettlements()
    {
        return GetTable("PaymentSettlement").Rows.Cast<DataRow>().Where(Row => Row.RowState != DataRowState.Deleted);
    }

    /// <summary>
    /// Calculates the applied and unapplied amount and optionally matches the receipt amount to the settlement.
    /// </summary>
    void CalculateTotals(bool MatchAmount = false)
    {
        if (CurrentRow == null || State is not (DataMode.Insert or DataMode.Edit) || Status != TradeStatus.Draft)
        {
            return;
        }

        DataRow[] Lines = GetSettlements().ToArray();
        decimal Settled = RoundAmount(Lines.Sum(Row => Row.Field<decimal?>("Amount") ?? 0m));
        if (MatchAmount && !IsCancellation && Lines.Length > 0 && !Equals(CurrentRow["Amount"], Settled))
        {
            CurrentRow["Amount"] = Settled;
        }
        decimal Unapplied = RoundAmount((CurrentRow.Field<decimal?>("Amount") ?? 0m) - Settled);
        if (!Equals(CurrentRow["SettledAmount"], Settled))
        {
            CurrentRow["SettledAmount"] = Settled;
        }
        if (!Equals(CurrentRow["UnappliedAmount"], Unapplied))
        {
            CurrentRow["UnappliedAmount"] = Unapplied;
        }
    }

    /// <summary>
    /// Requires a trading partner and currency before entering settlements.
    /// </summary>
    public override bool CanAddDetailLine(MemTable Detail)
    {
        return base.CanAddDetailLine(Detail) && (Detail.TableName != "PaymentSettlement" ||
            (!IsCancellation && !Detail.Master.CurrentRow.IsNull("PersonId") && !Detail.Master.CurrentRow.IsNull("CurrencyId")));
    }

    /// <summary>
    /// Initializes a customer receipt with the default account and currency.
    /// </summary>
    protected override void SetDefaultValues()
    {
        base.SetDefaultValues();
        CurrentRow["PaymentDate"] = DateTime.Today;
        CurrentRow["TradeTypeId"] = (int)TradeType.Financial;
        CurrentRow["PartnerTradeTypeId"] = (int)PartnerTradeType;
        string Method = Config.GetValue(AppSettings.DefaultFinancePaymentMethod, UserContext, Store);
        CurrentRow["PaymentMethodId"] = Store.SelectResult(@"
select Id from PaymentMethod where (IsActive is not null and IsActive <> 0)
order by case when Id = :ConfiguredId then 0 when Code = '42' then 1 else 2 end, Code",
            DBNull.Value, new SqlParams().Add("ConfiguredId", Method));

        DataRow Bank = FindDefaultBankAccount();
        CurrentRow["CompanyBankAccountId"] = Bank?["Id"] ?? DBNull.Value;
        CurrentRow["CurrencyId"] = Bank?["CurrencyId"] ?? Store.SelectResult(@"
select Id from Currency
order by case when Code = 'EUR' then 0 else 1 end, Code", DBNull.Value);
    }

    /// <summary>
    /// Chooses an active bank account, optionally constrained to the source invoice currency.
    /// </summary>
    internal DataRow FindDefaultBankAccount(string CurrencyId = null)
    {
        string ConfiguredId = Config.GetValue(AppSettings.DefaultFinanceBankAccount, UserContext, Store);
        return Store.SelectResults(@"
select Id, CurrencyId from CompanyBankAccount
where CompanyId = :CompanyId and (IsActive is not null and IsActive <> 0) and (:CurrencyId is null or CurrencyId = :CurrencyId)
order by case when Id = :ConfiguredId then 0 when Code = 'MAIN-EUR' then 1 when (IsDefault is not null and IsDefault <> 0) then 2 else 3 end, Code",
            new SqlParams().Add("CompanyId", UserContext?.CompanyId ?? SystemSchema.DefaultCompanyId)
                .Add("ConfiguredId", ConfiguredId).Add("CurrencyId", CurrencyId));
    }

    /// <summary>
    /// Recalculates the totals when the receipt or settlement amount changes.
    /// </summary>
    protected override void ColumnChanged(MemTable Table, DataColumnChangeEventArgs Args)
    {
        base.ColumnChanged(Table, Args);
        if (Args.Column.ColumnName == "Amount" && (Table == ItemTable || Table.TableName == "PaymentSettlement")
            && Args.Row.RowState is not (DataRowState.Detached or DataRowState.Deleted))
        {
            CalculateTotals();
        }
    }

    /// <summary>
    /// Hooks changes in the settlement grid that add or remove a row.
    /// </summary>
    public override void Initialize(ModuleDef Definition)
    {
        base.Initialize(Definition);
        MemTable tblSettlements = GetTable("PaymentSettlement");
        tblSettlements.RowChanged += (_, Args) =>
        {
            if (Args.Action == DataRowAction.Add)
            {
                CalculateTotals();
            }
        };
        tblSettlements.RowDeleted += (_, _) => CalculateTotals();
    }

    /// <summary>
    /// Validates and recalculates settlement totals before saving the draft.
    /// </summary>
    protected override void Committing(bool Reselect)
    {
        base.Committing(Reselect);
        CalculateTotals(MatchAmount: true);
        CheckHeader();
        int Order = 0;
        if (IsCancellation && GetSettlements().Any())
        {
            throw new InvalidOperationException("Payment cancellations cannot have settlement lines.");
        }
        foreach (DataRow Line in GetSettlements())
        {
            object MovementId = Line["FinanceMovementId"];
            DataRow Movement = Store.SelectResults("select * from FinanceMovement where Id = :Id", new SqlParams().Add("Id", MovementId));
            CheckSettlement(Line, Movement, Transaction: null);
            Line["DisplayOrder"] = ++Order;
        }
    }

    /// <summary>
    /// Requires a positive amount and exactly one receiving cash or bank account.
    /// </summary>
    void CheckHeader()
    {
        if (Convert.ToInt32(CurrentRow["PartnerTradeTypeId"]) != (int)PartnerTradeType ||
            CurrentRow.IsNull("PersonId") || CurrentRow.IsNull("CurrencyId") || CurrentRow.Field<decimal>("Amount") <= 0 ||
            CurrentRow.Field<decimal>("ExchangeRate") <= 0 || CurrentRow.IsNull("CashAccountId") == CurrentRow.IsNull("CompanyBankAccountId"))
        {
            throw new InvalidOperationException("The payment requires a partner, currency, positive amount and exchange rate, and one cash or bank account.");
        }
    }

    /// <summary>
    /// Validates the invoice movement and rejects settlements above its remaining amount.
    /// </summary>
    void CheckSettlement(DataRow Line, DataRow Movement, DbTransaction Transaction)
    {
        if (Movement == null || !Equals(Movement["SourceTable"], "Trade") ||
            !Equals(Movement["PersonId"], CurrentRow["PersonId"]) || !Equals(Movement["CurrencyId"], CurrentRow["CurrencyId"]) ||
            Convert.ToInt32(Movement["TradeTypeId"]) != (int)PartnerTradeType || Convert.ToInt32(Movement["Direction"]) != SettlementDirection ||
            !Movement.IsNull("CancellationMovementId"))
        {
            throw new InvalidOperationException("Select an open invoice movement for the partner and currency on this payment.");
        }
        decimal Amount = Line.Field<decimal>("Amount");
        if (Amount <= 0 || Amount > GetOpenAmount(Store, Movement, Transaction, Id))
        {
            throw new InvalidOperationException("The settlement amount must be positive and within the invoice open amount.");
        }
    }

    /// <summary>
    /// Creates an unsaved cancellation from the current posted receipt.
    /// </summary>
    public PaymentDataModule CreateCancellation()
    {
        if (!CanCreateCancellation)
        {
            throw new InvalidOperationException("Only a posted payment can be cancelled.");
        }
        PaymentDataModule Source = (PaymentDataModule)ModuleDef.Create(UserContext);
        if (!Source.Edit(Id) || !Source.CanCreateCancellation)
        {
            throw new InvalidOperationException("The selected payment can no longer be cancelled.");
        }

        PaymentDataModule Cancellation = (PaymentDataModule)DataRegistry.Modules.Get(ModuleDef.Name + "Cancellation").Create(UserContext);
        Cancellation.Insert();
        Cancellation.CurrentRow["CancelledPaymentId"] = Source.Id;
        Cancellation.CurrentRow["CancelledPayment__Code"] = Source.CurrentRow["Code"];
        foreach (string Field in new[] { "PersonId", "Person__Code", "Person__Name", "PaymentMethodId", "CashAccountId", "CompanyBankAccountId",
            "CurrencyId", "ExchangeRate", "Amount" })
        {
            Cancellation.CurrentRow[Field] = Source.CurrentRow[Field];
        }
        Cancellation.CurrentRow["ExternalRef"] = Source.CurrentRow["Code"];
        Cancellation.CalculateTotals();
        return Cancellation;
    }

    /// <summary>
    /// Indicates whether the loaded receipt is eligible for cancellation.
    /// </summary>
    public bool CanCreateCancellation => !IsCancellation && Status == TradeStatus.Posted && !HasChanges() &&
        !Sys.ToBoolean(CurrentRow["IsCancelled"]) && CurrentRow.IsNull("CancelledPaymentId") &&
        CurrentRow.IsNull("CancellationPaymentId");

    /// <summary>
    /// Indicates whether the payment handles suppliers.
    /// </summary>
    bool IsSupplierPayment => ModuleDef.Name is "SupplierPayment" or "SupplierPaymentCancellation";

    /// <summary>
    /// Indicates whether this module handles a payment cancellation.
    /// </summary>
    bool IsCancellation => ModuleDef.Name is "CustomerReceiptCancellation" or "SupplierPaymentCancellation";

    /// <summary>
    /// Gets the trade family for the partner movement.
    /// </summary>
    TradeType PartnerTradeType => IsSupplierPayment ? TradeType.Purchases : TradeType.Sales;

    /// <summary>
    /// Gets the direction of the invoice movement that the payment settles.
    /// </summary>
    int SettlementDirection => IsSupplierPayment ? -1 : 1;

    /// <summary>
    /// Resolves the installed document type for this payment module.
    /// </summary>
    protected override string DraftDocumentTypeId => ResolveDocumentTypeId(ModuleDef.Name switch
    {
        "SupplierPayment" => "SUP-PAY",
        "SupplierPaymentCancellation" => "SUP-PAY-CANCEL",
        "CustomerReceiptCancellation" => "CUS-REC-CANCEL",
        _ => "CUS-REC",
    });

    /// <summary>
    /// Gets the payment status column.
    /// </summary>
    protected override string StatusFieldName => "StatusId";
}
