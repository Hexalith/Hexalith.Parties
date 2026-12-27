namespace Hexalith.Parties.Erasure;

/// <summary>
/// Atomic PII-free monitoring snapshot for pending party erasures.
/// </summary>
/// <param name="PendingCount">Current total pending non-terminal erasure count across active tenants.</param>
/// <param name="OverdueCount">Current count of pending erasures past <c>GracePeriod + OverduePendingThreshold</c>.</param>
/// <param name="OldestAgeSeconds">Age in seconds past grace of the oldest pending erasure, or 0 when none are past grace.</param>
/// <param name="CredentialsUnavailable">Whether outbound erasure command submission credentials are unavailable.</param>
public sealed record PartyErasureMonitorSnapshot(
    int PendingCount,
    int OverdueCount,
    double OldestAgeSeconds,
    bool CredentialsUnavailable)
{
    public bool ScanIncomplete { get; init; }

    public bool CleanupUnavailable { get; init; }

    /// <summary>Gets an empty initial snapshot.</summary>
    public static PartyErasureMonitorSnapshot Empty { get; } = new(0, 0, 0d, false);
}
