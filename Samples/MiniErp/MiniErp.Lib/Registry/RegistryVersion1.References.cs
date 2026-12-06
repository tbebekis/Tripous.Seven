namespace MiniErp.Lib;

public partial class RegistryVersion1
{
    /// <summary>
    /// Registers a reference table with a name and any code and status fields defined by its schema.
    /// </summary>
    static ModuleDef RegisterReference(string Name, string Title, bool HasCode = false, bool HasActive = false, bool Numbered = false)
    {
        string CodeColumn = HasCode ? ", Code" : "";
        string ActiveColumn = HasActive ? ", IsActive" : "";
        string SqlText = $@"
select Id{CodeColumn}, Name{ActiveColumn}
from {Name}";
        ModuleDef Module = DataRegistry.AddModule(Name, TitleKey: Title, ListSelectSql: SqlText);
        TableDef tblTop = Module.Table;
        tblTop.Name = Name;
        tblTop.KeyField = "Id";
        tblTop.AddId().SetNullable(false);

        SelectDef Select = Module.SelectList[0];
        Select.ColumnTypes["Id"] = DataColumnType.Text;
        if (HasCode)
        {
            FieldFlags CodeFlags = FieldFlags.Required | FieldFlags.ReadOnlyEdit;
            if (Numbered)
            {
                Module.CodeProvider = Name;
                CodeFlags |= FieldFlags.ReadOnlyUI;
            }
            tblTop.AddString("Code", MaxLength: 40, Flags: CodeFlags).SetNullable(false);
            Select.ColumnTypes["Code"] = DataColumnType.Text;
        }

        tblTop.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        Select.AddFilter("Name", FieldName: "Name", FilterDataType: DataFieldType.String);
        Select.ColumnTypes["Name"] = DataColumnType.Text;
        if (HasCode)
        {
            Select.AddFilter("Code", FieldName: "Code", FilterDataType: DataFieldType.String);
        }

        if (HasActive)
        {
            tblTop.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
            Select.AddFilter("IsActive", FieldName: "IsActive", FilterDataType: DataFieldType.Boolean);
            Select.ColumnTypes["IsActive"] = DataColumnType.Boolean;
        }

        return Module;
    }

    /// <summary>Registers product dimensions with their selectable values.</summary>
    static void RegisterProductDimension()
    {
        ModuleDef Module = RegisterReference("ProductDimension", "Product Dimensions", HasActive: true);
        TableDef tblValues = Module.Table.AddDetail("ProductDimensionValue", "Id", "ProductDimensionId");
        tblValues.KeyField = "Id";
        tblValues.AddId().SetNullable(false);
        tblValues.AddString("ProductDimensionId", MaxLength: 40, Flags: FieldFlags.Required | FieldFlags.Hidden).SetNullable(false);
        tblValues.AddString("Name", MaxLength: 96, Flags: FieldFlags.Required).SetNullable(false);
        tblValues.AddBoolean("IsActive", Flags: FieldFlags.Required).SetNullable(false).SetDefaultValue("true");
    }
}
