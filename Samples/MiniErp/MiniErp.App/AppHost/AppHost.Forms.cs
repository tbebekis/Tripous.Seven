namespace MiniErp.App;

static public partial class AppHost
{
    // ● private fields
    static DesktopSessionRegistry fSessionRegistry;

    // ● private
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
