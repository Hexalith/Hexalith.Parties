using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Erasure;

/// <summary>
/// Co-located background host driving <see cref="PartyErasureReconciler"/> on a bounded <see cref="PeriodicTimer"/>.
/// </summary>
public sealed partial class PartyErasureReconcilerHostedService(
    PartyErasureReconciler reconciler,
    IOptionsMonitor<PartiesErasureWorkerOptions> options,
    TimeProvider timeProvider,
    ILogger<PartyErasureReconcilerHostedService> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TimeSpan interval = options.CurrentValue.PollInterval;
        if (interval <= TimeSpan.Zero)
        {
            interval = TimeSpan.FromSeconds(5);
        }

        using var timer = new PeriodicTimer(interval, timeProvider);

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunSweepSafeAsync(stoppingToken).ConfigureAwait(false);

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task RunSweepSafeAsync(CancellationToken stoppingToken)
    {
        try
        {
            await reconciler.ProcessOnceAsync(stoppingToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal graceful shutdown.
        }
        catch (Exception ex)
        {
            LogSweepFailed(ex.GetType().Name);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Party erasure reconciler sweep failed with {ExceptionType}.")]
    private partial void LogSweepFailed(string exceptionType);
}
