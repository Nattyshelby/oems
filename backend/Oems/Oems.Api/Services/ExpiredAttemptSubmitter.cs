namespace Oems.Api.Services;

/// <summary>
/// Background service: every 30 seconds it submits (and grades) attempts whose time is over, so a student who
/// closed the browser still gets an automatic submission (US-08).
/// </summary>
public class ExpiredAttemptSubmitter : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ExpiredAttemptSubmitter> _logger;

    public ExpiredAttemptSubmitter(IServiceScopeFactory scopes, ILogger<ExpiredAttemptSubmitter> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        try
        {
            do
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var submissions = scope.ServiceProvider.GetRequiredService<ISubmissionService>();
                    await submissions.FinalizeExpiredAsync();
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A failed round must never stop the service: the next round tries again.
                    _logger.LogError(ex, "Submitting expired attempts failed.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The application is shutting down.
        }
    }
}
