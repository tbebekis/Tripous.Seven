namespace RegBuilder.Sample;

static internal partial class AppHost
{
    // ● private
    /// <summary>
    /// Connects the registered commands and user session to the visible workspace.
    /// </summary>
    static void InitializeUi()
    {
        fShell.ConfigureSession(fSession, fToolbarCommands, fSidebarGroups, CanExecute, ExecuteAsync);
    }
}
