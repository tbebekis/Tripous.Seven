namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    /// <summary>Registers fixed assets and their four detail tables.</summary>
    static void RegisterFixedAsset()
    {
        string SqlText = @"
select
   FixedAsset.Id,
   FixedAsset.Code,
   FixedAsset.Name,
   FixedAsset.AssetCategoryId,
   FixedAsset.AssetLocationId,
   FixedAsset.AssetDepreciationMethodId,
   FixedAsset.PurchaseDate,
   FixedAsset.PurchaseValue,
   FixedAsset.UsefulLifeMonths,
   FixedAsset.DepreciationRate,
   FixedAsset.SerialNumber,
   FixedAsset.Manufacturer,
   FixedAsset.Model,
   FixedAsset.IsActive,
   AssetCategory.Name as AssetCategory__Name,
   AssetLocation.Name as AssetLocation__Name,
   AssetDepreciationMethod.Name as AssetDepreciationMethod__Name
from
  FixedAsset
    left join AssetCategory AssetCategory on AssetCategory.Id = FixedAsset.AssetCategoryId
    left join AssetLocation AssetLocation on AssetLocation.Id = FixedAsset.AssetLocationId
    left join AssetDepreciationMethod AssetDepreciationMethod on AssetDepreciationMethod.Id = FixedAsset.AssetDepreciationMethodId
";
        ModuleDef Module = DataRegistry.AddModule("FixedAsset", TitleKey: "Fixed Assets", ListSelectSql: SqlText);
        Module.CodeProvider = "FixedAsset";
        TableDef tblTop = Module.Table;
        tblTop.Name = "FixedAsset";
        tblTop.KeyField = "Id";
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("AssetCategoryId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "AssetCategory";
        tblTop.AddString("AssetLocationId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).LookupSource = "AssetLocation";
        tblTop.AddString("AssetDepreciationMethodId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "AssetDepreciationMethod";
        tblTop.AddDate("PurchaseDate", Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddDecimal("PurchaseValue", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddInteger("UsefulLifeMonths", Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddDecimal("DepreciationRate", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddString("SerialNumber", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddString("Manufacturer", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddString("Model", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblTop.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AssetCategory__Name", FieldName: "AssetCategory__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AssetDepreciationMethod__Name", FieldName: "AssetDepreciationMethod__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AssetLocation__Name", FieldName: "AssetLocation__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("DepreciationRate", FieldName: "DepreciationRate", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
        Select.AddFilter("Manufacturer", FieldName: "Manufacturer", FilterDataType: DataFieldType.String);
        Select.AddFilter("Model", FieldName: "Model", FilterDataType: DataFieldType.String);
        Select.AddFilter("PurchaseDate", FieldName: "PurchaseDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("PurchaseValue", FieldName: "PurchaseValue", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("SerialNumber", FieldName: "SerialNumber", FilterDataType: DataFieldType.String);
        Select.AddFilter("UsefulLifeMonths", FieldName: "UsefulLifeMonths", FilterDataType: DataFieldType.Integer);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["AssetCategoryId"] = DataColumnType.Text;
        Select.ColumnTypes["AssetLocationId"] = DataColumnType.Text;
        Select.ColumnTypes["AssetDepreciationMethodId"] = DataColumnType.Text;
        Select.ColumnTypes["PurchaseDate"] = DataColumnType.Date;
        Select.ColumnTypes["PurchaseValue"] = DataColumnType.Decimal;
        Select.ColumnTypes["UsefulLifeMonths"] = DataColumnType.Integer;
        Select.ColumnTypes["DepreciationRate"] = DataColumnType.Decimal;
        Select.ColumnTypes["SerialNumber"] = DataColumnType.Text;
        Select.ColumnTypes["Manufacturer"] = DataColumnType.Text;
        Select.ColumnTypes["Model"] = DataColumnType.Text;
        Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        Select.ColumnTypes["AssetCategory__Name"] = DataColumnType.Text;
        Select.ColumnTypes["AssetLocation__Name"] = DataColumnType.Text;
        Select.ColumnTypes["AssetDepreciationMethod__Name"] = DataColumnType.Text;
        TableDef tblAssetAssignment = tblTop.AddDetail("AssetAssignment", "Id", "FixedAssetId");
        tblAssetAssignment.KeyField = "Id";
        tblAssetAssignment.AddId("Id").SetNullable(false);
        tblAssetAssignment.AddString("FixedAssetId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblAssetAssignment.AddString("PersonId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true);
        tblAssetAssignment.AddDate("AssignmentDate", Flags: FieldFlags.None).SetNullable(true);
        tblAssetAssignment.AddDate("ReturnDate", Flags: FieldFlags.None).SetNullable(true);
        tblAssetAssignment.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblPerson = tblAssetAssignment.AddJoin("PersonId", "Person", "Person", "Id");
        tblAssetAssignment.Fields.Get("PersonId").Locator = "Employee";
        tblPerson.AddId("Id").SetNullable(false);
        tblPerson.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit).SetNullable(false);
        tblPerson.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblPerson.AddString("PostalCode", MaxLength: 16, Flags: FieldFlags.None).SetNullable(true).SetGroup("Address");
        tblPerson.AddString("IconName", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Appearance");
        TableDef tblAssetMaintenance = tblTop.AddDetail("AssetMaintenance", "Id", "FixedAssetId");
        tblAssetMaintenance.KeyField = "Id";
        tblAssetMaintenance.AddId("Id").SetNullable(false);
        tblAssetMaintenance.AddString("FixedAssetId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblAssetMaintenance.AddDate("Date", Flags: FieldFlags.Required).SetNullable(false);
        tblAssetMaintenance.AddString("Description", MaxLength: 255, Flags: FieldFlags.Required).SetNullable(false);
        tblAssetMaintenance.AddDecimal("Cost", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblAssetMaintenance.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblAssetDocument = tblTop.AddDetail("AssetDocument", "Id", "FixedAssetId");
        tblAssetDocument.KeyField = "Id";
        tblAssetDocument.AddId("Id").SetNullable(false);
        tblAssetDocument.AddString("FixedAssetId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblAssetDocument.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblAssetDocument.AddString("FileName", MaxLength: 255, Flags: FieldFlags.None).SetNullable(true);
        tblAssetDocument.AddString("Description", MaxLength: 255, Flags: FieldFlags.None).SetNullable(true);
        tblAssetDocument.AddTextBlob("BlobText", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo();
        TableDef tblAssetInsurance = tblTop.AddDetail("AssetInsurance", "Id", "FixedAssetId");
        tblAssetInsurance.KeyField = "Id";
        tblAssetInsurance.AddId("Id").SetNullable(false);
        tblAssetInsurance.AddString("FixedAssetId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblAssetInsurance.AddString("PolicyNumber", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true);
        tblAssetInsurance.AddDate("StartDate", Flags: FieldFlags.None).SetNullable(true);
        tblAssetInsurance.AddDate("EndDate", Flags: FieldFlags.None).SetNullable(true);
        tblAssetInsurance.AddDecimal("Amount", Decimals: 4, Flags: FieldFlags.None).SetNullable(true);
        tblAssetInsurance.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
        tblAssetInsurance.AddTextBlob("Notes", Flags: FieldFlags.None).SetNullable(true);
    }
}
