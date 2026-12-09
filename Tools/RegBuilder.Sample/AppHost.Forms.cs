namespace RegBuilder.Sample;

static internal partial class AppHost
{
    // ● private
    /// <summary>
    /// Registers the generated application descriptors and the system data modules.
    /// </summary>
    static void RegisterDataDescriptors()
    {
        TypeStore.Register(typeof(ReservationDataModule));
        RegistryVersion1 Registry = new();
        Registry.RegisterCodeProviders();
        Registry.RegisterLookupSources();
        Registry.RegisterLookups();
        Registry.RegisterLocators();
        Registry.RegisterModules();
        SystemDefs.RegisterAppUsersModule();
        SystemDefs.RegisterLanguagesModule();
        SystemDefs.RegisterNumberSeriesModule();
        SystemDefs.RegisterSysLogModule();
        DataRegistry.Locators.UpdateReferences();
        DataRegistry.Modules.UpdateReferences();
    }
    /// <summary>
    /// Registers the desktop forms after their data modules are available.
    /// </summary>
    static void RegisterForms()
    {
        new RegistryVersion1().RegisterForms();
        SystemFormDefs.RegisterAppUsers(DataRegistry.Modules.Get("SysAppUsers"));
        SystemFormDefs.RegisterLanguages(DataRegistry.Modules.Get("SysLang"));
        SystemFormDefs.RegisterNumberSeries(DataRegistry.Modules.Get("SysNumberSeries"));
        SystemFormDefs.RegisterSysLog(DataRegistry.Modules.Get("SysLog"));
        DesktopRegistry.Forms.UpdateReferences();
    }
    /// <summary>
    /// Opens a generated or system form as a workspace tab.
    /// </summary>
    static object ShowDataFormFunc(Command Command, UserContext Context)
    {
        string Name = Command.Definition.Form;
        FormDef Form = fRegistry.FindForm(Name);
        DataModule Module = fRegistry.FindModule(Form.Module).Create(Context);
        return fShell.ContentHandler.ShowDataForm(DataFormContext.CreateWithDataSource(Name, Module, fShell, fRegistry));
    }
}
