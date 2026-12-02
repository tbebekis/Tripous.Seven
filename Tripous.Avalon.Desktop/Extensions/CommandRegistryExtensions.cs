namespace Tripous.Avalon.Desktop;

/// <summary>
/// Provides command registration methods for desktop applications.
/// </summary>
static public class CommandRegistryExtensions
{
    // ● static public
    /// <summary>
    /// Creates and registers a synchronous command for the specified data form.
    /// The supplied handler opens the form, and the returned definition can be used to build the application's UI.
    /// </summary>
    static public CommandDef RegisterDataFormCommand(this CommandRegistry Registry, FormDef Form, string Title,
        string ImageFileName, CommandPlace PlaceIn, Func<Command, UserContext, object> ExecuteFunc)
    {
        CommandDef Definition = Form.CreateShowCommand(ImageFileName);
        Definition.TitleKey = Title;
        Definition.PlaceIn = PlaceIn;
        Registry.Register(new Command(Definition) { ExecuteFunc = ExecuteFunc });
        return Definition;
    }
}
