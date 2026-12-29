namespace MiniErp.Lib;

public partial class RegistryVersion2
{
    /// <summary>Registers asset values and their depreciation history.</summary>
    static void RegisterAsset()
    {
        string SqlText = $@"
select
   Asset.Id,
   Asset.Code,
   Asset.Name,
   Asset.AssetCategoryId,
   Asset.AssetLocationId,
   Asset.StatusId,
   case
      when Asset.StatusId = 0 then 'None'
      when Asset.StatusId = 1 then 'Draft'
      when Asset.StatusId = 2 then 'Active'
      when Asset.StatusId = 3 then 'Disposed'
      when Asset.StatusId = 4 then 'Sold'
      when Asset.StatusId = 5 then 'Scrapped'
      else ''
   end as AssetStatus,
   Asset.AcquisitionDate,
   Asset.InServiceDate,
   Asset.AcquisitionCost,
   Asset.DepreciationMethodId,
   Asset.UsefulLifeMonths,
   Asset.SalvageValue,
   Asset.AccumulatedDepreciation,
   Asset.BookValue,
   Asset.SerialNumber,
   Asset.SupplierId,
   Asset.CreatedAt,
   Creator.UserName as CreatedBy,
   Asset.ModifiedAt,
   Modifier.UserName as ModifiedBy,
   AssetCategory.Name as AssetCategory__Name,
   AssetLocation.Name as AssetLocation__Name,
   DepreciationMethod.Name as DepreciationMethod__Name,
   COALESCE(Supplier.SupplierCode, Product.Name) as Supplier__DisplayName
from
  Asset
    left join ProductSupplier Supplier on Supplier.Id = Asset.SupplierId
    left join Product Product on Product.Id = Supplier.ProductId
    left join AssetCategory AssetCategory on AssetCategory.Id = Asset.AssetCategoryId
    left join AssetLocation AssetLocation on AssetLocation.Id = Asset.AssetLocationId
    left join AssetDepreciationMethod DepreciationMethod on DepreciationMethod.Id = Asset.DepreciationMethodId
    left join {DbConfig.SysAppUserTableName} Creator on Creator.Id = Asset.CreatedBy
    left join {DbConfig.SysAppUserTableName} Modifier on Modifier.Id = Asset.ModifiedBy
";
        ModuleDef Module = DataRegistry.AddModule("Asset", TitleKey: "Assets",
            ClassName: typeof(AssetDataModule).FullName, ListSelectSql: SqlText);
        Module.CodeProvider = "Asset";
        TableDef tblTop = Module.Table;
        tblTop.Name = "Asset";
        tblTop.KeyField = "Id";
        tblTop.FieldGroups.AddRange(["Classification", "Acquisition", "Depreciation", "Supplier", "Audit", "Notes"]);
        tblTop.AddId("Id").SetNullable(false);
        tblTop.AddString("Code", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblTop.AddString("AssetCategoryId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).SetGroup("Classification").LookupSource = "AssetCategory";
        tblTop.AddString("AssetLocationId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).SetGroup("Classification").LookupSource = "AssetLocation";
        tblTop.AddInteger("StatusId", TitleKey: "Status", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetDefaultValue("1").LookupSource = nameof(AssetStatus);
        tblTop.AddDate("AcquisitionDate", Flags: FieldFlags.Required).SetNullable(false).SetGroup("Acquisition");
        tblTop.AddDate("InServiceDate", Flags: FieldFlags.None).SetNullable(true).SetGroup("Acquisition");
        tblTop.AddDecimal("AcquisitionCost", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetGroup("Acquisition");
        tblTop.AddString("DepreciationMethodId", MaxLength: 40, Flags: FieldFlags.Required).SetNullable(false).SetGroup("Depreciation").LookupSource = "AssetDepreciationMethod";
        tblTop.AddInteger("UsefulLifeMonths", Flags: FieldFlags.Required).SetNullable(false).SetGroup("Depreciation");
        tblTop.AddDecimal("SalvageValue", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").SetGroup("Depreciation");
        tblTop.AddDecimal("AccumulatedDepreciation", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").SetGroup("Depreciation");
        tblTop.AddDecimal("BookValue", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0").SetGroup("Depreciation");
        tblTop.AddString("SerialNumber", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetGroup("Classification");
        tblTop.AddString("SupplierId", MaxLength: 40, TitleKey: "Product Supplier").SetGroup("Supplier").LookupSource = "AssetProductSupplier";
        tblTop.AddTextBlob("Remarks", Flags: FieldFlags.None).SetNullable(true).SetLargeMemo().SetGroup("Notes");
        tblTop.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false).SetGroup("Audit");
        tblTop.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).SetGroup("Audit").LookupSource = DbConfig.SysAppUserTableName;
        tblTop.AddDateTime("ModifiedAt", Flags: FieldFlags.ReadOnlyUI).SetNullable(true).SetGroup("Audit");
        tblTop.AddString("ModifiedBy", MaxLength: 40, Flags: FieldFlags.ReadOnlyUI)
            .SetNullable(true).SetGroup("Audit").LookupSource = DbConfig.SysAppUserTableName;
        TableDef tblSupplier = tblTop.AddJoin("SupplierId", "ProductSupplier", "Supplier", "Id");
        tblSupplier.AddId("Id").SetNullable(false);
        tblSupplier.AddString("SupplierCode", MaxLength: 96, Flags: FieldFlags.None).SetNullable(true).SetTitleKey("Supplier Product Code");
        SelectDef Select = Module.SelectList[0];
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AccumulatedDepreciation", FieldName: "AccumulatedDepreciation", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("AcquisitionCost", FieldName: "AcquisitionCost", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("AcquisitionDate", FieldName: "AcquisitionDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("AssetCategory__Name", FieldName: "AssetCategory__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AssetLocation__Name", FieldName: "AssetLocation__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("AssetStatus", FieldName: "AssetStatus", FilterDataType: DataFieldType.String);
        Select.AddFilter("BookValue", FieldName: "BookValue", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        Select.AddFilter("CreatedAt", FieldName: "CreatedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("CreatedBy", FieldName: "CreatedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("DepreciationMethod__Name", FieldName: "DepreciationMethod__Name", FilterDataType: DataFieldType.String);
        Select.AddFilter("InServiceDate", FieldName: "InServiceDate", FilterDataType: DataFieldType.Date);
        Select.AddFilter("ModifiedAt", FieldName: "ModifiedAt", FilterDataType: DataFieldType.DateTime);
        Select.AddFilter("ModifiedBy", FieldName: "ModifiedBy", FilterDataType: DataFieldType.String);
        Select.AddFilter("SalvageValue", FieldName: "SalvageValue", FilterDataType: DataFieldType.Decimal);
        Select.AddFilter("SerialNumber", FieldName: "SerialNumber", FilterDataType: DataFieldType.String);
        Select.AddFilter("UsefulLifeMonths", FieldName: "UsefulLifeMonths", FilterDataType: DataFieldType.Integer);
        Select.AddFilter("Supplier__DisplayName", FieldName: "Supplier__DisplayName", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        Select.ColumnTypes["Code"] = DataColumnType.Text;
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        Select.ColumnTypes["AssetCategoryId"] = DataColumnType.Text;
        Select.ColumnTypes["AssetLocationId"] = DataColumnType.Text;
        Select.ColumnTypes["StatusId"] = DataColumnType.Integer;
        Select.ColumnTypes["AssetStatus"] = DataColumnType.Text;
        Select.ColumnTypes["AcquisitionDate"] = DataColumnType.Date;
        Select.ColumnTypes["InServiceDate"] = DataColumnType.Date;
        Select.ColumnTypes["AcquisitionCost"] = DataColumnType.Decimal;
        Select.ColumnTypes["DepreciationMethodId"] = DataColumnType.Text;
        Select.ColumnTypes["UsefulLifeMonths"] = DataColumnType.Integer;
        Select.ColumnTypes["SalvageValue"] = DataColumnType.Decimal;
        Select.ColumnTypes["AccumulatedDepreciation"] = DataColumnType.Decimal;
        Select.ColumnTypes["BookValue"] = DataColumnType.Decimal;
        Select.ColumnTypes["SerialNumber"] = DataColumnType.Text;
        Select.ColumnTypes["SupplierId"] = DataColumnType.Text;
        Select.ColumnTypes["Supplier__DisplayName"] = DataColumnType.Text;
        Select.ColumnTypes["CreatedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["CreatedBy"] = DataColumnType.Text;
        Select.ColumnTypes["ModifiedAt"] = DataColumnType.DateTime;
        Select.ColumnTypes["ModifiedBy"] = DataColumnType.Text;
        Select.ColumnTypes["AssetCategory__Name"] = DataColumnType.Text;
        Select.ColumnTypes["AssetLocation__Name"] = DataColumnType.Text;
        Select.ColumnTypes["DepreciationMethod__Name"] = DataColumnType.Text;
        TableDef tblAssetDepreciationLine = tblTop.AddDetail("AssetDepreciationLine", "Id", "AssetId");
        tblAssetDepreciationLine.KeyField = "Id";
        tblAssetDepreciationLine.AddId("Id").SetNullable(false);
        tblAssetDepreciationLine.AddString("AssetId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblAssetDepreciationLine.AddDate("DepreciationDate", Flags: FieldFlags.Required).SetNullable(false);
        tblAssetDepreciationLine.AddDecimal("DepreciationAmount", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblAssetDepreciationLine.AddDecimal("AccumulatedDepreciation", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblAssetDepreciationLine.AddDecimal("BookValueAfter", Decimals: 4, Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("0");
        tblAssetDepreciationLine.AddString("JournalEntryId", MaxLength: 40, Flags: FieldFlags.None).SetNullable(true).LookupSource = "JournalEntry";
        tblAssetDepreciationLine.AddString("Remarks", MaxLength: 512, Flags: FieldFlags.None).SetNullable(true);
        tblAssetDepreciationLine.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI).SetNullable(false);
        tblAssetDepreciationLine.AddString("CreatedBy", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI)
            .SetNullable(false).LookupSource = DbConfig.SysAppUserTableName;
    }
}
