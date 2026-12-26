namespace ToDo.Data;

/// <summary>
/// Registers version 1 descriptors.
/// </summary>
public partial class RegistryVersion1 : RegistryVersion
{
    // ● private
    /// <summary>
    /// Registers the status lookup module.
    /// </summary>
    private void RegisterTodoStatusModule()
    {
        string SqlText = @"
                         select
                             Id
                            ,Name
                            ,DisplayOrder
                            ,IsDone
                         from
                             TodoStatus
                         order by
                             DisplayOrder
";
        ModuleDef Module = DataRegistry.AddModule("TodoStatus", TitleKey: "Statuses", ClassName: typeof(ToDoStatusDataModule).FullName, ListSelectSql: SqlText, IsSingleSelect: true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.ColumnTypes["IsDone"] = DataColumnType.Boolean;
        SelectDef.AddFilter("Name", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);

        TableDef Table = Module.Table;
        Table.Name = "TodoStatus";
        Table.AddIntegerId();
        Table.AddString("Name", 64, Flags: FieldFlags.Required);
        Table.AddInteger("DisplayOrder", Flags: FieldFlags.Required);
        // ● TableDef.AddBoolean() creates an integer-backed boolean field.
        Table.AddBoolean("IsDone");
    }
    /// <summary>
    /// Registers the task master module.
    /// </summary>
    private void RegisterTodoTaskModule()
    {
        // ● The default list SELECT shows task rows together with the status display name.
        // ● It is intentionally simple SQL so the SelectDef and filters are easy to inspect.
        string SqlText = @"
                         select
                             t.Id
                            ,t.Title
                            ,s.Name as Status
                            ,t.DueDate
                            ,t.Priority
                            ,case when s.IsDone is not null and s.IsDone <> 0 then 1 else 0 end as IsDone
                            ,t.CreatedAt
                            ,t.UpdatedAt
                         from
                             TodoTask t
                                left join TodoStatus s on s.Id = t.TodoStatusId
                         order by
                             IsDone,
                             t.Priority desc,
                             t.DueDate,
                             t.Title
";
        ModuleDef Module = DataRegistry.AddModule("TodoTask", TitleKey: "ToDo", ClassName: typeof(ToDoDataModule).FullName, ListSelectSql: SqlText, IsSingleSelect: true);
        SelectDef SelectDef = Module.SelectList[0];
        SelectDef.AddFilter("Title", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("Status", FilterDataType: DataFieldType.String, ConditionOp: ConditionOp.Contains);
        SelectDef.AddFilter("DueDate", FilterDataType: DataFieldType.Date, ConditionOp: ConditionOp.Between);
        // ● Boolean database fields are integers. Write 0/1 and read any nonzero value as true.
        // ● The filter UI displays them as All/True/False and sends 1/0 for active filters. SQL tests the Boolean meaning.
        SelectDef.ColumnTypes["IsDone"] = DataColumnType.Boolean;
        SelectDef.AddFilter("IsDone", FilterDataType: DataFieldType.Boolean);

        // ● TableDef describes the editable table, not the list SELECT result.
        // ● TodoStatusId is stored as an integer but displayed through the TodoStatus lookup.
        TableDef Table = Module.Table;
        Table.Name = "TodoTask";
        Table.AddId();
        Table.AddString("Title", 128, Flags: FieldFlags.Required);
        Table.AddString("Description", 4000, Flags: FieldFlags.Memo);
        Table.AddInteger("TodoStatusId", TitleKey: "Status", Flags: FieldFlags.Required).LookupSource = "TodoStatus";
        Table.AddDate("DueDate");
        Table.AddDateTime("CompletedAt", Flags: FieldFlags.ReadOnlyUI | FieldFlags.ReadOnlyEdit);
        Table.AddInteger("Priority", Flags: FieldFlags.Required);
        Table.AddDateTime("CreatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.ReadOnlyEdit);
        Table.AddDateTime("UpdatedAt", Flags: FieldFlags.Required | FieldFlags.ReadOnlyUI | FieldFlags.ReadOnlyEdit);
    }

    // ● public
    /// <summary>
    /// Registers lookup definitions.
    /// </summary>
    public override void RegisterLookupSources()
    {
        // ● LookupDef describes where lookup items come from.
        // ● This lookup uses a normal table as its source.
        // ● LookupSource is the runtime object that loads rows and creates LookupItem values.
        // ● The default LookupSource can load from a table name, SQL text, enum or DataTable.
        // ● A larger application may register a custom LookupSource class with AddLookupWithClassName().
        LookupDef Lookup = DataRegistry.AddLookup("TodoStatus");
        Lookup.TableName = "TodoStatus";
        Lookup.Form = "TodoStatus";
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "Name";

        Lookup = DataRegistry.AddLookup("SYS_APP_USER");
        Lookup.TableName = "SYS_APP_USER";
        Lookup.ValueField = "Id";
        Lookup.DisplayField = "UserName";
    }
    /// <summary>
    /// Registers module definitions.
    /// </summary>
    public override void RegisterModules()
    {
        SystemDefs.RegisterSysLogModule();
        SystemDefs.RegisterAppUsersModule();
        SystemDefs.RegisterConfigModule();
        RegisterTodoStatusModule();
        RegisterTodoTaskModule();
    }
    /// <summary>
    /// Registers form definitions.
    /// </summary>
    public override void RegisterForms()
    {
        DesktopRegistry.AddForm("TodoStatus", TitleKey: "Statuses", Module: "TodoStatus", Group: "Modules");
        DesktopRegistry.AddForm("TodoTask", TitleKey: "ToDo", Module: "TodoTask", ClassName: typeof(ToDoForm).FullName, Group: "Modules");
    }
    /// <summary>
    /// Registers sample configuration property definitions.
    /// </summary>
    public override void RegisterConfigProperties()
    {
        ConfigPropertyDef Property = DataRegistry.AddConfigProperty("ToDo.DefaultPriority");
        Property.TitleKey = "Default ToDo Priority";
        Property.GroupName = "ToDo";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Integer;
        Property.DefaultValue = "1";
        Property = DataRegistry.AddConfigProperty("ToDo.ShowCompletedTasks");
        Property.TitleKey = "Show Completed Tasks";
        Property.GroupName = "ToDo";
        Property.SecurityLevel = UserLevel.None;
        Property.Kind = ConfigValueKind.Boolean;
        Property.DefaultValue = "true";
        Property = DataRegistry.AddConfigProperty("ToDo.AutoOpenTaskList");
        Property.TitleKey = "Auto Open Task List";
        Property.GroupName = "ToDo";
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
