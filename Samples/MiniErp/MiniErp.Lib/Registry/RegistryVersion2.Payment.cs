namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>
    /// Registers a business partner payment or its cancellation.
    /// </summary>
    static void RegisterPayment(string Name, string Title, string DocumentCode, string Partner)
    {
        string SqlText = $@"
select
   Payment.Id,
   Payment.DocumentTypeId,
   Payment.Code,
   Payment.TradeTypeId,
   case
      when Payment.TradeTypeId = 0 then 'None'
      when Payment.TradeTypeId = 1 then 'Sales'
      when Payment.TradeTypeId = 2 then 'Purchases'
      when Payment.TradeTypeId = 3 then 'Warehouse'
      when Payment.TradeTypeId = 4 then 'Financial'
      when Payment.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   Payment.PartnerTradeTypeId,
   case
      when Payment.PartnerTradeTypeId = 0 then 'None'
      when Payment.PartnerTradeTypeId = 1 then 'Sales'
      when Payment.PartnerTradeTypeId = 2 then 'Purchases'
      when Payment.PartnerTradeTypeId = 3 then 'Warehouse'
      when Payment.PartnerTradeTypeId = 4 then 'Financial'
      when Payment.PartnerTradeTypeId = 5 then 'Accounting'
      else ''
   end as PartnerTradeType,
   Payment.StatusId,
   case
      when Payment.StatusId = 0 then 'None'
      when Payment.StatusId = 1 then 'Draft'
      when Payment.StatusId = 2 then 'Posted'
      when Payment.StatusId = 3 then 'Cancelled'
      when Payment.StatusId = 4 then 'Completed'
      else ''
   end as TradeStatus,
   Payment.PersonId,
   Payment.PaymentMethodId,
   Payment.CashAccountId,
   Payment.CompanyBankAccountId,
   Payment.CurrencyId,
   Payment.ExchangeRate,
   Payment.PaymentDate,
   Payment.PostingDate,
   Payment.Amount,
   Payment.IsLocked,
   Payment.IsCancelled,
   Payment.SettledAmount,
   Payment.UnappliedAmount,
   Payment.ExternalRef,
   Payment.CancelledPaymentId,
   Payment.CancellationPaymentId,
   Payment.CreatedAt,
   CreatedBy.UserName as CreatedBy,
   Payment.ModifiedAt,
   ModifiedBy.UserName as ModifiedBy,
   Payment.PostedAt,
   PostedBy.UserName as PostedBy,
   Payment.CancelledAt,
   CancelledBy.UserName as CancelledBy,
   COALESCE(DocumentType.Code, '') as DocumentType__Code,
   COALESCE(DocumentType.Name, '') as DocumentType__Name,
   COALESCE(Person.Code, '') as Person__Code,
   COALESCE(Person.Name, '') as Person__Name,
   COALESCE(Person.Title, '') as Person__Title,
   COALESCE(PaymentMethod.Code, '') as PaymentMethod__Code,
   COALESCE(PaymentMethod.Name, '') as PaymentMethod__Name,
   COALESCE(CashAccount.Code, '') as CashAccount__Code,
   COALESCE(CashAccount.Name, '') as CashAccount__Name,
   COALESCE(CompanyBankAccount.Code, '') as CompanyBankAccount__Code,
   COALESCE(CompanyBankAccount.Name, '') as CompanyBankAccount__Name,
   COALESCE(Currency.Code, '') as Currency__Code,
   COALESCE(Currency.Name, '') as Currency__Name,
   COALESCE(CancelledPayment.Code, '') as CancelledPayment__Code,
   COALESCE(CancellationPayment.Code, '') as CancellationPayment__Code
from
  Payment
    left join Payment CancelledPayment on CancelledPayment.Id = Payment.CancelledPaymentId
    left join Payment CancellationPayment on CancellationPayment.Id = Payment.CancellationPaymentId
    left join DocumentType DocumentType on DocumentType.Id = Payment.DocumentTypeId
    left join Person Person on Person.Id = Payment.PersonId
    left join PaymentMethod PaymentMethod on PaymentMethod.Id = Payment.PaymentMethodId
    left join CashAccount CashAccount on CashAccount.Id = Payment.CashAccountId
    left join CompanyBankAccount CompanyBankAccount on CompanyBankAccount.Id = Payment.CompanyBankAccountId
    left join Currency Currency on Currency.Id = Payment.CurrencyId
    left join {DbConfig.SysAppUserTableName} CreatedBy on CreatedBy.Id = Payment.CreatedBy
    left join {DbConfig.SysAppUserTableName} ModifiedBy on ModifiedBy.Id = Payment.ModifiedBy
    left join {DbConfig.SysAppUserTableName} PostedBy on PostedBy.Id = Payment.PostedBy
    left join {DbConfig.SysAppUserTableName} CancelledBy on CancelledBy.Id = Payment.CancelledBy
where DocumentType.Code = '{DocumentCode}'
";
        ModuleDef Module = DataRegistry.AddModule(Name, TitleKey: Title,
            ClassName: typeof(PaymentDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "DRAFT-" + Name;
        TableDef Table = Module.Table;
        Table.Name = "Payment";
        Table.FieldGroups.AddRange(["Settlement", "Relations", "Audit", "Notes"]);
        Table.AddId();
        Table.AddString("DocumentTypeId", MaxLength: 40, TitleKey: "Document Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = "DocumentType";
        Table.AddString("Code", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddInteger("TradeTypeId", TitleKey: "Trade Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeType);
        Table.AddInteger("PartnerTradeTypeId", TitleKey: "Partner Trade Type", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeType);
        Table.AddInteger("StatusId", TitleKey: "Status", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .LookupSource = nameof(TradeStatus);
        Table.AddString("PersonId", MaxLength: 40, TitleKey: Partner, Flags: FieldFlags.Required).Locator = Partner;
        TableDef Person = Table.AddJoin("PersonId", "Person", "Person", "Id");
        Person.AddString("Code", MaxLength: 40);
        Person.AddString("Name", MaxLength: 96);
        Table.AddString("PaymentMethodId", MaxLength: 40).LookupSource = "PaymentMethod";
        Table.AddString("CashAccountId", MaxLength: 40).LookupSource = "CashAccount";
        Table.AddString("CompanyBankAccountId", MaxLength: 40, TitleKey: "Bank Account").LookupSource = "CompanyBankAccount";
        Table.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).LookupSource = "Currency";
        Table.AddDecimal("ExchangeRate", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("1");
        Table.AddDate("PaymentDate", Flags: FieldFlags.Required);
        Table.AddDate("PostingDate", Flags: FieldFlags.ReadOnlyUI);
        Table.AddDecimal("Amount", Decimals: 4, Flags: FieldFlags.Required).SetDefaultValue("0");
        Table.AddBoolean("IsLocked", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("false");
        Table.AddBoolean("IsCancelled", Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("false");
        Table.AddDecimal("SettledAmount", Group: "Settlement", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddDecimal("UnappliedAmount", Group: "Settlement", Decimals: 4, Flags: FieldFlags.ReadOnlyUI).SetDefaultValue("0");
        Table.AddString("ExternalRef", MaxLength: 96);
        Table.AddString("Remarks", MaxLength: 512, Group: "Notes", Flags: FieldFlags.Memo);
        foreach ((string Field, string Alias, string Label) in new[]
        {
            ("CancelledPaymentId", "CancelledPayment", "Cancels Document"),
            ("CancellationPaymentId", "CancellationPayment", "Cancelled By Document")
        })
        {
            Table.AddString(Field, MaxLength: 40, TitleKey: Label, Group: "Relations", Flags: FieldFlags.ReadOnlyUI).Locator = "Payment";
            TableDef Relation = Table.AddJoin(Field, "Payment", Alias, "Id");
            Relation.AddString("Code", MaxLength: 40);
        }
        Table.AddDateTime("CreatedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required);
        Table.AddString("CreatedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI | FieldFlags.Required)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("ModifiedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("ModifiedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("PostedAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("PostedBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;
        Table.AddDateTime("CancelledAt", Group: "Audit", Flags: FieldFlags.ReadOnlyUI);
        Table.AddString("CancelledBy", MaxLength: 40, Group: "Audit", Flags: FieldFlags.ReadOnlyUI)
            .LookupSource = DbConfig.SysAppUserTableName;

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
        Select.AddFilter("Person__Code", FieldName: "Person__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Person__Name", FieldName: "Person__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeStatus", FieldName: "TradeStatus", FilterDataType: DataFieldType.String);
        Select.AddFilter("Amount", FieldName: "Amount", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("CancelledPayment__Code", FieldName: "CancelledPayment__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancellationPayment__Code", FieldName: "CancellationPayment__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("ModifiedBy", FieldName: "ModifiedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("PostedBy", FieldName: "PostedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelledBy", FieldName: "CancelledBy", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["PartnerTradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["PartnerTradeType"] = DataColumnType.Text;
        Select.ColumnTypes["StatusId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeStatus"] = DataColumnType.Text;
        Select.ColumnTypes["PersonId"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentMethodId"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        Select.ColumnTypes["ExchangeRate"] = DataColumnType.Decimal;
        Select.ColumnTypes["PaymentDate"] = DataColumnType.Date;
        Select.ColumnTypes["PostingDate"] = DataColumnType.Date;
        Select.ColumnTypes["Amount"] = DataColumnType.Currency;
        Select.ColumnTypes["IsLocked"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsCancelled"] = DataColumnType.Boolean;
        Select.ColumnTypes["SettledAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["UnappliedAmount"] = DataColumnType.Currency;
        Select.ColumnTypes["ExternalRef"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledPaymentId"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationPaymentId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledPayment__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationPayment__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["ModifiedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["ModifiedBy"] = DataColumnType.Text;
        Select.ColumnTypes["PostedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["PostedBy"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CancelledBy"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Title"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentMethod__Code"] = DataColumnType.Text;
        Select.ColumnTypes["PaymentMethod__Name"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccount__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccount__Name"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccount__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccount__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Name"] = DataColumnType.Text;
    }
}
