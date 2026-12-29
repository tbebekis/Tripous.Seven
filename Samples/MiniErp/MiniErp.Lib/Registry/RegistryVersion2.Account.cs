namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>Registers the chart of accounts.</summary>
    static void RegisterAccount()
    {
        string SqlText = @"
select
   Account.Id,
   Account.Code,
   Account.Name,
   Account.ParentAccountId,
   Account.AccountTypeId,
   case
      when Account.AccountTypeId = 0 then 'None'
      when Account.AccountTypeId = 1 then 'Asset'
      when Account.AccountTypeId = 2 then 'Liability'
      when Account.AccountTypeId = 3 then 'Equity'
      when Account.AccountTypeId = 4 then 'Revenue'
      when Account.AccountTypeId = 5 then 'Expense'
      else ''
   end as AccountType,
   Account.NormalBalanceId,
   case
      when Account.NormalBalanceId = 0 then 'None'
      when Account.NormalBalanceId = 1 then 'Debit'
      when Account.NormalBalanceId = 2 then 'Credit'
      else ''
   end as NormalBalance,
   Account.IsPosting,
   Account.IsActive,
   COALESCE(ParentAccount.Code, '') as ParentAccount__Code,
   COALESCE(ParentAccount.Name, '') as ParentAccount__Name
from
  Account
    left join Account ParentAccount on ParentAccount.Id = Account.ParentAccountId
order by Account.Code";
        ModuleDef Module = DataRegistry.AddModule("Account", TitleKey: "Accounts", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "Account";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("ParentAccountId", MaxLength: 40, TitleKey: "Parent Account").LookupSource = "AccountParent";
        tblTop.AddInteger("AccountTypeId", TitleKey: "AccountType", Flags: FieldFlags.Required).SetNullable(false).LookupSource = nameof(AccountType);
        tblTop.AddInteger("NormalBalanceId", TitleKey: "NormalBalance", Flags: FieldFlags.Required).SetNullable(false).LookupSource = nameof(NormalBalance);
        tblTop.AddBoolean("IsPosting", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AccountType", FieldName: "AccountType", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsPosting", FieldName: "IsPosting", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("NormalBalance", FieldName: "NormalBalance", FilterDataType: DataFieldType.String);
        Select.AddFilter("ParentAccount__Code", FieldName: "ParentAccount__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("ParentAccount__Name", FieldName: "ParentAccount__Name", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["ParentAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["ParentAccount__Code"] = DataColumnType.Text;
        Select.ColumnTypes["ParentAccount__Name"] = DataColumnType.Text;
        Select.ColumnTypes["AccountTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["AccountType"] = DataColumnType.Text;
        Select.ColumnTypes["NormalBalanceId"] = DataColumnType.Integer;
        Select.ColumnTypes["NormalBalance"] = DataColumnType.Text;
        Select.ColumnTypes["IsPosting"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }
}
