namespace MiniErp.WebApi;

/// <summary>
/// Periodically removes expired and revoked MiniErp sessions.
/// </summary>
internal sealed class SessionCleanupWorker : BackgroundService
{
    // ● private fields
    readonly DbConnectionInfo fConnection;
    readonly ILogger<SessionCleanupWorker> fLogger;

    const int fBatchSize = 100;
    static readonly TimeSpan fInterval = TimeSpan.FromHours(1);

    // ● constructor
    /// <summary>
    /// Stores the MiniErp database whose sessions are cleaned up.
    /// </summary>
    public SessionCleanupWorker(DbConnectionInfo Connection, ILogger<SessionCleanupWorker> Logger)
    {
        fConnection = Connection;
        fLogger = Logger;
    }

    // ● protected
    /// <summary>
    /// Runs cleanup in bounded transactions and retries on the next interval after a failure.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken StoppingToken)
    {
        using (PeriodicTimer Timer = new(fInterval))
        {
            while (await Timer.WaitForNextTickAsync(StoppingToken))
            {
                WebApiUserSessions Sessions = new(fConnection);
                try
                {
                    DateTime UtcNow = DateTime.UtcNow;
                    int Deleted;
                    do
                    {
                        StoppingToken.ThrowIfCancellationRequested();
                        Deleted = Sessions.DeleteInactiveBatch(UtcNow, fBatchSize);
                    }
                    while (Deleted == fBatchSize);
                }
                catch (Exception Error) when (!StoppingToken.IsCancellationRequested)
                {
                    fLogger.LogError(Error, "MiniErp session cleanup failed.");
                }
            }
        }
    }
}
