namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>
    /// Registers a business partner payment or its cancellation.
    /// </summary>
    static void RegisterPayment(string Name, string Title, string DocumentCode, string Partner)
    {
        string SqlText = $@"
select P.Id, P.Code, P.PaymentDate, P.ExternalRef, Person.Name as {Partner},
       C.Code as Currency, P.Amount, P.SettledAmount, P.StatusId as Status
from Payment P
join DocumentType D on D.Id = P.DocumentTypeId
join Person on Person.Id = P.PersonId
join Currency C on C.Id = P.CurrencyId
where D.Code = '{DocumentCode}'
order by P.PaymentDate desc, P.Code";
        ModuleDef Module = DataRegistry.AddModule(Name, TitleKey: Title,
            ClassName: typeof(PaymentDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-" + Name;
        TableDef Table = Module.Table;
        Table.Name = "Payment";
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("PartnerTradeTypeId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddInteger("StatusId", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddBoolean("IsCancelled", Flags: FieldFlags.Hidden).SetDefaultValue("false");
        Table.AddString("CancelledPaymentId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("CancellationPaymentId", MaxLength: 40, Flags: FieldFlags.Hidden);
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddDate("PaymentDate", Flags: FieldFlags.Required);
        Table.AddDate("PostingDate", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("PersonId", MaxLength: 40, TitleKey: Partner, Flags: FieldFlags.Required).Locator = Partner;
        TableDef Person = Table.AddJoin("PersonId", "Person", "Person", "Id");
        Person.AddString("Code", MaxLength: 40);
        Person.AddString("Name", MaxLength: 96);
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Currency";
        Table.AddString("PaymentMethodId", MaxLength: 40).LookupSource = "PaymentMethod";
        Table.AddString("CashAccountId", MaxLength: 40).LookupSource = "CashAccount";
        Table.AddString("CompanyBankAccountId", MaxLength: 40).LookupSource = "CompanyBankAccount";
        Table.AddDecimal("ExchangeRate", Decimals: 4).SetDefaultValue("1");
        Table.AddDecimal("Amount", Decimals: 4).SetDefaultValue("0");
        Table.AddDecimal("SettledAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddDecimal("UnappliedAmount", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddString("ExternalRef", MaxLength: 96, TitleKey: "Reference");
        Table.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.Memo).SetLargeMemo();
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Table.AddDateTime("ModifiedAt", Flags: FieldFlags.Hidden);
        Table.AddString("ModifiedBy", MaxLength: 40, Flags: FieldFlags.Hidden);

        TableDef Settlements = Table.AddDetail("PaymentSettlement", "Id", "PaymentId");
        Settlements.TitleKey = "Settlements";
        Settlements.AddId();
        Settlements.AddString("PaymentId", MaxLength: 40, Flags: FieldFlags.Hidden | FieldFlags.Required);
        Settlements.AddInteger("DisplayOrder", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Settlements.AddString("FinanceMovementId", MaxLength: 40, TitleKey: "Invoice", Flags: FieldFlags.Required)
            .Locator = "PaymentSettlementFinanceMovement";
        TableDef Movement = Settlements.AddJoin("FinanceMovementId", "FinanceMovement", "FinanceMovement", "Id");
        Movement.AddString("DocumentCode", MaxLength: 40);
        Settlements.AddDecimal("Amount", Decimals: 4).SetDefaultValue("0");
        Settlements.AddString("Remarks", MaxLength: 512);

        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("PaymentDate", FieldName: "PaymentDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter(Partner, FieldName: Partner, FilterDataType: DataFieldType.String);
    }
}
