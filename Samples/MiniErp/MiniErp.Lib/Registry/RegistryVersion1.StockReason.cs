namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    /// <summary>Registers reasons for stock movements.</summary>
    static void RegisterStockReason()
    {
        string SqlText = @"
select
   StockReason.Id,
   StockReason.Code,
   StockReason.Name,
   StockReason.StockDirection,
   StockReason.AffectsCost,
   StockReason.RequiresRemarks,
   StockReason.IsSystem,
   StockReason.IsActive,
   StockReason.Color,
   StockReason.IconName
from
  StockReason
";
        ModuleDef Module = DataRegistry.AddModule("StockReason", TitleKey: "Stock Reasons", ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = "StockReason";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddInteger("StockDirection", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblTop.AddBoolean("AffectsCost", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("RequiresRemarks", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("IsSystem", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("false");
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddString("Color", MaxLength: 32, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true);
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AffectsCost", FieldName: "AffectsCost", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("Color", FieldName: "Color", FilterDataType: DataFieldType.String);
        Select.AddFilter("IconName", FieldName: "IconName", FilterDataType: DataFieldType.String);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("IsSystem", FieldName: "IsSystem", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("RequiresRemarks", FieldName: "RequiresRemarks", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("StockDirection", FieldName: "StockDirection", FilterDataType: DataFieldType.Integer);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["StockDirection"] = DataColumnType.Integer;
        Select.ColumnTypes["AffectsCost"] = DataColumnType.Boolean;
        Select.ColumnTypes["RequiresRemarks"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsSystem"] = DataColumnType.Boolean;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.ColumnTypes["Color"] = DataColumnType.Text;
        Select.ColumnTypes["IconName"] = DataColumnType.Text;
    }
}
