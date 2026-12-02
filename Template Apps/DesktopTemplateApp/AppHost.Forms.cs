namespace DesktopTemplateApp;

static public partial class AppHost
{
    // ● private
    /// <summary>
    /// Registers the data modules exposed by this application.
    /// </summary>
    static void RegisterDataDescriptors()
    {
        // Register application modules, lookups, locators and any optional system modules here.
    }
    /// <summary>
    /// Registers the desktop forms after their data modules are available.
    /// </summary>
    static void RegisterForms()
    {
        TypeStore.Register(typeof(CommandTreeViewForm));
        // Register application forms and any optional system forms here.
    }
    /// <summary>
    /// Shows a standard data entry form.
    /// <para>Opens the registered command target or selects its existing tab.</para>
    /// </summary>
    static object ShowDataFormFunc(Command Command, UserContext Context)
    {
        string Name = Command.Definition.Form;
        AppForm Existing = fContentHandler.FindAppForm(Name);
        if (Existing != null)
        {
            Existing.SetAsSelectedForm();
            return Existing;
        }

        FormDef Definition = DesktopRegistry.Forms.Get(Name);
        DataModule Module = DataRegistry.CreateModule(Definition.Module, Context);
        DataFormContext Form = DataFormContext.Create(Name, Module, fMainWindow);
        Form.Title = Command.Definition.Title;
        Form.UserContext = Context;
        return fContentHandler.ShowDataForm(Form);
    }
}
