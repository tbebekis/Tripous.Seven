namespace TemplateWebApi;

/// <summary>
/// Periodically removes expired and revoked TemplateApplication sessions.
/// </summary>
internal sealed class SessionCleanupWorker : BackgroundService
{
    // ● private fields
    readonly AppDb fDatabase;

    const int fBatchSize = 100;
    static readonly TimeSpan fInterval = TimeSpan.FromHours(1);

    // ● constructor
    /// <summary>
    /// Stores the TemplateApplication database whose sessions are cleaned up.
    /// </summary>
    public SessionCleanupWorker(AppDb Database)
    {
        fDatabase = Database;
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
                DbConnectionInfo Connection = fDatabase.GetReadyConnection();
                if (Connection == null)
                {
                    continue;
                }

                WebApiUserSessions Sessions = new(Connection);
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
                    Logger.Error("TemplateWebApi", "SessionCleanup", Error);
                }
            }
        }
    }
}
