namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>Registers the finance balances inquiry.</summary>
    static void RegisterFinanceBalance()
    {
        string SqlText = @"
select
   FinanceBalance.Id,
   FinanceBalance.TradeTypeId,
   case
      when FinanceBalance.TradeTypeId = 0 then 'None'
      when FinanceBalance.TradeTypeId = 1 then 'Sales'
      when FinanceBalance.TradeTypeId = 2 then 'Purchases'
      when FinanceBalance.TradeTypeId = 3 then 'Warehouse'
      when FinanceBalance.TradeTypeId = 4 then 'Financial'
      when FinanceBalance.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   FinanceBalance.CurrencyId,
   FinanceBalance.PersonId,
   FinanceBalance.CashAccountId,
   FinanceBalance.CompanyBankAccountId,
   FinanceBalance.Balance,
   FinanceBalance.LastMovementDate,
   FinanceBalance.LastMovementId,
   Currency.Code as Currency__Code,
   Currency.Name as Currency__Name,
   Person.Code as Person__Code,
   Person.Name as Person__Name,
   Person.Title as Person__Title,
   CashAccount.Code as CashAccount__Code,
   CashAccount.Name as CashAccount__Name,
   CompanyBankAccount.Code as CompanyBankAccount__Code,
   CompanyBankAccount.Name as CompanyBankAccount__Name,
   COALESCE(LastMovement.DocumentCode, '') as LastMovement__DocumentCode
from
  FinanceBalance
    left join Currency Currency on Currency.Id = FinanceBalance.CurrencyId
    left join Person Person on Person.Id = FinanceBalance.PersonId
    left join CashAccount CashAccount on CashAccount.Id = FinanceBalance.CashAccountId
    left join CompanyBankAccount CompanyBankAccount on CompanyBankAccount.Id = FinanceBalance.CompanyBankAccountId
    left join FinanceMovement LastMovement on LastMovement.Id = FinanceBalance.LastMovementId
";
        ModuleDef Module = DataRegistry.AddModule("FinanceBalance", TitleKey: "Finance Balances", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "FinanceBalance";
        tblTop.KeyField = "Id";
        tblTop.IsUiVisible = false;
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddInteger("TradeTypeId", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).SetDefaultValue("0").LookupSource = nameof(TradeType);
        tblTop.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).LookupSource = "Currency";
        tblTop.AddString("PersonId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).LookupSource = "Person";
        tblTop.AddString("CashAccountId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).LookupSource = "CashAccount";
        tblTop.AddString("CompanyBankAccountId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).LookupSource = "CompanyBankAccount";
        tblTop.AddDecimal("Balance", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddDate("LastMovementDate", Flags: FieldFlags.ReadOnlyUI).SetNullable(true);
        tblTop.AddString("LastMovementId", MaxLength: 40, TitleKey: "Last Movement", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).Locator = "FinanceMovement";
        TableDef tblLastMovement = tblTop.AddJoin("LastMovementId", "FinanceMovement", "LastMovement", "Id");
        tblLastMovement.AddId("Id").SetNullable(false);
        tblLastMovement.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Balance", FieldName: "Balance", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("CashAccount__Code", FieldName: "CashAccount__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CashAccount__Name", FieldName: "CashAccount__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("CompanyBankAccount__Code", FieldName: "CompanyBankAccount__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CompanyBankAccount__Name", FieldName: "CompanyBankAccount__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Currency__Code", FieldName: "Currency__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Currency__Name", FieldName: "Currency__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("LastMovementDate", FieldName: "LastMovementDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("Person__Code", FieldName: "Person__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Person__Name", FieldName: "Person__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Person__Title", FieldName: "Person__Title", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("LastMovement__DocumentCode", FieldName: "LastMovement__DocumentCode", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        Select.ColumnTypes["PersonId"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["Balance"] = DataColumnType.Currency;
        Select.ColumnTypes["LastMovementDate"] = DataColumnType.Date;
        Select.ColumnTypes["LastMovementId"] = DataColumnType.Text;
        Select.ColumnTypes["LastMovement__DocumentCode"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Title"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccount__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccount__Name"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccount__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccount__Name"] = DataColumnType.Text;
    }

    /// <summary>Registers the finance movements inquiry.</summary>
    static void RegisterFinanceMovement()
    {
        string SqlText = $@"
select
   FinanceMovement.Id,
   FinanceMovement.TradeTypeId,
   case
      when FinanceMovement.TradeTypeId = 0 then 'None'
      when FinanceMovement.TradeTypeId = 1 then 'Sales'
      when FinanceMovement.TradeTypeId = 2 then 'Purchases'
      when FinanceMovement.TradeTypeId = 3 then 'Warehouse'
      when FinanceMovement.TradeTypeId = 4 then 'Financial'
      when FinanceMovement.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   FinanceMovement.DocumentTypeId,
   FinanceMovement.DocumentCode,
   FinanceMovement.PersonId,
   FinanceMovement.CashAccountId,
   FinanceMovement.CompanyBankAccountId,
   FinanceMovement.CurrencyId,
   FinanceMovement.ExchangeRate,
   FinanceMovement.MovementDate,
   FinanceMovement.DocumentDate,
   FinanceMovement.Direction,
   FinanceMovement.Amount,
   FinanceMovement.SourceModule,
   FinanceMovement.SourceTable,
   FinanceMovement.SourceId,
   FinanceMovement.CancelledMovementId,
   FinanceMovement.CancellationMovementId,
   FinanceMovement.Remarks,
   FinanceMovement.CreatedAt,
   Creator.UserName as CreatedBy,
   Person.Code as Person__Code,
   Person.Name as Person__Name,
   Person.Title as Person__Title,
   CashAccount.Code as CashAccount__Code,
   CashAccount.Name as CashAccount__Name,
   CompanyBankAccount.Code as CompanyBankAccount__Code,
   CompanyBankAccount.Name as CompanyBankAccount__Name,
   Currency.Code as Currency__Code,
   Currency.Name as Currency__Name,
   DocumentType.Code as DocumentType__Code,
   DocumentType.Name as DocumentType__Name,
   COALESCE(CancelledMovement.DocumentCode, '') as CancelledMovement__DocumentCode,
   COALESCE(CancellationMovement.DocumentCode, '') as CancellationMovement__DocumentCode
from
  FinanceMovement
    left join FinanceMovement CancelledMovement on CancelledMovement.Id = FinanceMovement.CancelledMovementId
    left join FinanceMovement CancellationMovement on CancellationMovement.Id = FinanceMovement.CancellationMovementId
    left join Person Person on Person.Id = FinanceMovement.PersonId
    left join CashAccount CashAccount on CashAccount.Id = FinanceMovement.CashAccountId
    left join CompanyBankAccount CompanyBankAccount on CompanyBankAccount.Id = FinanceMovement.CompanyBankAccountId
    left join Currency Currency on Currency.Id = FinanceMovement.CurrencyId
    left join DocumentType DocumentType on DocumentType.Id = FinanceMovement.DocumentTypeId
    left join {DbConfig.SysAppUserTableName} Creator on Creator.Id = FinanceMovement.CreatedBy
";
        ModuleDef Module = DataRegistry.AddModule("FinanceMovement", TitleKey: "Finance Movements", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "FinanceMovement";
        tblTop.KeyField = "Id";
        tblTop.IsUiVisible = false;
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddInteger("TradeTypeId", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).SetDefaultValue("0").LookupSource = nameof(TradeType);
        tblTop.AddString("DocumentTypeId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).LookupSource = "DocumentType";
        tblTop.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("PersonId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).LookupSource = "Person";
        tblTop.AddString("CashAccountId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).LookupSource = "CashAccount";
        tblTop.AddString("CompanyBankAccountId", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI).SetNullable(true).LookupSource = "CompanyBankAccount";
        tblTop.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).LookupSource = "Currency";
        tblTop.AddDecimal("ExchangeRate", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("1");
        tblTop.AddDate("MovementDate", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddDate("DocumentDate", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddInteger("Direction", Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddDecimal("Amount", Decimals: 4, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("0");
        tblTop.AddString("SourceModule", MaxLength: 64, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("SourceTable", MaxLength: 64, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("SourceId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.Hidden).SetNullable(false);
        tblTop.AddString("CancelledMovementId", MaxLength: 40, TitleKey: "Cancels Movement", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).Locator = "FinanceMovement";
        tblTop.AddString("CancellationMovementId", MaxLength: 40, TitleKey: "Cancelled By Movement", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).Locator = "FinanceMovement";
        tblTop.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.ReadOnlyUI).SetNullable(true);
        tblTop.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).LookupSource = DbConfig.SysAppUserTableName;
        TableDef tblCancelledMovement = tblTop.AddJoin("CancelledMovementId", "FinanceMovement", "CancelledMovement", "Id");
        tblCancelledMovement.AddId("Id").SetNullable(false);
        tblCancelledMovement.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        TableDef tblCancellationMovement = tblTop.AddJoin("CancellationMovementId", "FinanceMovement", "CancellationMovement", "Id");
        tblCancellationMovement.AddId("Id").SetNullable(false);
        tblCancellationMovement.AddString("DocumentCode", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Amount", FieldName: "Amount", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("CashAccount__Code", FieldName: "CashAccount__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CashAccount__Name", FieldName: "CashAccount__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("CompanyBankAccount__Code", FieldName: "CompanyBankAccount__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CompanyBankAccount__Name", FieldName: "CompanyBankAccount__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("CreatedAt", FieldName: "CreatedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("Currency__Code", FieldName: "Currency__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Currency__Name", FieldName: "Currency__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Direction", FieldName: "Direction", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("DocumentCode", FieldName: "DocumentCode", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentDate", FieldName: "DocumentDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("DocumentType__Code", FieldName: "DocumentType__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DocumentType__Name", FieldName: "DocumentType__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("ExchangeRate", FieldName: "ExchangeRate", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("MovementDate", FieldName: "MovementDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("Person__Code", FieldName: "Person__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Person__Name", FieldName: "Person__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Person__Title", FieldName: "Person__Title", FilterDataType: DataFieldType.String);
        Select.AddFilter("Remarks", FieldName: "Remarks", FilterDataType: DataFieldType.String);
        Select.AddFilter("SourceModule", FieldName: "SourceModule", FilterDataType: DataFieldType.String);
        Select.AddFilter("SourceTable", FieldName: "SourceTable", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancelledMovement__DocumentCode", FieldName: "CancelledMovement__DocumentCode", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancellationMovement__DocumentCode", FieldName: "CancellationMovement__DocumentCode", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentTypeId"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentCode"] = DataColumnType.Text;
        Select.ColumnTypes["PersonId"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        Select.ColumnTypes["ExchangeRate"] = DataColumnType.Decimal;
        Select.ColumnTypes["MovementDate"] = DataColumnType.Date;
        Select.ColumnTypes["DocumentDate"] = DataColumnType.Date;
        Select.ColumnTypes["Direction"] = DataColumnType.Integer;
        Select.ColumnTypes["Amount"] = DataColumnType.Currency;
        Select.ColumnTypes["SourceModule"] = DataColumnType.Text;
        Select.ColumnTypes["SourceTable"] = DataColumnType.Text;
        Select.ColumnTypes["SourceId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledMovementId"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationMovementId"] = DataColumnType.Text;
        Select.ColumnTypes["CancelledMovement__DocumentCode"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationMovement__DocumentCode"] = DataColumnType.Text;
        Select.ColumnTypes["Remarks"] = DataColumnType.Text;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Person__Title"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccount__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CashAccount__Name"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccount__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBankAccount__Name"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Name"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DocumentType__Name"] = DataColumnType.Text;
    }
}
