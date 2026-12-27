using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Erasure;

/// <summary>
/// Diagnostic health check for the erasure worker, included on <c>/health</c> and excluded from <c>/ready</c>.
/// Reports <see cref="HealthStatus.Degraded"/> when pending erasures are overdue or outbound credentials are unavailable,
/// and never returns <see cref="HealthStatus.Unhealthy"/>.
/// </summary>
public sealed class PartiesErasureWorkerHealthCheck(
    PartyErasureObservability observability,
    IPartyErasureCommandSubmitter commandSubmitter,
    IOptionsMonitor<PartiesErasureWorkerOptions> options) : IHealthCheck
{
    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        PartiesErasureWorkerOptions currentOptions = options.CurrentValue;
        PartyErasureMonitorSnapshot snapshot = observability.Snapshot;
        bool credentialsAvailable = commandSubmitter.AreCredentialsConfigured && !snapshot.CredentialsUnavailable;

        Dictionary<string, object> data = new(StringComparer.Ordinal)
        {
            ["enabled"] = currentOptions.Enabled,
            ["pendingCount"] = snapshot.PendingCount,
            ["overdueCount"] = snapshot.OverdueCount,
            ["oldestAgeSeconds"] = Math.Round(snapshot.OldestAgeSeconds, 3),
            ["credentialsAvailable"] = credentialsAvailable,
        };

        if (snapshot.ScanIncomplete || snapshot.CleanupUnavailable)
        {
            return Task.FromResult(HealthCheckResult.Degraded(snapshot.ScanIncomplete
                ? "Pending erasure scan is incomplete."
                : "Erasure processing prerequisites are unavailable.", data: data));
        }

        if (!currentOptions.Enabled)
        {
            // Processing is off, but overdue monitoring still reports; credential state is irrelevant.
            return Task.FromResult(snapshot.OverdueCount > 0
                ? HealthCheckResult.Degraded(
                    "Erasure worker is disabled and pending party erasures have exceeded the overdue threshold.",
                    data: data)
                : HealthCheckResult.Healthy("Erasure worker is disabled.", data: data));
        }

        if (!credentialsAvailable && snapshot.OverdueCount > 0)
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                "Erasure worker outbound credentials are unavailable and pending erasures are overdue.",
                data: data));
        }

        if (!credentialsAvailable)
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                "Erasure worker outbound credentials are unavailable.",
                data: data));
        }

        if (snapshot.OverdueCount > 0)
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                "Pending party erasures have exceeded the overdue threshold.",
                data: data));
        }

        return Task.FromResult(HealthCheckResult.Healthy("Erasure worker is healthy.", data: data));
    }
}
