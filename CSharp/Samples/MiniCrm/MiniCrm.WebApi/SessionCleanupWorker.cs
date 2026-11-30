namespace MiniCrm.WebApi;

/// <summary>
/// Periodically removes expired and revoked MiniCrm sessions.
/// </summary>
internal sealed class SessionCleanupWorker(DbConnectionInfo Connection) : BackgroundService
{
    // ● private fields
    const int fBatchSize = 100;
    static readonly TimeSpan fInterval = TimeSpan.FromHours(1);
    readonly CrmUserSessions fSessions = new(Connection);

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
                try
                {
                    DateTime UtcNow = DateTime.UtcNow;
                    int Deleted;
                    do
                    {
                        StoppingToken.ThrowIfCancellationRequested();
                        Deleted = fSessions.DeleteInactiveBatch(UtcNow, fBatchSize);
                    }
                    while (Deleted == fBatchSize);
                }
                catch (Exception Error) when (!StoppingToken.IsCancellationRequested)
                {
                    Logger.Error("MiniCrm.WebApi", "SessionCleanup", Error);
                }
            }
        }
    }
}
