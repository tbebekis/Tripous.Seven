namespace MiniCrm.Data;

/// <summary>
/// Registers version 1 descriptors.
/// </summary>
public partial class RegistryVersion1 : RegistryVersion
{
    // ● private
    /// <summary>
    /// Registers the activity type lookup module.
    /// </summary>
    private void RegisterActivityTypeModule()
    {
        string SqlText = @"
                         select
                             Id
                            ,Name
                            ,DisplayOrder
                         from
                             ActivityType
                         order by
                             DisplayOrder
";
        ModuleDef Module = DataRegistry.AddModule("ActivityType", TitleKey: "Activity Types", ListSelectSql: SqlText, IsSingleSelect: true);
        TableDef Table = Module.Table;
        Table.Name = "ActivityType";
        Table.AddIntegerId();
        Table.AddString("Name", 64, Flags: FieldFlags.Required | FieldFlags.Searchable);
        Table.AddInteger("DisplayOrder", Flags: FieldFlags.Required);
    }
    /// <summary>
    /// Registers the customer master module.
    /// </summary>
    private void RegisterCustomerModule()
    {
        string SqlText = @"
                         select
                             Id
                            ,Code
                            ,Name
                            ,Email
                            ,Phone
                            ,City
                            ,IsActive
                            ,UpdatedAt
                         from
                             Customer
                         order by
                             Name
";
        ModuleDef Module = DataRegistry.AddModule("Customer", TitleKey: "Customers", ClassName: typeof(MiniCrmDataModule).FullName, ListSelectSql: SqlText, IsSingleSelect: true);
        TableDef Table = Module.Table;
        Table.Name = "Customer";
        Table.AddId();
        Table.AddString("Code", 40, Flags: FieldFlags.Required | FieldFlags.Searchable | FieldFlags.ReadOnlyEdit | FieldFlags.ReadOnlyUI);
        Module.CodeProvider = "CUSTOMER";
        Table.AddString("Name", 128, Flags: FieldFlags.Required | FieldFlags.Searchable);
        Table.AddString("Email", 96);
        Table.AddString("Phone", 40);
        Table.AddString("Website", 128);
        Table.AddString("City", 96);
        Table.AddBoolean("IsActive", Flags: FieldFlags.Required);
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.ReadOnlyEdit);
        Table.AddDateTime("UpdatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.ReadOnlyEdit);
        Table.AddTextBlob("Notes").SetMemo();

        TableDef Contact = Table.AddDetail("Contact", "Id", "CustomerId");
        Contact.AddId();
        Contact.AddString("CustomerId", 40, Flags: FieldFlags.Required | FieldFlags.Hidden);
        Contact.AddString("FirstName", 64, Flags: FieldFlags.Required);
        Contact.AddString("LastName", 64, Flags: FieldFlags.Required);
        Contact.AddString("JobTitle", 96);
        Contact.AddString("Email", 96);
        Contact.AddString("Phone", 40);
        Contact.AddBoolean("IsPrimaryContact", Flags: FieldFlags.Required);
        Contact.AddTextBlob("Notes").SetMemo();

        TableDef Activity = Table.AddDetail("Activity", "Id", "CustomerId");
        Activity.AddId();
        Activity.AddString("CustomerId", 40, Flags: FieldFlags.Required | FieldFlags.Hidden);
        FieldDef Field = Activity.AddString("ContactId", 40);
        Field.Locator = "Contact";
        TableDef ContactJoin = Activity.AddJoin("ContactId", "Contact", "Contact", "Id");
        ContactJoin.AddString("FirstName", 64);
        ContactJoin.AddString("LastName", 64);
        Activity.AddDateTime("ActivityDate", Flags: FieldFlags.Required);
        Activity.AddInteger("ActivityTypeId", TitleKey: "Activity Type", Flags: FieldFlags.Required).LookupSource = "ActivityType";
        Activity.AddString("Subject", 128, Flags: FieldFlags.Required);
        Activity.AddString("Description", 4000, Flags: FieldFlags.Memo);
        Activity.AddBoolean("IsClosed", Flags: FieldFlags.Required);

        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Code", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("Name", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("City", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("IsActive", FilterDataType: DataFieldType.Boolean);
    }
    /// <summary>
    /// Registers the contact module.
    /// </summary>
    private void RegisterContactModule()
    {
        string SqlText = @"
                         select
                             Contact.Id
                            ,Contact.CustomerId
                            ,Customer.Name as Customer
                            ,Contact.FirstName
                            ,Contact.LastName
                            ,Contact.JobTitle
                            ,Contact.Email
                            ,Contact.Phone
                            ,Contact.IsPrimaryContact
                         from
                             Contact
                                left join Customer on Customer.Id = Contact.CustomerId
                         order by
                             Customer.Name,
                             Contact.LastName,
                             Contact.FirstName
";
        ModuleDef Module = DataRegistry.AddModule("Contact", TitleKey: "Contacts", ClassName: typeof(MiniCrmDataModule).FullName, ListSelectSql: SqlText, IsSingleSelect: true);
        TableDef Table = Module.Table;
        Table.Name = "Contact";
        Table.AddId();
        FieldDef Field = Table.AddString("CustomerId", 40, TitleKey: "Customer", Flags: FieldFlags.Required);
        Field.Locator = "Customer";
        TableDef CustomerJoin = Table.AddJoin("CustomerId", "Customer", "Customer", "Id");
        CustomerJoin.AddString("Code", 40);
        CustomerJoin.AddString("Name", 128);
        Table.AddString("FirstName", 64, Flags: FieldFlags.Required);
        Table.AddString("LastName", 64, Flags: FieldFlags.Required | FieldFlags.Searchable);
        Table.AddString("JobTitle", 96);
        Table.AddString("Email", 96);
        Table.AddString("Phone", 40);
        Table.AddBoolean("IsPrimaryContact", Flags: FieldFlags.Required);
        Table.AddTextBlob("Notes").SetMemo();
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Customer", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("LastName", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("IsPrimaryContact", FilterDataType: DataFieldType.Boolean);
    }
    /// <summary>
    /// Registers the activity module.
    /// </summary>
    private void RegisterActivityModule()
    {
        SqlProvider Provider = Db.GetDefaultConnectionInfo().GetSqlProvider();
        string ContactDisplaySql = Provider.Concat("Contact.FirstName", "' '", "Contact.LastName");
        string SqlText = $@"
                         select
                             Activity.Id
                            ,Activity.CustomerId
                            ,Customer.Name as Customer
                            ,Activity.ContactId
                            ,{ContactDisplaySql} as Contact
                            ,Activity.ActivityDate
                            ,ActivityType.Name as ActivityType
                            ,Activity.Subject
                            ,Activity.IsClosed
                         from
                             Activity
                                left join Customer on Customer.Id = Activity.CustomerId
                                left join Contact on Contact.Id = Activity.ContactId
                                left join ActivityType on ActivityType.Id = Activity.ActivityTypeId
                         order by
                             Activity.ActivityDate desc,
                             Activity.Subject
";
        ModuleDef Module = DataRegistry.AddModule("Activity", TitleKey: "Activities", ClassName: typeof(MiniCrmDataModule).FullName, ListSelectSql: SqlText, IsSingleSelect: true);
        TableDef Table = Module.Table;
        Table.Name = "Activity";
        Table.AddId();
        FieldDef Field = Table.AddString("CustomerId", 40, TitleKey: "Customer", Flags: FieldFlags.Required);
        Field.Locator = "Customer";
        TableDef CustomerJoin = Table.AddJoin("CustomerId", "Customer", "Customer", "Id");
        CustomerJoin.AddString("Code", 40);
        CustomerJoin.AddString("Name", 128);
        Field = Table.AddString("ContactId", 40, TitleKey: "Contact");
        Field.Locator = "Contact";
        TableDef ContactJoin = Table.AddJoin("ContactId", "Contact", "Contact", "Id");
        ContactJoin.AddString("FirstName", 64);
        ContactJoin.AddString("LastName", 64);
        Table.AddDateTime("ActivityDate", Flags: FieldFlags.Required);
        Table.AddInteger("ActivityTypeId", TitleKey: "Activity Type", Flags: FieldFlags.Required).LookupSource = "ActivityType";
        Table.AddString("Subject", 128, Flags: FieldFlags.Required | FieldFlags.Searchable);
        Table.AddString("Description", 4000, Flags: FieldFlags.Memo);
        Table.AddBoolean("IsClosed", Flags: FieldFlags.Required);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Customer", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("Contact", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("ActivityDate", FilterDataType: DataFieldType.DateTime, ConditionOp: ConditionOp.Between);
        SelectDef.AddFilter("ActivityType", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("IsClosed", FilterDataType: DataFieldType.Boolean);
    }

    // ● public
    /// <summary>
    /// Registers lookup definitions.
    /// </summary>
    public override void RegisterLookupSources()
    {
        DataRegistry.AddOrUpdateCodeProvider("CUSTOMER");
        LookupDef Lookup = DataRegistry.AddLookup("SYS_APP_USER");
        Lookup.TableName = "SYS_APP_USER";
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "UserName";
        Lookup = DataRegistry.AddLookup("ActivityType");
        Lookup.TableName = "ActivityType";
        Lookup.Form = "ActivityType";
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "Name";
    }
    /// <summary>
    /// Registers locator definitions.
    /// </summary>
    public override void RegisterLocators()
    {
        LocatorDef Locator = DataRegistry.AddLocator("Customer");
        Locator.Source = "Customer";
        Locator.KeyField = "Id";
        Locator.Form = "Customer";
        Locator.Add("Id", DataFieldType.String);
        Locator.Add("Code", DataFieldType.String);
        Locator.Add("Name", DataFieldType.String);
        Locator.AddResultFields("Id", "Code", "Name");
        Locator.AddSearchFields("Code", "Name");

        Locator = DataRegistry.AddLocator("Contact");
        Locator.Source = "Contact";
        Locator.KeyField = "Id";
        Locator.Form = "Contact";
        Locator.Add("Id", DataFieldType.String);
        Locator.Add("CustomerId", DataFieldType.String);
        Locator.Add("FirstName", DataFieldType.String);
        Locator.Add("LastName", DataFieldType.String);
        Locator.AddResultFields("Id", "CustomerId", "FirstName", "LastName");
        Locator.AddSearchFields("FirstName", "LastName");
    }
    /// <summary>
    /// Registers module definitions.
    /// </summary>
    public override void RegisterModules()
    {
        SystemDefs.RegisterSysLogModule();
        SystemDefs.RegisterNumberSeriesModule();
        SystemDefs.RegisterAppUsersModule();
        SystemDefs.RegisterConfigModule();
        SystemDefs.RegisterLanguagesModule();
        RegisterActivityTypeModule();
        RegisterCustomerModule();
        RegisterContactModule();
        RegisterActivityModule();
    }
    /// <summary>
    /// Registers form definitions.
    /// </summary>
    public override void RegisterForms()
    {
        SystemFormDefs.RegisterAppUsers(DataRegistry.Modules.Get("SysAppUsers"));
        SystemFormDefs.RegisterLanguages(DataRegistry.Modules.Get("SysLang"));
        SystemFormDefs.RegisterSysLog(DataRegistry.Modules.Get("SysLog"));
        SystemFormDefs.RegisterNumberSeries(DataRegistry.Modules.Get("SysNumberSeries"));
        DesktopRegistry.AddForm("ActivityType", TitleKey: "Activity Types", Module: "ActivityType", Group: "Setup");
        DesktopRegistry.AddForm("Customer", TitleKey: "Customers", Module: "Customer", Group: "CRM");
        DesktopRegistry.AddForm("Contact", TitleKey: "Contacts", Module: "Contact", Group: "CRM");
        DesktopRegistry.AddForm("Activity", TitleKey: "Activities", Module: "Activity", Group: "CRM");
    }
    /// <summary>
    /// Registers sample configuration property definitions.
    /// </summary>
    public override void RegisterConfigProperties()
    {
        ConfigPropertyDef Property = DataRegistry.AddConfigProperty("MiniCrm.AutoOpenCustomerList");
        Property.TitleKey = "Auto Open Customer List";
        Property.GroupName = "Mini CRM";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Boolean;
        Property.DefaultValue = "true";
        Property = DataRegistry.AddConfigProperty("MiniCrm.DefaultActivityTypeId");
        Property.TitleKey = "Default Activity Type";
        Property.GroupName = "Mini CRM";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Integer;
        Property.DefaultValue = "1";
        Property = DataRegistry.AddConfigProperty("UseUsers");
        Property.TitleKey = "Use Users";
        Property.GroupName = "Mini CRM";
        Property.SecurityLevel = UserLevel.Admin;
        Property.Kind = ConfigValueKind.Boolean;
#if DEBUG
        Property.DefaultValue = "false";
#else
        Property.DefaultValue = "true";
#endif
        Property.Scopes = ConfigScopeFlags.System;
    }

    // ● properties
    /// <summary>
    /// Gets the registry version number.
    /// </summary>
    public override int VersionNumber => 1;
}
