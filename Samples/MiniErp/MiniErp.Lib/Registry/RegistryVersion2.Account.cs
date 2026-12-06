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
   Account.AccountTypeId as AccountType,
   Account.NormalBalanceId as NormalBalance,
   Account.IsPosting,
   Account.IsActive
from
  Account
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
        Select.AddFilter("AccountType", FieldName: "AccountType", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsPosting", FieldName: "IsPosting", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("NormalBalance", FieldName: "NormalBalance", FilterDataType: DataFieldType.Integer);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["ParentAccountId"] = DataColumnType.Text;
        Select.ColumnTypes["AccountType"] = DataColumnType.Integer;
        Select.ColumnTypes["NormalBalance"] = DataColumnType.Integer;
        Select.ColumnTypes["IsPosting"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }
}
