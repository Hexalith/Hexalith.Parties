namespace Hexalith.Parties.Projections.Erasure;

/// <summary>
/// Durable two-tier operational worklist store for pending party erasures.
/// </summary>
public interface IPendingErasureWorklistStore
{
    /// <summary>Monotonically upserts or removes a worklist entry from committed lifecycle state.</summary>
    Task ReconcileAsync(PendingErasureReconciliation reconciliation, CancellationToken cancellationToken = default);

    /// <summary>Returns canonical tenant identifiers that currently hold pending erasures.</summary>
    Task<IReadOnlyList<string>> GetActiveTenantsAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns all pending erasure work items for a tenant.</summary>
    Task<IReadOnlyList<PendingErasureWorkItem>> GetTenantWorkItemsAsync(string tenantId, CancellationToken cancellationToken = default);

    /// <summary>Atomically acquires or renews a bounded processing lease when the item is eligible.</summary>
    Task<PendingErasureWorkItem?> TryAcquireLeaseAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        DateTimeOffset now,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Extends a lease that is still held by <paramref name="leaseOwner"/>. Returns <see langword="false"/> when the
    /// item is gone or another owner now holds it, so the caller must stop before any further side effect.
    /// </summary>
    Task<bool> TryRenewLeaseAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        DateTimeOffset now,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default);

    /// <summary>Releases a held lease and records exponential backoff after a transient failure.</summary>
    Task RecordFailureBackoffAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        DateTimeOffset now,
        TimeSpan pollInterval,
        TimeSpan maxBackoff,
        CancellationToken cancellationToken = default);

    /// <summary>Releases a held lease without applying failure backoff.</summary>
    Task ReleaseLeaseAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        CancellationToken cancellationToken = default);

    /// <summary>Removes a worklist entry when committed projection state has reached a terminal or active status.</summary>
    Task RemoveIfConvergedAsync(
        string tenantId,
        string partyId,
        long minimumSequenceNumber,
        CancellationToken cancellationToken = default);
}
