namespace MiniErp.RemoteOps;

/// <summary>
/// Registers the operations shared by the direct browser host and the API.
/// </summary>
static public class MiniErpRemoteOps
{
    // ● private fields
    static readonly object fLock = new();
    static bool fInitialized;

    // ● static public
    /// <summary>
    /// Registers the MiniErp handlers once after the built-in Tripous operations.
    /// </summary>
    static public void Initialize()
    {
        lock (fLock)
        {
            if (fInitialized)
            {
                return;
            }

            ReadModelOperation.Register();
            RemoteOperations.Register(typeof(DocumentCalculateOperation));
            RemoteOperations.Register(typeof(DocumentPostOperation));
            RemoteOperations.Register(typeof(DocumentTransformOperation));
            fInitialized = true;
        }
    }
}
