namespace MiniCrm.App;

static public partial class AppHost
{
    // ● private fields
    static DesktopSessionRegistry fSessionRegistry;

    // ● private
    /// <summary>
    /// Selects the desktop forms for the direct database application.
    /// </summary>
    static void RegisterForms()
    {
        FormDef AppUsers = SystemFormDefs.RegisterAppUsers(DataRegistry.Modules.Get("SysAppUsers"));
        AppUsers.ClassName = typeof(CrmAppUsersForm).FullName;
        SystemFormDefs.RegisterLanguages(DataRegistry.Modules.Get("SysLang"));
        SystemFormDefs.RegisterSysLog(DataRegistry.Modules.Get("SysLog"));
        SystemFormDefs.RegisterNumberSeries(DataRegistry.Modules.Get("SysNumberSeries"));
        DesktopRegistry.AddForm("ActivityType", TitleKey: "Activity Types", Module: "ActivityType", Group: "Setup");
        DesktopRegistry.AddForm("Customer", TitleKey: "Customers", Module: "Customer", Group: "CRM");
        DataRegistry.Modules.Get("Customer").FactBoxes.Get("Structure").DesktopControlClassName = typeof(ItemStructureFactBoxControl).FullName;
        DesktopRegistry.AddForm("Contact", TitleKey: "Contacts", Module: "Contact", Group: "CRM");
        DesktopRegistry.AddForm("Activity", TitleKey: "Activities", Module: "Activity", Group: "CRM");
        DesktopRegistry.Forms.UpdateReferences();
    }
    /// <summary>
    /// Shows a registered data form in the content area.
    /// </summary>
    /// <param name="Cmd">The command.</param>
    /// <returns>The shown form.</returns>
    static object ShowForm(Command Cmd, UserContext Context)
    {
        string Name = Cmd.Definition.Form;
        FormDef Form = fSessionRegistry.FindForm(Name)
            ?? throw new KeyNotFoundException($"Form '{Name}' was not found.");
        DataModule Module = fSessionRegistry.FindModule(Form.Module).Create(Context);
        return ContentHandler.ShowDataForm(DataFormContext.CreateWithDataSource(Name, Module, MainWindow, fSessionRegistry));
    }
}
