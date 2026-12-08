namespace MiniErp.RemApp;

/// <summary>
/// Shows a rejected remote save while keeping the working item open for correction.
/// </summary>
public class RemoteDataForm : DataForm
{
    /// <summary>
    /// Presents a server rejection as a form message.
    /// </summary>
    protected override async Task ExecuteSave()
    {
        try
        {
            await base.ExecuteSave();
        }
        catch (RemoteCommitException Error)
        {
            await MessageBox.Error(Error.Message, this);
        }
    }
}

/// <summary>
/// Carries the reason an API commit was unsuccessful.
/// </summary>
internal sealed class RemoteCommitException : InvalidOperationException
{
    /// <summary>
    /// Creates an exception from the API error message.
    /// </summary>
    public RemoteCommitException(string Message) : base(Message)
    {
    }
}
