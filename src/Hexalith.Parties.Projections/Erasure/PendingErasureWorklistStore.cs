using Hexalith.EventStore.Client.Projections;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Models;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Projections.Erasure;

/// <summary>
/// Sequence-guarded two-tier pending-erasure worklist persisted in <see cref="IReadModelStore"/>.
/// </summary>
public sealed class PendingErasureWorklistStore(
    IReadModelStore readModelStore,
    IOptions<PartySdkReadModelOptions> options) : IPendingErasureWorklistStore
{
    private const int MaxOptimisticAttempts = 5;

    private string StoreName => options.Value.GetStoreName();

    /// <inheritdoc />
    public async Task ReconcileAsync(PendingErasureReconciliation reconciliation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(reconciliation);
        PartySdkReadModelAddresses.ValidateSegment(reconciliation.TenantId, nameof(reconciliation));
        PartySdkReadModelAddresses.ValidateSegment(reconciliation.PartyId, nameof(reconciliation));
        cancellationToken.ThrowIfCancellationRequested();

        string tenantKey = PendingErasureWorklistAddresses.TenantWorklist(reconciliation.TenantId);
        bool isTerminalOrCancelled = reconciliation.Status is ErasureStatus.Active or ErasureStatus.Erased;

        if (isTerminalOrCancelled)
        {
            await RemoveEntryAsync(reconciliation.TenantId, tenantKey, reconciliation.PartyId, reconciliation.SequenceNumber, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        await UpsertEntryAsync(reconciliation, tenantKey, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetActiveTenantsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ReadModelEntry<PendingErasureTenantIndex> entry = await readModelStore
            .GetAsync<PendingErasureTenantIndex>(StoreName, PendingErasureWorklistAddresses.TenantsIndexKey, cancellationToken)
            .ConfigureAwait(false);
        return entry.Value?.Tenants ?? [];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PendingErasureWorkItem>> GetTenantWorkItemsAsync(
        string tenantId,
        CancellationToken cancellationToken = default)
    {
        PartySdkReadModelAddresses.ValidateSegment(tenantId, nameof(tenantId));
        cancellationToken.ThrowIfCancellationRequested();
        string tenantKey = PendingErasureWorklistAddresses.TenantWorklist(tenantId);
        ReadModelEntry<PendingErasureTenantWorklist> entry = await readModelStore
            .GetAsync<PendingErasureTenantWorklist>(StoreName, tenantKey, cancellationToken)
            .ConfigureAwait(false);
        return entry.Value?.Items is { Count: > 0 } items
            ? [.. items.Values]
            : [];
    }

    /// <inheritdoc />
    public async Task<PendingErasureWorkItem?> TryAcquireLeaseAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        DateTimeOffset now,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default)
    {
        PartySdkReadModelAddresses.ValidateSegment(tenantId, nameof(tenantId));
        PartySdkReadModelAddresses.ValidateSegment(partyId, nameof(partyId));
        ArgumentException.ThrowIfNullOrWhiteSpace(leaseOwner);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(leaseDuration, TimeSpan.Zero);
        cancellationToken.ThrowIfCancellationRequested();

        string tenantKey = PendingErasureWorklistAddresses.TenantWorklist(tenantId);
        ReadModelEntry<PendingErasureTenantWorklist> precheck = await readModelStore
            .GetAsync<PendingErasureTenantWorklist>(StoreName, tenantKey, cancellationToken)
            .ConfigureAwait(false);
        if (!TryGetAcquirableItem(precheck.Value, partyId, leaseOwner, now, out _))
        {
            return null;
        }

        PendingErasureWorkItem? acquired = null;
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    if (!TryGetAcquirableItem(current, partyId, leaseOwner, now, out PendingErasureWorkItem? existing))
                    {
                        acquired = null;
                        throw new WorklistUpdateSkippedException();
                    }

                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    PendingErasureWorkItem updated = existing! with
                    {
                        LeaseOwner = leaseOwner,
                        LeaseExpiresAt = now + leaseDuration,
                    };
                    items[partyId] = updated;
                    acquired = updated;
                    return (current ?? new PendingErasureTenantWorklist()) with { Items = items };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
            return null;
        }

        return acquired;
    }

    /// <inheritdoc />
    public async Task<bool> TryRenewLeaseAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        DateTimeOffset now,
        TimeSpan leaseDuration,
        CancellationToken cancellationToken = default)
    {
        PartySdkReadModelAddresses.ValidateSegment(tenantId, nameof(tenantId));
        PartySdkReadModelAddresses.ValidateSegment(partyId, nameof(partyId));
        ArgumentException.ThrowIfNullOrWhiteSpace(leaseOwner);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(leaseDuration, TimeSpan.Zero);
        cancellationToken.ThrowIfCancellationRequested();

        string tenantKey = PendingErasureWorklistAddresses.TenantWorklist(tenantId);
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    if (current?.Items is null
                        || !current.Items.TryGetValue(partyId, out PendingErasureWorkItem? existing)
                        || existing is null
                        || existing.LeaseExpiresAt is null || existing.LeaseExpiresAt <= now
                        || !string.Equals(existing.LeaseOwner, leaseOwner, StringComparison.Ordinal))
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    items[partyId] = existing with { LeaseExpiresAt = now + leaseDuration };
                    return (current ?? new PendingErasureTenantWorklist()) with { Items = items };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
            return false;
        }

        return true;
    }

    /// <inheritdoc />
    public async Task RecordFailureBackoffAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        DateTimeOffset now,
        TimeSpan pollInterval,
        TimeSpan maxBackoff,
        CancellationToken cancellationToken = default)
    {
        PartySdkReadModelAddresses.ValidateSegment(tenantId, nameof(tenantId));
        PartySdkReadModelAddresses.ValidateSegment(partyId, nameof(partyId));
        ArgumentException.ThrowIfNullOrWhiteSpace(leaseOwner);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(pollInterval, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxBackoff, pollInterval);
        cancellationToken.ThrowIfCancellationRequested();

        string tenantKey = PendingErasureWorklistAddresses.TenantWorklist(tenantId);
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    if (current?.Items is null
                        || !current.Items.TryGetValue(partyId, out PendingErasureWorkItem? existing)
                        || !string.Equals(existing.LeaseOwner, leaseOwner, StringComparison.Ordinal))
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    int nextAttemptCount = checked(existing.AttemptCount + 1);
                    TimeSpan delay = ComputeBackoff(pollInterval, maxBackoff, nextAttemptCount);
                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    items[partyId] = existing with
                    {
                        AttemptCount = nextAttemptCount,
                        NextAttemptAt = now + delay,
                        LeaseOwner = null,
                        LeaseExpiresAt = null,
                    };
                    return (current ?? new PendingErasureTenantWorklist()) with { Items = items };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
            // Entry already removed or lease taken over after expiry.
        }
    }

    /// <inheritdoc />
    public async Task ReleaseLeaseAsync(
        string tenantId,
        string partyId,
        string leaseOwner,
        CancellationToken cancellationToken = default)
    {
        PartySdkReadModelAddresses.ValidateSegment(tenantId, nameof(tenantId));
        PartySdkReadModelAddresses.ValidateSegment(partyId, nameof(partyId));
        ArgumentException.ThrowIfNullOrWhiteSpace(leaseOwner);
        cancellationToken.ThrowIfCancellationRequested();

        string tenantKey = PendingErasureWorklistAddresses.TenantWorklist(tenantId);
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    if (current?.Items is null
                        || !current.Items.TryGetValue(partyId, out PendingErasureWorkItem? existing)
                        || !string.Equals(existing.LeaseOwner, leaseOwner, StringComparison.Ordinal))
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    items[partyId] = existing with
                    {
                        LeaseOwner = null,
                        LeaseExpiresAt = null,
                    };
                    return (current ?? new PendingErasureTenantWorklist()) with { Items = items };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
            // Entry already removed or lease no longer held by this owner.
        }
    }

    /// <inheritdoc />
    public Task RemoveIfConvergedAsync(
        string tenantId,
        string partyId,
        long minimumSequenceNumber,
        CancellationToken cancellationToken = default)
        => ReconcileAsync(
            new PendingErasureReconciliation(
                tenantId,
                partyId,
                ErasureStatus.Active,
                minimumSequenceNumber,
                DateTimeOffset.UnixEpoch,
                RequestedAt: null,
                RequestedSequenceNumber: null),
            cancellationToken);

    private async Task UpsertEntryAsync(
        PendingErasureReconciliation reconciliation,
        string tenantKey,
        CancellationToken cancellationToken)
    {
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    if (current?.RemovedThrough.TryGetValue(reconciliation.PartyId, out long removed) == true
                        && removed >= reconciliation.SequenceNumber)
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    if (items.TryGetValue(reconciliation.PartyId, out PendingErasureWorkItem? existing))
                    {
                        if (reconciliation.SequenceNumber < existing.LastSequenceNumber)
                        {
                            throw new WorklistUpdateSkippedException();
                        }

                        bool isNewRequest = reconciliation.RequestedSequenceNumber is { } incoming
                            && (incoming > existing.RequestedSequenceNumber
                                || (reconciliation.Status == ErasureStatus.ErasurePending
                                    && reconciliation.RequestedAt != existing.RequestedAt));
                        if (reconciliation.SequenceNumber == existing.LastSequenceNumber && !isNewRequest)
                        {
                            throw new WorklistUpdateSkippedException();
                        }

                        bool statusChanged = reconciliation.Status != existing.Status;

                        items[reconciliation.PartyId] = existing with
                        {
                            Status = reconciliation.Status,
                            ConfirmedBeginSequence = isNewRequest ? null : existing.ConfirmedBeginSequence,
                            PendingCertificate = isNewRequest ? null : existing.PendingCertificate,
                            LeaseOwner = isNewRequest ? null : existing.LeaseOwner,
                            LeaseExpiresAt = isNewRequest ? null : existing.LeaseExpiresAt,
                            RequestedAt = isNewRequest
                                ? reconciliation.RequestedAt ?? reconciliation.TransitionAt
                                : existing.RequestedAt,
                            RequestedSequenceNumber = isNewRequest
                                ? reconciliation.RequestedSequenceNumber!.Value
                                : existing.RequestedSequenceNumber,
                            LastSequenceNumber = reconciliation.SequenceNumber,
                            LastTransitionAt = reconciliation.TransitionAt,
                            AttemptCount = isNewRequest || statusChanged ? 0 : existing.AttemptCount,
                            NextAttemptAt = isNewRequest || statusChanged ? null : existing.NextAttemptAt,
                        };
                    }
                    else
                    {
                        items[reconciliation.PartyId] = new PendingErasureWorkItem
                        {
                            TenantId = reconciliation.TenantId,
                            PartyId = reconciliation.PartyId,
                            Status = reconciliation.Status,
                            RequestedAt = reconciliation.RequestedAt ?? reconciliation.TransitionAt,
                            RequestedSequenceNumber = reconciliation.RequestedSequenceNumber ?? reconciliation.SequenceNumber,
                            LastSequenceNumber = reconciliation.SequenceNumber,
                            LastTransitionAt = reconciliation.TransitionAt,
                        };
                    }

                    return (current ?? new PendingErasureTenantWorklist()) with { Items = items };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
            // Already at or past this sequence; still verify the global tenants pointer below
            // so a crash between tier-2 and tier-1 writes converges on redelivery.
        }

        await RepairDiscoveryAsync(reconciliation.TenantId, tenantKey, cancellationToken).ConfigureAwait(false);
    }

    private async Task RemoveEntryAsync(
        string tenantId,
        string tenantKey,
        string partyId,
        long sequenceNumber,
        CancellationToken cancellationToken)
    {
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    current ??= new PendingErasureTenantWorklist();
                    if ((current.Items.TryGetValue(partyId, out PendingErasureWorkItem? existing)
                            && sequenceNumber < existing.LastSequenceNumber)
                        || (current.RemovedThrough.TryGetValue(partyId, out long removed) && removed >= sequenceNumber))
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    _ = items.Remove(partyId);
                    return current with
                    {
                        Items = items,
                        RemovedThrough = new(current.RemovedThrough, StringComparer.Ordinal) { [partyId] = sequenceNumber },
                    };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
        }

        await RepairDiscoveryAsync(tenantId, tenantKey, cancellationToken).ConfigureAwait(false);
    }

    private async Task RepairDiscoveryAsync(string tenantId, string tenantKey, CancellationToken cancellationToken)
    {
        // Read the pointer first. Even an already-indexed enqueue must change its ETag
        // so an older observation of an empty tenant cannot remove the pointer.
        const string indexKey = PendingErasureWorklistAddresses.TenantsIndexKey;
        for (int attempt = 0; attempt < MaxOptimisticAttempts; attempt++)
        {
            ReadModelEntry<PendingErasureTenantIndex> index = await readModelStore
                .GetAsync<PendingErasureTenantIndex>(StoreName, indexKey, cancellationToken).ConfigureAwait(false);
            ReadModelEntry<PendingErasureTenantWorklist> tenant = await readModelStore
                .GetAsync<PendingErasureTenantWorklist>(StoreName, tenantKey, cancellationToken).ConfigureAwait(false);
            HashSet<string> tenants = new(index.Value?.Tenants ?? [], StringComparer.Ordinal);
            if (tenant.Value?.Items is { Count: > 0 })
            {
                _ = tenants.Add(tenantId);
            }
            else if (!tenants.Remove(tenantId))
            {
                return;
            }

            var next = new PendingErasureTenantIndex { Tenants = [.. tenants.Order(StringComparer.Ordinal)] };
            if (await readModelStore.TrySaveAsync(StoreName, indexKey, next, index.ETag ?? string.Empty, cancellationToken)
                .ConfigureAwait(false))
            {
                return;
            }
        }

        throw new InvalidOperationException("Erasure tenant discovery update conflicted.");
    }

    private static bool TryGetAcquirableItem(
        PendingErasureTenantWorklist? worklist,
        string partyId,
        string leaseOwner,
        DateTimeOffset now,
        out PendingErasureWorkItem? item)
    {
        item = null;
        if (worklist?.Items is null || !worklist.Items.TryGetValue(partyId, out PendingErasureWorkItem? candidate))
        {
            return false;
        }

        if (candidate.Status is ErasureStatus.Active or ErasureStatus.Erased)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(candidate.LeaseOwner)
            && !string.Equals(candidate.LeaseOwner, leaseOwner, StringComparison.Ordinal)
            && candidate.LeaseExpiresAt is { } expiresAt
            && expiresAt > now)
        {
            return false;
        }

        if (candidate.NextAttemptAt is { } nextAttemptAt && nextAttemptAt > now)
        {
            return false;
        }

        item = candidate;
        return true;
    }

    private static Dictionary<string, PendingErasureWorkItem> CopyItems(PendingErasureTenantWorklist? current)
        => current?.Items is { Count: > 0 } existing
            ? new Dictionary<string, PendingErasureWorkItem>(existing, StringComparer.Ordinal)
            : new Dictionary<string, PendingErasureWorkItem>(StringComparer.Ordinal);

    private static TimeSpan ComputeBackoff(TimeSpan pollInterval, TimeSpan maxBackoff, int attemptCount)
    {
        int exponent = Math.Clamp(attemptCount - 1, 0, 30);
        double multiplier = Math.Pow(2d, exponent);
        double computedTicks = pollInterval.Ticks * multiplier;
        if (double.IsNaN(computedTicks) || double.IsInfinity(computedTicks) || computedTicks >= maxBackoff.Ticks)
        {
            return maxBackoff;
        }

        return TimeSpan.FromTicks((long)computedTicks);
    }

    private sealed class WorklistUpdateSkippedException : Exception;
}
