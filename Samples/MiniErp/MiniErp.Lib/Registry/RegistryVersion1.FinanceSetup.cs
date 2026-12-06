namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    /// <summary>Registers cash accounts.</summary>
    static void RegisterCashAccount()
    {
        string SqlText = @"
select
   CashAccount.Id,
   CashAccount.Code,
   CashAccount.Name,
   CashAccount.CurrencyId,
   CashAccount.CompanyBranchId,
   CashAccount.Balance,
   CashAccount.IsActive,
   Currency.Code as Currency__Code,
   Currency.Name as Currency__Name,
   CompanyBranch.Code as CompanyBranch__Code,
   CompanyBranch.Name as CompanyBranch__Name
from
  CashAccount
    left join Currency Currency on Currency.Id = CashAccount.CurrencyId
    left join CompanyBranch CompanyBranch on CompanyBranch.Id = CashAccount.CompanyBranchId
";
        ModuleDef Module = DataRegistry.AddModule("CashAccount", TitleKey: "Cash Accounts", ListSelectSql: SqlText);
        Module.CodeProvider = "CashAccount";
        TableDef tblTop = Module.Table;
        tblTop.Name = "CashAccount";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("CurrencyId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "Currency";
        tblTop.AddString("CompanyBranchId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "CompanyBranch";
        tblTop.AddDecimal("Balance", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Balance", FieldName: "Balance", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CompanyBranch__Code", FieldName: "CompanyBranch__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CompanyBranch__Name", FieldName: "CompanyBranch__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Currency__Code", FieldName: "Currency__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Currency__Name", FieldName: "Currency__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["CurrencyId"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBranchId"] = DataColumnType.Text;
        Select.ColumnTypes["Balance"] = DataColumnType.Currency;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.ColumnTypes["Currency__Code"] = DataColumnType.Text;
        Select.ColumnTypes["Currency__Name"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBranch__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CompanyBranch__Name"] = DataColumnType.Text;
    }

    /// <summary>Registers fiscal years.</summary>
    static void RegisterFiscalYear()
    {
        string SqlText = @"
select
   FiscalYear.Id,
   FiscalYear.Code,
   FiscalYear.Name,
   FiscalYear.StartDate,
   FiscalYear.EndDate,
   FiscalYear.IsActive,
   FiscalYear.IsClosed
from
  FiscalYear
";
        ModuleDef Module = DataRegistry.AddModule("FiscalYear", TitleKey: "Fiscal Years", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "FiscalYear";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddDate("StartDate", Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddDate("EndDate", Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddBoolean("IsClosed", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("EndDate", FieldName: "EndDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsClosed", FieldName: "IsClosed", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("StartDate", FieldName: "StartDate", FilterDataType: DataFieldType.Date);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["StartDate"] = DataColumnType.Date;
        Select.ColumnTypes["EndDate"] = DataColumnType.Date;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsClosed"] = DataColumnType.Boolean;
        TableDef tblFiscalPeriod = tblTop.AddDetail("FiscalPeriod", "Id", "YearId");
        tblFiscalPeriod.KeyField = "Id";
        tblFiscalPeriod.AddId("Id").SetNullable(false);
        tblFiscalPeriod.AddString("YearId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblFiscalPeriod.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblFiscalPeriod.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblFiscalPeriod.AddInteger("PeriodNo", Flags: FieldFlags.Required).SetNullable(false);
        tblFiscalPeriod.AddDate("StartDate", Flags: FieldFlags.Required).SetNullable(false);
        tblFiscalPeriod.AddDate("EndDate", Flags: FieldFlags.Required).SetNullable(false);
        tblFiscalPeriod.AddBoolean("IsClosed", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblFiscalPeriod.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
    }
}
