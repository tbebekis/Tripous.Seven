namespace MiniCrm;

static public partial class AppHost
{
    // ● private
    /// <summary>
    /// Shows a registered data form in the content area.
    /// </summary>
    /// <param name="Cmd">The command.</param>
    /// <returns>The shown form.</returns>
    static object ShowForm(Command Cmd, UserContext Context)
    {
        string Name = Cmd.Definition.Form;
        DataModule Module = DataRegistry.CreateModule(DesktopRegistry.Forms.Get(Name).Module, Context);
        return ContentHandler.ShowDataForm(DataFormContext.Create(Name, Module, MainWindow));
    }
    /// <summary>
    /// Shows the customer form in a modal dialog.
    /// </summary>
    static async Task<object> ShowCustomerModal()
    {
        DataModule Module = DataRegistry.CreateModule("Customer", fCommandContext);
        DataFormContext Context = DataFormContext.Create("Customer", Module, MainWindow);
        await AppFormDialog.ShowModal(Context);
        return null;
    }
}
