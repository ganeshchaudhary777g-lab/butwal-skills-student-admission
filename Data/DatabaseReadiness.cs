namespace AdmissionWeb.Data;

/// <summary>
/// Sets up the database in the background, so a slow, sleeping or briefly unavailable database
/// can never crash the web server. Until the set-up succeeds, API calls get a polite
/// "starting up" answer (503) while the web pages themselves still load.
/// </summary>
public sealed class DatabaseReadiness
{
    private volatile bool _ready;

    public bool IsReady => _ready;

    /// <summary>Runs "setup" until it works, waiting longer between tries. Stops only when it succeeds or the app is stopping.</summary>
    public async Task RunAsync(Action setup, Func<int, TimeSpan> delayFor, Action<string> log, CancellationToken cancellationToken = default)
    {
        for (int attempt = 1; !cancellationToken.IsCancellationRequested; attempt++)
        {
            try
            {
                setup();
                _ready = true;
                if (attempt > 1) log($"Database is ready (after {attempt} attempts).");
                return;
            }
            catch (Exception ex)
            {
                TimeSpan delay = delayFor(attempt);
                log($"Database set-up failed (attempt {attempt}): {ex.GetType().Name}: {ex.Message} Trying again in {delay.TotalSeconds:0} seconds.");
                try { await Task.Delay(delay, cancellationToken); }
                catch (OperationCanceledException) { return; }
            }
        }
    }
}
