using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Hexalith.Parties.Erasure;

/// <summary>
/// PII-free OpenTelemetry metrics and atomic monitor state for the erasure reconciler on the <c>Hexalith.Parties</c> meter.
/// </summary>
public sealed class PartyErasureObservability : IDisposable
{
    /// <summary>The shared OpenTelemetry meter name for Parties.</summary>
    public const string MeterName = "Hexalith.Parties";

    private readonly Meter _meter;
    private readonly Counter<long> _attemptsCounter;
    private readonly Counter<long> _completedCounter;
    private readonly Counter<long> _failedCounter;
    private PartyErasureMonitorSnapshot _snapshot = PartyErasureMonitorSnapshot.Empty;

    /// <summary>Initializes the <c>Hexalith.Parties</c> erasure metrics instruments.</summary>
    public PartyErasureObservability()
    {
        _meter = new Meter(new MeterOptions(MeterName) { Scope = this });
        _ = _meter.CreateObservableGauge(
            "parties.erasure.pending.count",
            () => Snapshot.PendingCount,
            unit: "{erasure}",
            description: "Current number of non-terminal pending party erasures.");
        _ = _meter.CreateObservableGauge(
            "parties.erasure.pending.overdue_count",
            () => Snapshot.OverdueCount,
            unit: "{erasure}",
            description: "Current number of pending party erasures exceeding the overdue threshold.");
        _ = _meter.CreateObservableGauge(
            "parties.erasure.pending.oldest_age_seconds",
            () => Snapshot.OldestAgeSeconds,
            unit: "s",
            description: "Age in seconds past grace period of the oldest pending party erasure.");
        _attemptsCounter = _meter.CreateCounter<long>(
            "parties.erasure.worker.attempts",
            unit: "{attempt}",
            description: "Number of erasure worker stage attempts.");
        _completedCounter = _meter.CreateCounter<long>(
            "parties.erasure.worker.completed",
            unit: "{stage}",
            description: "Number of erasure worker stages completed.");
        _failedCounter = _meter.CreateCounter<long>(
            "parties.erasure.worker.failed",
            unit: "{failure}",
            description: "Number of erasure worker stage failures.");
    }

    /// <summary>Gets the latest atomic monitoring snapshot.</summary>
    public PartyErasureMonitorSnapshot Snapshot => Volatile.Read(ref _snapshot);

    /// <summary>Replaces the current monitoring snapshot atomically.</summary>
    public void UpdateSnapshot(PartyErasureMonitorSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _ = Interlocked.Exchange(ref _snapshot, snapshot);
    }

    /// <summary>Updates the credential-availability flag on the current snapshot atomically.</summary>
    public void SetCredentialsUnavailable(bool unavailable)
    {
        while (true)
        {
            PartyErasureMonitorSnapshot current = Volatile.Read(ref _snapshot);
            if (current.CredentialsUnavailable == unavailable)
            {
                return;
            }

            PartyErasureMonitorSnapshot updated = current with { CredentialsUnavailable = unavailable };
            if (ReferenceEquals(Interlocked.CompareExchange(ref _snapshot, updated, current), current))
            {
                return;
            }
        }
    }

    /// <summary>Records one coarse stage attempt.</summary>
    public void RecordAttempt(string stage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stage);
        _attemptsCounter.Add(1, new TagList { { "stage", stage } });
    }

    /// <summary>Records one coarse stage completion.</summary>
    public void RecordCompleted(string stage, string outcome)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stage);
        ArgumentException.ThrowIfNullOrWhiteSpace(outcome);
        _completedCounter.Add(1, new TagList { { "stage", stage }, { "outcome", outcome } });
    }

    /// <summary>Records one coarse stage failure.</summary>
    public void RecordFailed(string stage, string outcome)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(stage);
        ArgumentException.ThrowIfNullOrWhiteSpace(outcome);
        _failedCounter.Add(1, new TagList { { "stage", stage }, { "outcome", outcome } });
    }

    /// <inheritdoc />
    public void Dispose() => _meter.Dispose();
}
