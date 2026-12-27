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
                    return new PendingErasureTenantWorklist { Items = items };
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
                        || !string.Equals(existing.LeaseOwner, leaseOwner, StringComparison.Ordinal))
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    items[partyId] = existing with { LeaseExpiresAt = now + leaseDuration };
                    return new PendingErasureTenantWorklist { Items = items };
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
                    return new PendingErasureTenantWorklist { Items = items };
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
                    return new PendingErasureTenantWorklist { Items = items };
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
        bool wroteItem = false;
        bool wasNonEmpty = false;
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    wasNonEmpty = items.Count > 0;
                    if (items.TryGetValue(reconciliation.PartyId, out PendingErasureWorkItem? existing))
                    {
                        if (reconciliation.SequenceNumber < existing.LastSequenceNumber)
                        {
                            throw new WorklistUpdateSkippedException();
                        }

                        if (reconciliation.SequenceNumber == existing.LastSequenceNumber
                            && reconciliation.Status == existing.Status)
                        {
                            throw new WorklistUpdateSkippedException();
                        }

                        bool isNewRequest = reconciliation.Status == ErasureStatus.ErasurePending
                            && reconciliation.RequestedSequenceNumber is { } incomingRequestedSequence
                            && incomingRequestedSequence > existing.RequestedSequenceNumber;
                        bool statusChanged = reconciliation.Status != existing.Status;

                        items[reconciliation.PartyId] = existing with
                        {
                            Status = reconciliation.Status,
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

                    wroteItem = true;
                    return new PendingErasureTenantWorklist { Items = items };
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

        if (!wasNonEmpty || !wroteItem)
        {
            await EnsureTenantInIndexAsync(reconciliation.TenantId, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await EnsureTenantInIndexIfMissingAsync(reconciliation.TenantId, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task RemoveEntryAsync(
        string tenantId,
        string tenantKey,
        string partyId,
        long sequenceNumber,
        CancellationToken cancellationToken)
    {
        bool isNowEmpty = false;
        try
        {
            PendingErasureTenantWorklist updated = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
                readModelStore,
                StoreName,
                tenantKey,
                current =>
                {
                    if (current?.Items is null
                        || !current.Items.TryGetValue(partyId, out PendingErasureWorkItem? existing)
                        || sequenceNumber < existing.LastSequenceNumber)
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    Dictionary<string, PendingErasureWorkItem> items = CopyItems(current);
                    _ = items.Remove(partyId);
                    return new PendingErasureTenantWorklist { Items = items };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            isNowEmpty = updated.Items.Count == 0;
        }
        catch (WorklistUpdateSkippedException)
        {
            ReadModelEntry<PendingErasureTenantWorklist> current = await readModelStore
                .GetAsync<PendingErasureTenantWorklist>(StoreName, tenantKey, cancellationToken)
                .ConfigureAwait(false);
            isNowEmpty = current.Value?.Items is not { Count: > 0 };
        }

        if (isNowEmpty)
        {
            await PruneTenantIfEmptyAsync(tenantId, tenantKey, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task EnsureTenantInIndexIfMissingAsync(string tenantId, CancellationToken cancellationToken)
    {
        ReadModelEntry<PendingErasureTenantIndex> entry = await readModelStore
            .GetAsync<PendingErasureTenantIndex>(StoreName, PendingErasureWorklistAddresses.TenantsIndexKey, cancellationToken)
            .ConfigureAwait(false);
        if (entry.Value?.Tenants.Contains(tenantId, StringComparer.Ordinal) == true)
        {
            return;
        }

        await EnsureTenantInIndexAsync(tenantId, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureTenantInIndexAsync(string tenantId, CancellationToken cancellationToken)
    {
        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantIndex>(
                readModelStore,
                StoreName,
                PendingErasureWorklistAddresses.TenantsIndexKey,
                current =>
                {
                    HashSet<string> tenants = new(current?.Tenants ?? [], StringComparer.Ordinal);
                    if (!tenants.Add(tenantId))
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    return new PendingErasureTenantIndex
                    {
                        Tenants = [.. tenants.OrderBy(static id => id, StringComparer.Ordinal)],
                    };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
            // Tenant pointer is already present.
        }
    }

    private async Task PruneTenantIfEmptyAsync(
        string tenantId,
        string tenantKey,
        CancellationToken cancellationToken)
    {
        ReadModelEntry<PendingErasureTenantIndex> indexEntry = await readModelStore
            .GetAsync<PendingErasureTenantIndex>(StoreName, PendingErasureWorklistAddresses.TenantsIndexKey, cancellationToken)
            .ConfigureAwait(false);
        if (indexEntry.Value?.Tenants.Contains(tenantId, StringComparer.Ordinal) != true)
        {
            return;
        }

        ReadModelEntry<PendingErasureTenantWorklist> tenantCheck = await readModelStore
            .GetAsync<PendingErasureTenantWorklist>(StoreName, tenantKey, cancellationToken)
            .ConfigureAwait(false);
        if (tenantCheck.Value?.Items is { Count: > 0 })
        {
            return;
        }

        try
        {
            _ = await ReadModelWritePolicy.UpdateAsync<PendingErasureTenantIndex>(
                readModelStore,
                StoreName,
                PendingErasureWorklistAddresses.TenantsIndexKey,
                current =>
                {
                    HashSet<string> tenants = new(current?.Tenants ?? [], StringComparer.Ordinal);
                    if (!tenants.Remove(tenantId))
                    {
                        throw new WorklistUpdateSkippedException();
                    }

                    return new PendingErasureTenantIndex
                    {
                        Tenants = [.. tenants.OrderBy(static id => id, StringComparer.Ordinal)],
                    };
                },
                logger: null,
                maxAttempts: MaxOptimisticAttempts,
                cancellationToken: cancellationToken).ConfigureAwait(false);
        }
        catch (WorklistUpdateSkippedException)
        {
            return;
        }

        // Guard against a concurrent upsert for another party in the same tenant landing while
        // the pointer was being pruned.
        ReadModelEntry<PendingErasureTenantWorklist> postCheck = await readModelStore
            .GetAsync<PendingErasureTenantWorklist>(StoreName, tenantKey, cancellationToken)
            .ConfigureAwait(false);
        if (postCheck.Value?.Items is { Count: > 0 })
        {
            await EnsureTenantInIndexAsync(tenantId, cancellationToken).ConfigureAwait(false);
        }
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
