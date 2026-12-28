namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    /// <summary>Registers tax clauses.</summary>
    static void RegisterTaxClause()
    {
        string SqlText = @"
select
   TaxClause.Id,
   TaxClause.Code,
   TaxClause.Name,
   TaxClause.ClauseText,
   TaxClause.IsActive
from
  TaxClause
";
        ModuleDef Module = DataRegistry.AddModule("TaxClause", TitleKey: "Tax Clauses", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "TaxClause";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("ClauseText", MaxLength: 512, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("ClauseText", FieldName: "ClauseText", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["ClauseText"] = DataColumnType.Text;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }

    /// <summary>Registers tax rates.</summary>
    static void RegisterTaxRate()
    {
        string SqlText = @"
select
   TaxRate.Id,
   TaxRate.Code,
   TaxRate.Name,
   TaxRate.TaxTypeId,
   case
      when TaxRate.TaxTypeId = 0 then 'None'
      when TaxRate.TaxTypeId = 1 then 'Vat'
      when TaxRate.TaxTypeId = 2 then 'SalesTax'
      when TaxRate.TaxTypeId = 3 then 'Gst'
      when TaxRate.TaxTypeId = 4 then 'Other'
      else ''
   end as TaxType,
   TaxRate.TaxPercent,
   TaxRate.IsActive
from
  TaxRate
";
        ModuleDef Module = DataRegistry.AddModule("TaxRate", TitleKey: "Tax Rates", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "TaxRate";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddInteger("TaxTypeId", TitleKey: "TaxType", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("1").LookupSource = nameof(TaxType);
        tblTop.AddDecimal("TaxPercent", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("TaxPercent", FieldName: "TaxPercent", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("TaxType", FieldName: "TaxType", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["TaxTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TaxType"] = DataColumnType.Text;
        Select.ColumnTypes["TaxPercent"] = DataColumnType.Decimal;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
    }

    /// <summary>Registers tax rules.</summary>
    static void RegisterTaxRule()
    {
        string SqlText = @"
select
   TaxRule.Id,
   TaxRule.Code,
   TaxRule.Name,
   TaxRule.TaxBusinessGroupId,
   TaxRule.TaxProductGroupId,
   TaxRule.OriginTaxJurisdictionId,
   TaxRule.DestinationTaxJurisdictionId,
   TaxRule.TaxRateId,
   TaxRule.TaxClauseId,
   TaxRule.TradeTypeId,
   case
      when TaxRule.TradeTypeId = 0 then 'None'
      when TaxRule.TradeTypeId = 1 then 'Sales'
      when TaxRule.TradeTypeId = 2 then 'Purchases'
      when TaxRule.TradeTypeId = 3 then 'Warehouse'
      when TaxRule.TradeTypeId = 4 then 'Financial'
      when TaxRule.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   TaxRule.TaxCalculationTypeId,
   case
      when TaxRule.TaxCalculationTypeId = 0 then 'None'
      when TaxRule.TaxCalculationTypeId = 1 then 'Percentage'
      when TaxRule.TaxCalculationTypeId = 2 then 'TaxOnTax'
      else ''
   end as TaxCalculationType,
   TaxRule.Priority,
   TaxRule.IsExempt,
   TaxRule.IsReverseCharge,
   TaxRule.ValidFrom,
   TaxRule.ValidTo,
   TaxRule.IsActive,
   TaxBusinessGroup.Code as TaxBusinessGroup__Code,
   TaxBusinessGroup.Name as TaxBusinessGroup__Name,
   TaxProductGroup.Code as TaxProductGroup__Code,
   TaxProductGroup.Name as TaxProductGroup__Name,
   OriginTaxJurisdiction.Code as OriginTaxJurisdiction__Code,
   OriginTaxJurisdiction.Name as OriginTaxJurisdiction__Name,
   DestinationTaxJurisdiction.Code as DestinationTaxJurisdiction__Code,
   DestinationTaxJurisdiction.Name as DestinationTaxJurisdiction__Name,
   TaxRate.Code as TaxRate__Code,
   TaxRate.Name as TaxRate__Name,
   TaxClause.Code as TaxClause__Code,
   TaxClause.Name as TaxClause__Name
from
  TaxRule
    left join TaxBusinessGroup TaxBusinessGroup on TaxBusinessGroup.Id = TaxRule.TaxBusinessGroupId
    left join TaxProductGroup TaxProductGroup on TaxProductGroup.Id = TaxRule.TaxProductGroupId
    left join TaxJurisdiction OriginTaxJurisdiction on OriginTaxJurisdiction.Id = TaxRule.OriginTaxJurisdictionId
    left join TaxJurisdiction DestinationTaxJurisdiction on DestinationTaxJurisdiction.Id = TaxRule.DestinationTaxJurisdictionId
    left join TaxRate TaxRate on TaxRate.Id = TaxRule.TaxRateId
    left join TaxClause TaxClause on TaxClause.Id = TaxRule.TaxClauseId
";
        ModuleDef Module = DataRegistry.AddModule("TaxRule", TitleKey: "Tax Rules", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "TaxRule";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("TaxBusinessGroupId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "TaxBusinessGroup";
        tblTop.AddString("TaxProductGroupId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "TaxProductGroup";
        tblTop.AddString("OriginTaxJurisdictionId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "TaxJurisdiction";
        tblTop.AddString("DestinationTaxJurisdictionId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "TaxJurisdiction";
        tblTop.AddString("TaxRateId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "TaxRate";
        tblTop.AddString("TaxClauseId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "TaxClause";
        tblTop.AddInteger("TradeTypeId", TitleKey: "TradeType", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").LookupSource = nameof(TradeType);
        tblTop.AddInteger("TaxCalculationTypeId", TitleKey: "TaxCalculationType", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("1").LookupSource = nameof(TaxCalculationType);
        tblTop.AddInteger("Priority", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblTop.AddBoolean("IsExempt", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("IsReverseCharge", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddDate("ValidFrom", Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddDate("ValidTo", Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DestinationTaxJurisdiction__Code", FieldName: "DestinationTaxJurisdiction__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DestinationTaxJurisdiction__Name", FieldName: "DestinationTaxJurisdiction__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsExempt", FieldName: "IsExempt", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsReverseCharge", FieldName: "IsReverseCharge", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("OriginTaxJurisdiction__Code", FieldName: "OriginTaxJurisdiction__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("OriginTaxJurisdiction__Name", FieldName: "OriginTaxJurisdiction__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Priority", FieldName: "Priority", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("TaxBusinessGroup__Code", FieldName: "TaxBusinessGroup__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxBusinessGroup__Name", FieldName: "TaxBusinessGroup__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxCalculationType", FieldName: "TaxCalculationType", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxClause__Code", FieldName: "TaxClause__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxClause__Name", FieldName: "TaxClause__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxProductGroup__Code", FieldName: "TaxProductGroup__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxProductGroup__Name", FieldName: "TaxProductGroup__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxRate__Code", FieldName: "TaxRate__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("TaxRate__Name", FieldName: "TaxRate__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("ValidFrom", FieldName: "ValidFrom", FilterDataType: DataFieldType.Date);
        Select.AddFilter("ValidTo", FieldName: "ValidTo", FilterDataType: DataFieldType.Date);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["TaxBusinessGroupId"] = DataColumnType.Text;
        Select.ColumnTypes["TaxProductGroupId"] = DataColumnType.Text;
        Select.ColumnTypes["OriginTaxJurisdictionId"] = DataColumnType.Text;
        Select.ColumnTypes["DestinationTaxJurisdictionId"] = DataColumnType.Text;
        Select.ColumnTypes["TaxRateId"] = DataColumnType.Text;
        Select.ColumnTypes["TaxClauseId"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["TaxCalculationTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TaxCalculationType"] = DataColumnType.Text;
        Select.ColumnTypes["Priority"] = DataColumnType.Integer;
        Select.ColumnTypes["IsExempt"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsReverseCharge"] = DataColumnType.Boolean;
        Select.ColumnTypes["ValidFrom"] = DataColumnType.Date;
        Select.ColumnTypes["ValidTo"] = DataColumnType.Date;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.ColumnTypes["TaxBusinessGroup__Code"] = DataColumnType.Text;
        Select.ColumnTypes["TaxBusinessGroup__Name"] = DataColumnType.Text;
        Select.ColumnTypes["TaxProductGroup__Code"] = DataColumnType.Text;
        Select.ColumnTypes["TaxProductGroup__Name"] = DataColumnType.Text;
        Select.ColumnTypes["OriginTaxJurisdiction__Code"] = DataColumnType.Text;
        Select.ColumnTypes["OriginTaxJurisdiction__Name"] = DataColumnType.Text;
        Select.ColumnTypes["DestinationTaxJurisdiction__Code"] = DataColumnType.Text;
        Select.ColumnTypes["DestinationTaxJurisdiction__Name"] = DataColumnType.Text;
        Select.ColumnTypes["TaxRate__Code"] = DataColumnType.Text;
        Select.ColumnTypes["TaxRate__Name"] = DataColumnType.Text;
        Select.ColumnTypes["TaxClause__Code"] = DataColumnType.Text;
        Select.ColumnTypes["TaxClause__Name"] = DataColumnType.Text;
    }
}
