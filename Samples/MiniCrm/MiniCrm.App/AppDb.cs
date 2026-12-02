using MiniCrm.Lib;

namespace MiniCrm.App;

/// <summary>
/// Prepares the connection selected by the desktop application host.
/// </summary>
internal sealed class AppDb : AppDbBase
{
    /// <summary>
    /// Configures the desktop sample to install its demo records.
    /// </summary>
    public AppDb()
        : base(LoadSampleData: true)
    {
    }

    /// <summary>
    /// Prepares the desktop connection before the sign-in flow.
    /// </summary>
    public void Initialize(DbConnectionInfo Connection)
    {
        InitializeConnection(Connection);
    }
}
