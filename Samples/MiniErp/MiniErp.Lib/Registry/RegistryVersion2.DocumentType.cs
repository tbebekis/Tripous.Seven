namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>Registers document type configuration and its posting options.</summary>
    static void RegisterDocumentType()
    {
        string SqlText = $@"
select
   DocumentType.Id,
   DocumentType.Code,
   DocumentType.Name,
   DocumentType.TradeTypeId,
   case
      when DocumentType.TradeTypeId = 0 then 'None'
      when DocumentType.TradeTypeId = 1 then 'Sales'
      when DocumentType.TradeTypeId = 2 then 'Purchases'
      when DocumentType.TradeTypeId = 3 then 'Warehouse'
      when DocumentType.TradeTypeId = 4 then 'Financial'
      when DocumentType.TradeTypeId = 5 then 'Accounting'
      else ''
   end as TradeType,
   DocumentType.NumberSeriesId,
   DocumentType.ModuleName,
   DocumentType.IsActive,
   DocumentType.IsSystem,
   DocumentType.AllowManualNumber,
   DocumentType.AutoComplete,
   DocumentType.AffectsStock,
   DocumentType.AffectsFinancial,
   DocumentType.AffectsAccounting,
   DocumentType.StockDirection,
   DocumentType.FinancialDirection,
   DocumentType.AccountingDirection,
   DocumentType.IsCancellation,
   DocumentType.CancellationTargetId,
   DocumentType.PrintTemplate,
   DocumentType.ReportName,
   DocumentType.DisplayOrder,
   NumberSeries.Code as NumberSeries__Code,
   NumberSeries.Name as NumberSeries__Name,
   COALESCE(CancellationTarget.Code, '') as CancellationTarget__Code,
   COALESCE(CancellationTarget.Name, '') as CancellationTarget__Name
from
  DocumentType
    left join DocumentType CancellationTarget on CancellationTarget.Id = DocumentType.CancellationTargetId
    left join {DbConfig.SysNumberSeriesTableName} NumberSeries on NumberSeries.Id = DocumentType.NumberSeriesId
";
        ModuleDef Module = DataRegistry.AddModule("DocumentType", TitleKey: "Document Types", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "DocumentType";
        tblTop.KeyField = "Id";
        tblTop.FieldGroups.AddRange(["Posting", "Cancellation", "Output", "Appearance", "Notes"]);
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddInteger("TradeTypeId", TitleKey: "Trade Type", Flags: FieldFlags.Required).SetNullable(false).LookupSource = nameof(TradeType);
        tblTop.AddString("NumberSeriesId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = DbConfig.SysNumberSeriesTableName;
        tblTop.AddString("ModuleName", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "ModuleName";
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddBoolean("IsSystem", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("AllowManualNumber", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("AutoComplete", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("AffectsStock", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false").SetGroup("Posting");
        tblTop.AddBoolean("AffectsFinancial", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false").SetGroup("Posting");
        tblTop.AddBoolean("AffectsAccounting", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false").SetGroup("Posting");
        tblTop.AddInteger("StockDirection", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").SetGroup("Posting");
        tblTop.AddInteger("FinancialDirection", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").SetGroup("Posting");
        tblTop.AddInteger("AccountingDirection", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").SetGroup("Posting");
        tblTop.AddBoolean("IsCancellation", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false").SetGroup("Cancellation");
        tblTop.AddString("CancellationTargetId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Cancellation").LookupSource = "DocumentType";
        tblTop.AddString("PrintTemplate", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Output");
        tblTop.AddString("ReportName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Output");
        tblTop.AddInteger("DisplayOrder", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo().SetGroup("Notes");
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AccountingDirection", FieldName: "AccountingDirection", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("AffectsAccounting", FieldName: "AffectsAccounting", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("AffectsFinancial", FieldName: "AffectsFinancial", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("AffectsStock", FieldName: "AffectsStock", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("AllowManualNumber", FieldName: "AllowManualNumber", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("AutoComplete", FieldName: "AutoComplete", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DisplayOrder", FieldName: "DisplayOrder", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("FinancialDirection", FieldName: "FinancialDirection", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsCancellation", FieldName: "IsCancellation", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsSystem", FieldName: "IsSystem", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("ModuleName", FieldName: "ModuleName", FilterDataType: DataFieldType.String);
        Select.AddFilter("NumberSeries__Code", FieldName: "NumberSeries__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("NumberSeries__Name", FieldName: "NumberSeries__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("PrintTemplate", FieldName: "PrintTemplate", FilterDataType: DataFieldType.String);
        Select.AddFilter("ReportName", FieldName: "ReportName", FilterDataType: DataFieldType.String);
        Select.AddFilter("StockDirection", FieldName: "StockDirection", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("TradeType", FieldName: "TradeType", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancellationTarget__Code", FieldName: "CancellationTarget__Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CancellationTarget__Name", FieldName: "CancellationTarget__Name", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["TradeTypeId"] = DataColumnType.Integer;
        Select.ColumnTypes["TradeType"] = DataColumnType.Text;
        Select.ColumnTypes["NumberSeriesId"] = DataColumnType.Text;
        Select.ColumnTypes["ModuleName"] = DataColumnType.Text;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsSystem"] = DataColumnType.Boolean;
        Select.ColumnTypes["AllowManualNumber"] = DataColumnType.Boolean;
        Select.ColumnTypes["AutoComplete"] = DataColumnType.Boolean;
        Select.ColumnTypes["AffectsStock"] = DataColumnType.Boolean;
        Select.ColumnTypes["AffectsFinancial"] = DataColumnType.Boolean;
        Select.ColumnTypes["AffectsAccounting"] = DataColumnType.Boolean;
        Select.ColumnTypes["StockDirection"] = DataColumnType.Integer;
        Select.ColumnTypes["FinancialDirection"] = DataColumnType.Integer;
        Select.ColumnTypes["AccountingDirection"] = DataColumnType.Integer;
        Select.ColumnTypes["IsCancellation"] = DataColumnType.Boolean;
        Select.ColumnTypes["CancellationTargetId"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationTarget__Code"] = DataColumnType.Text;
        Select.ColumnTypes["CancellationTarget__Name"] = DataColumnType.Text;
        Select.ColumnTypes["PrintTemplate"] = DataColumnType.Text;
        Select.ColumnTypes["ReportName"] = DataColumnType.Text;
        Select.ColumnTypes["DisplayOrder"] = DataColumnType.Integer;
        Select.ColumnTypes["NumberSeries__Code"] = DataColumnType.Text;
        Select.ColumnTypes["NumberSeries__Name"] = DataColumnType.Text;
    }
}
