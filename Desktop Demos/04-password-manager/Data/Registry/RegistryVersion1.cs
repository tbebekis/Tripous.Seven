namespace PasswordManager.Data;

/// <summary>
/// Registers version 1 descriptors.
/// </summary>
public partial class RegistryVersion1 : RegistryVersion
{
    // ● private
    /// <summary>
    /// Registers the category lookup module.
    /// </summary>
    private void RegisterCategoryModule()
    {
        string SqlText = @"
                         select
                             Id
                            ,Name
                            ,DisplayOrder
                         from
                             Category
                         order by
                             DisplayOrder
";
        ModuleDef Module = DataRegistry.AddModule("Category", TitleKey: "Categories", ListSelectSql: SqlText, IsSingleSelect: true);
        TableDef Table = Module.Table;
        Table.Name = "Category";
        Table.AddIntegerId();
        Table.AddString("Name", 64, Flags: FieldFlags.Required | FieldFlags.Searchable);
        Table.AddInteger("DisplayOrder", Flags: FieldFlags.Required);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Name", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
    }
    /// <summary>
    /// Registers the credential module.
    /// </summary>
    private void RegisterCredentialModule()
    {
        string SqlText = @"
                         select
                             c.Id
                            ,c.Title
                            ,c.UserName
                            ,c.Url
                            ,cat.Name as Category
                            ,c.CreatedAt
                            ,c.UpdatedAt
                         from
                             Credential c
                                left join Category cat on cat.Id = c.CategoryId
                         order by
                             c.Title
";
        ModuleDef Module = DataRegistry.AddModule("Credential", TitleKey: "Credentials", ClassName: typeof(CredentialDataModule).FullName, ListSelectSql: SqlText, IsSingleSelect: true);
        TableDef Table = Module.Table;
        Table.Name = "Credential";
        Table.AddId();
        Table.AddInteger("CategoryId", TitleKey: "Category", Flags: FieldFlags.Required).LookupSource = "Category";
        Table.AddString("Title", 128, Flags: FieldFlags.Required | FieldFlags.Searchable);
        Table.AddString("UserName", 128, Flags: FieldFlags.Searchable);
        Table.AddString("Url", 512, Flags: FieldFlags.Searchable);
        Table.AddTextBlob("Password", Flags: FieldFlags.Memo).SetMemo();
        Table.AddTextBlob("Notes", Flags: FieldFlags.Memo).SetMemo();
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.ReadOnlyEdit);
        Table.AddDateTime("UpdatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.ReadOnlyEdit);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Title", FieldName: "c.Title", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("UserName", FieldName: "c.UserName", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("Url", FieldName: "c.Url", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("Category", FieldName: "cat.Name", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("UpdatedAt", FieldName: "c.UpdatedAt", FilterDataType: DataFieldType.DateTime, ConditionOp: ConditionOp.Between);
    }

    // ● public
    /// <summary>
    /// Registers lookup definitions.
    /// </summary>
    public override void RegisterLookupSources()
    {
        LookupDef Lookup = DataRegistry.AddLookup("Category");
        Lookup.TableName = "Category";
        Lookup.Form = "Category";
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "Name";
    }
    /// <summary>
    /// Registers module definitions.
    /// </summary>
    public override void RegisterModules()
    {
        SystemDefs.RegisterSysLogModule();
        SystemDefs.RegisterConfigModule();
        RegisterCategoryModule();
        RegisterCredentialModule();
    }
    /// <summary>
    /// Registers form definitions.
    /// </summary>
    public override void RegisterForms()
    {
        DesktopRegistry.AddForm("Category", TitleKey: "Categories", Module: "Category", Group: "Vault");
        DesktopRegistry.AddForm("Credential", TitleKey: "Credentials", Module: "Credential", Group: "Vault");
    }
    /// <summary>
    /// Registers sample configuration property definitions.
    /// </summary>
    public override void RegisterConfigProperties()
    {
        ConfigPropertyDef Property = DataRegistry.AddConfigProperty("PasswordManager.KdfIterations");
        Property.TitleKey = "KDF Iterations";
        Property.GroupName = "Vault Security";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Integer;
        Property.DefaultValue = "100000";
        Property = DataRegistry.AddConfigProperty("PasswordManager.MinimumPasswordLength");
        Property.TitleKey = "Minimum Master Password Length";
        Property.GroupName = "Vault Security";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Integer;
        Property.DefaultValue = "8";
        Property = DataRegistry.AddConfigProperty("PasswordManager.AutoOpenCredentialList");
        Property.TitleKey = "Auto Open Credential List";
        Property.GroupName = "Password Manager";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Boolean;
        Property.DefaultValue = "true";
    }

    // ● properties
    /// <summary>
    /// Gets the registry version number.
    /// </summary>
    public override int VersionNumber => 1;
}
