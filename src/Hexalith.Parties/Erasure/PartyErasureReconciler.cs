using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Client.Projections;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Erasure;
using Hexalith.Parties.Projections.Models;
using Hexalith.Parties.Security;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Erasure;

/// <summary>
/// Deterministic, lease-guarded GDPR erasure reconciler driving pending worklist items through
/// two-phase cancellation fencing, key destruction, certification, store verification, and terminal events.
/// </summary>
public sealed partial class PartyErasureReconciler(
    IPendingErasureWorklistStore worklistStore,
    IPartyErasureCommandSubmitter commandSubmitter,
    PartyErasureOrchestrator erasureOrchestrator,
    IPartyErasureRecordStore erasureRecordStore,
    IReadModelStore readModelStore,
    IOptions<PartySdkReadModelOptions> readModelOptions,
    IOptionsMonitor<PartiesErasureWorkerOptions> workerOptions,
    PartyErasureObservability observability,
    TimeProvider timeProvider,
    ILogger<PartyErasureReconciler> logger,
    ErasurePrerequisites prerequisites)
{
    private readonly HashSet<(string Tenant, string Party, long Request)> _credentialFailures = [];
    private bool _incomplete;

    private string ReadModelStoreName
    {
        get
        {
            string value = readModelOptions.Value.ReadModelStateStoreName;
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            return value;
        }
    }

    /// <summary>
    /// Runs one deterministic monitoring and reconciliation pass across all active tenants.
    /// </summary>
    public async Task ProcessOnceAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        PartiesErasureWorkerOptions options = workerOptions.CurrentValue;
        _incomplete = false;
        List<PendingErasureWorkItem> allItems = await CollectAllWorkItemsAsync(cancellationToken)
            .ConfigureAwait(false);
        UpdateMonitoringSnapshot(allItems, options, emitOverdueWarning: true);

        // Disabling the worker stops processing only; overdue monitoring above keeps running.
        if (!options.Enabled || allItems.Count == 0 || !prerequisites.Available
            || !readModelOptions.Value.HistoricalPrivateRecoveryReconciliationAttested || !commandSubmitter.AreCredentialsConfigured)
        {
            return;
        }

        allItems.Sort(static (left, right) =>
        {
            int requestedCompare = left.RequestedAt.CompareTo(right.RequestedAt);
            if (requestedCompare != 0)
            {
                return requestedCompare;
            }

            int tenantCompare = StringComparer.Ordinal.Compare(left.TenantId, right.TenantId);
            return tenantCompare != 0
                ? tenantCompare
                : StringComparer.Ordinal.Compare(left.PartyId, right.PartyId);
        });

        bool processedAny = false;
        foreach (PendingErasureWorkItem item in allItems)
        {
            cancellationToken.ThrowIfCancellationRequested();

            DateTimeOffset now = timeProvider.GetUtcNow();
            if (!prerequisites.PostShredDeliveryQualified && item.Status is ErasureStatus.ErasurePending or ErasureStatus.ErasureInProgress)
            {
                continue;
            }

            if (item.Status == ErasureStatus.ErasurePending && now < item.RequestedAt + options.GracePeriod)
            {
                continue;
            }

            if (item.NextAttemptAt is { } nextAttempt && now < nextAttempt)
            {
                continue;
            }

            try
            {
                string owner = UniqueIdHelper.GenerateSortableUniqueStringId();
                PendingErasureWorkItem? leased = await worklistStore
                    .TryAcquireLeaseAsync(item.TenantId, item.PartyId, owner, now, options.LeaseDuration, cancellationToken)
                    .ConfigureAwait(false);
                if (leased is null)
                {
                    continue;
                }

                processedAny = true;
                await ProcessLeasedItemAsync(leased, options, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                _incomplete = true;
                LogStageException("lease", ex.GetType().Name);
            }
        }

        if (processedAny || _incomplete)
        {
            List<PendingErasureWorkItem> remaining = await CollectAllWorkItemsAsync(cancellationToken)
                .ConfigureAwait(false);
            UpdateMonitoringSnapshot(remaining, options, emitOverdueWarning: false);
        }
    }

    private async Task<List<PendingErasureWorkItem>> CollectAllWorkItemsAsync(CancellationToken cancellationToken)
    {
        List<PendingErasureWorkItem> allItems = [];
        try
        {
            IReadOnlyList<string> tenants = await worklistStore.GetActiveTenantsAsync(cancellationToken).ConfigureAwait(false);
            foreach (string tenant in tenants)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    allItems.AddRange(await worklistStore.GetTenantWorkItemsAsync(tenant, cancellationToken).ConfigureAwait(false));
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    _incomplete = true;
                    LogStageException("tenant_scan", ex.GetType().Name);
                }
            }
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _incomplete = true;
            LogStageException("discovery", ex.GetType().Name);
        }

        return allItems;
    }

    private void UpdateMonitoringSnapshot(
        IReadOnlyList<PendingErasureWorkItem> items,
        PartiesErasureWorkerOptions options,
        bool emitOverdueWarning)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        int overdueCount = 0;
        double oldestAgeSeconds = 0d;

        for (int index = 0; index < items.Count; index++)
        {
            TimeSpan agePastGrace = now - (items[index].RequestedAt + options.GracePeriod);
            if (agePastGrace > TimeSpan.Zero)
            {
                double seconds = agePastGrace.TotalSeconds;
                if (seconds > oldestAgeSeconds)
                {
                    oldestAgeSeconds = seconds;
                }

                if (agePastGrace >= options.OverduePendingThreshold)
                {
                    overdueCount++;
                }
            }
        }

        // A partial scan cannot establish that previously denied work has left the queue.
        if (!_incomplete)
        {
            _credentialFailures.IntersectWith(items.Select(WorkIdentity));
        }

        bool blocked = options.Enabled && items.Count > 0
            && (!readModelOptions.Value.HistoricalPrivateRecoveryReconciliationAttested || !prerequisites.Available
                || (!prerequisites.PostShredDeliveryQualified
                    && items.Any(static item => item.Status is ErasureStatus.ErasurePending or ErasureStatus.ErasureInProgress)));
        observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(
            items.Count, overdueCount, oldestAgeSeconds,
            options.Enabled && (!commandSubmitter.AreCredentialsConfigured || _credentialFailures.Count > 0))
        {
            ScanIncomplete = _incomplete,
            CleanupUnavailable = blocked,
        });

        if (emitOverdueWarning && overdueCount > 0)
        {
            LogOverduePendingErasures(
                overdueCount,
                Math.Round(oldestAgeSeconds, 1),
                options.OverduePendingThreshold.TotalSeconds);
        }
    }

    private static (string Tenant, string Party, long Request) WorkIdentity(PendingErasureWorkItem item)
        => (item.TenantId, item.PartyId, item.RequestedSequenceNumber);

    private async Task<bool> TryRenewLeaseAsync(
        PendingErasureWorkItem item,
        PartiesErasureWorkerOptions options,
        string stage,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = timeProvider.GetUtcNow();
        bool renewed = await worklistStore
            .TryRenewLeaseAsync(
                item.TenantId,
                item.PartyId,
                item.LeaseOwner!,
                now,
                options.LeaseDuration,
                cancellationToken)
            .ConfigureAwait(false);
        renewed &= timeProvider.GetUtcNow() < now + options.LeaseDuration;
        if (!renewed)
        {
            observability.RecordFailed(stage, "lease_lost");
            LogLeaseLost(stage);
        }

        return renewed;
    }

    private Task<PendingErasureTenantWorklist> CheckpointAsync(
        PendingErasureWorkItem item,
        Func<PendingErasureWorkItem, PendingErasureWorkItem> update,
        CancellationToken cancellationToken)
        => ReadModelWritePolicy.UpdateAsync<PendingErasureTenantWorklist>(
            readModelStore, ReadModelStoreName, PendingErasureWorklistAddresses.TenantWorklist(item.TenantId),
            current =>
            {
                if (current is null || !current.Items.TryGetValue(item.PartyId, out PendingErasureWorkItem? active)
                    || active.RequestedSequenceNumber != item.RequestedSequenceNumber
                    || active.LeaseOwner != item.LeaseOwner || active.LeaseExpiresAt is null
                    || active.LeaseExpiresAt <= timeProvider.GetUtcNow())
                {
                    throw new InvalidOperationException("Erasure lease lost.");
                }

                return current with
                {
                    Items = new(current.Items, StringComparer.Ordinal)
                    {
                        [item.PartyId] = update(active),
                    },
                };
            }, cancellationToken: cancellationToken);

    private async Task ProcessLeasedItemAsync(
        PendingErasureWorkItem item,
        PartiesErasureWorkerOptions options,
        CancellationToken cancellationToken)
    {
        string currentStage = "begin";
        try
        {
            ErasureStatus currentStatus = item.Status;
            ErasureCertificate? verifiedCertificate = null;

            // A confirmed start survives a crash between deletion and evidence publication.
            // Projection of Started alone does not establish a gateway receipt.
            if (currentStatus is ErasureStatus.ErasurePending or ErasureStatus.ErasureInProgress
                && item.ConfirmedBeginSequence == item.RequestedSequenceNumber)
            {
                currentStatus = ErasureStatus.ErasureInProgress;
            }
            else if (currentStatus == ErasureStatus.ErasureInProgress)
            {
                verifiedCertificate = await erasureRecordStore.GetCertificateAsync(item.TenantId, item.PartyId, cancellationToken)
                    .ConfigureAwait(false);
            }

            if (currentStatus == ErasureStatus.ErasurePending
                || (currentStatus == ErasureStatus.ErasureInProgress
                    && item.ConfirmedBeginSequence != item.RequestedSequenceNumber
                    && !IsValidVerifiedCertificate(verifiedCertificate, item.TenantId, item.PartyId)))
            {
                currentStage = "begin";
                DateTimeOffset now = timeProvider.GetUtcNow();
                if (now < item.RequestedAt + options.GracePeriod)
                {
                    await worklistStore
                        .ReleaseLeaseAsync(item.TenantId, item.PartyId, item.LeaseOwner!, cancellationToken)
                        .ConfigureAwait(false);
                    return;
                }

                if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                {
                    return;
                }

                observability.RecordAttempt(currentStage);
                BeginPartyErasure beginCommand = new()
                {
                    PartyId = item.PartyId,
                    TenantId = item.TenantId,
                    StartedAt = now,
                    ExpectedRequestedAt = item.RequestedAt,
                    GracePeriodEndsAt = item.RequestedAt + options.GracePeriod,
                };

                PartyErasureCommandSubmissionResult beginResult = await commandSubmitter
                    .SubmitAndAwaitAsync(
                        item.TenantId,
                        item.PartyId,
                        nameof(BeginPartyErasure),
                        beginCommand,
                        PartiesErasureWorkerOptions.DefaultPrincipalId,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (beginResult.Outcome == PartyErasureCommandOutcome.Rejected)
                {
                    _ = _credentialFailures.Remove(WorkIdentity(item));
                    observability.RecordCompleted(currentStage, "rejected");
                    await TryConvergeRejectedOrCompletedAsync(item, options, cancellationToken)
                        .ConfigureAwait(false);
                    return;
                }

                if (beginResult.Outcome != PartyErasureCommandOutcome.Completed)
                {
                    HandleCommandFailure(item, currentStage, beginResult);
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                _ = _credentialFailures.Remove(WorkIdentity(item));
                observability.RecordCompleted(currentStage, "completed");
                _ = await CheckpointAsync(item,
                    static active => active with { ConfirmedBeginSequence = active.RequestedSequenceNumber },
                    cancellationToken).ConfigureAwait(false);
                currentStatus = ErasureStatus.ErasureInProgress;
            }

            // Stage 2: KMS key destruction, durable certificate persistence, and MarkPartyEncryptionKeyDeleted.
            if (currentStatus == ErasureStatus.ErasureInProgress)
            {
                currentStage = "key_destruction";
                if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                {
                    return;
                }

                await erasureOrchestrator.FenceKeyCreationAsync(item.TenantId, item.PartyId, cancellationToken).ConfigureAwait(false);
                ErasureCertificate? existingCertificate = await erasureRecordStore
                    .GetCertificateAsync(item.TenantId, item.PartyId, cancellationToken)
                    .ConfigureAwait(false);

                if ((existingCertificate is { VerificationStatus: ErasureVerificationStatus.Verified } || item.PendingCertificate is not null)
                    && !await erasureOrchestrator.KeysAbsentAsync(item.TenantId, item.PartyId, cancellationToken).ConfigureAwait(false))
                {
                    throw new InvalidOperationException("Key inventory contradicts destruction evidence.");
                }

                if (IsValidVerifiedCertificate(existingCertificate, item.TenantId, item.PartyId))
                {
                    verifiedCertificate = existingCertificate;
                }
                else
                {
                    using var leaseBudget = new CancellationTokenSource(options.LeaseDuration, timeProvider);
                    using var destructiveCall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, leaseBudget.Token);
                    if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    if (!prerequisites.PostShredDeliveryQualified || !prerequisites.Available || !commandSubmitter.AreCredentialsConfigured)
                    {
                        await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                        return;
                    }

                    observability.RecordAttempt(currentStage);
                    ErasureCertificate? freshCertificate = item.PendingCertificate
                        ?? await erasureOrchestrator.ExecuteKeyDestructionAsync(item.TenantId, item.PartyId, maxAttempts: 1, destructiveCall.Token)
                            .ConfigureAwait(false);
                    if (!IsValidVerifiedCertificate(freshCertificate, item.TenantId, item.PartyId))
                    {
                        observability.RecordFailed(currentStage, "destruction_failed");
                        await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                        return;
                    }

                    // Stage the winning certificate under the same ETag as lease ownership.
                    // A takeover reuses it even if the security store was offline after KMS.
                    PendingErasureTenantWorklist staged = await CheckpointAsync(item,
                        active => active with { PendingCertificate = active.PendingCertificate ?? freshCertificate },
                        cancellationToken).ConfigureAwait(false);
                    if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    await erasureRecordStore.SaveCertificateAsync(staged.Items[item.PartyId].PendingCertificate!, cancellationToken)
                        .ConfigureAwait(false);
                    verifiedCertificate = await erasureRecordStore.GetCertificateAsync(item.TenantId, item.PartyId, cancellationToken)
                        .ConfigureAwait(false);
                    if (!IsValidVerifiedCertificate(verifiedCertificate, item.TenantId, item.PartyId))
                    {
                        throw new InvalidOperationException("Verified certificate was not persisted.");
                    }

                    observability.RecordCompleted(currentStage, "completed");
                }

                currentStage = "mark_key_deleted";
                if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                {
                    return;
                }

                observability.RecordAttempt(currentStage);
                MarkPartyEncryptionKeyDeleted keyDeletedCommand = new()
                {
                    PartyId = item.PartyId,
                    TenantId = item.TenantId,
                    DeletedAt = verifiedCertificate!.Timestamp,
                };

                PartyErasureCommandSubmissionResult deletedResult = await commandSubmitter
                    .SubmitAndAwaitAsync(
                        item.TenantId,
                        item.PartyId,
                        nameof(MarkPartyEncryptionKeyDeleted),
                        keyDeletedCommand,
                        PartiesErasureWorkerOptions.DefaultPrincipalId,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (deletedResult.Outcome != PartyErasureCommandOutcome.Completed)
                {
                    HandleCommandFailure(item, currentStage, deletedResult);
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                _ = _credentialFailures.Remove(WorkIdentity(item));
                observability.RecordCompleted(currentStage, "completed");
                currentStatus = ErasureStatus.KeyDestroyed;
            }

            // Stage 3: Store cleanup, durable verification report, MarkErasureVerified, and CompletePartyErasure.
            if (currentStatus is ErasureStatus.KeyDestroyed
                or ErasureStatus.VerificationInProgress
                or ErasureStatus.Verified)
            {
                currentStage = "verification";
                if (verifiedCertificate is null)
                {
                    // A previous deployment may have committed deletion before retry fencing existed.
                    if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    await erasureOrchestrator.FenceKeyCreationAsync(item.TenantId, item.PartyId, cancellationToken).ConfigureAwait(false);
                    if (!await erasureOrchestrator.KeysAbsentAsync(item.TenantId, item.PartyId, cancellationToken).ConfigureAwait(false))
                    {
                        throw new InvalidOperationException("Key inventory contradicts destruction evidence.");
                    }
                }

                verifiedCertificate ??= await erasureRecordStore
                    .GetCertificateAsync(item.TenantId, item.PartyId, cancellationToken)
                    .ConfigureAwait(false);
                if (!IsValidVerifiedCertificate(verifiedCertificate, item.TenantId, item.PartyId))
                {
                    observability.RecordFailed(currentStage, "certificate_unavailable");
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                ErasureVerificationReport? report = await TryGetReusableReportAsync(item, verifiedCertificate!, cancellationToken)
                    .ConfigureAwait(false);
                if (report is null)
                {
                    if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    observability.RecordAttempt(currentStage);
                    ErasureVerificationReport attempt = await erasureOrchestrator
                        .ExecuteVerificationAsync(item.TenantId, item.PartyId, verifiedCertificate!, cancellationToken)
                        .ConfigureAwait(false);
                    if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    await erasureRecordStore.SaveVerificationReportAsync(attempt, cancellationToken).ConfigureAwait(false);
                    report = await TryGetReusableReportAsync(item, verifiedCertificate!, cancellationToken).ConfigureAwait(false);
                    if (report is null)
                    {
                        observability.RecordFailed(currentStage, MapVerificationFailureOutcome(attempt.OverallStatus));
                        await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                        return;
                    }

                    observability.RecordCompleted(currentStage, "completed");
                }

                if (currentStatus != ErasureStatus.Verified)
                {
                    currentStage = "mark_verified";
                    if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    observability.RecordAttempt(currentStage);
                    MarkErasureVerified verifiedCommand = new()
                    {
                        PartyId = item.PartyId,
                        TenantId = item.TenantId,
                        VerifiedAt = report.Timestamp,
                        VerificationReportId = UniqueIdHelper.GenerateSortableUniqueStringId(),
                    };

                    PartyErasureCommandSubmissionResult verifiedResult = await commandSubmitter
                        .SubmitAndAwaitAsync(
                            item.TenantId,
                            item.PartyId,
                            nameof(MarkErasureVerified),
                            verifiedCommand,
                            PartiesErasureWorkerOptions.DefaultPrincipalId,
                            cancellationToken)
                        .ConfigureAwait(false);

                    if (verifiedResult.Outcome != PartyErasureCommandOutcome.Completed)
                    {
                        HandleCommandFailure(item, currentStage, verifiedResult);
                        await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                        return;
                    }

                    _ = _credentialFailures.Remove(WorkIdentity(item));
                    observability.RecordCompleted(currentStage, "completed");
                }

                report = await TryGetReusableReportAsync(item, verifiedCertificate!, cancellationToken).ConfigureAwait(false);
                if (report is null)
                {
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                currentStage = "complete";
                if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                {
                    return;
                }

                observability.RecordAttempt(currentStage);
                CompletePartyErasure completeCommand = new()
                {
                    PartyId = item.PartyId,
                    TenantId = item.TenantId,
                    ErasedAt = report.Timestamp,
                };

                PartyErasureCommandSubmissionResult completeResult = await commandSubmitter
                    .SubmitAndAwaitAsync(
                        item.TenantId,
                        item.PartyId,
                        nameof(CompletePartyErasure),
                        completeCommand,
                        PartiesErasureWorkerOptions.DefaultPrincipalId,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (completeResult.Outcome != PartyErasureCommandOutcome.Completed)
                {
                    HandleCommandFailure(item, currentStage, completeResult);
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                _ = _credentialFailures.Remove(WorkIdentity(item));
                observability.RecordCompleted(currentStage, "completed");
                await ReleaseAndPruneIfProjectedTerminalAsync(item, cancellationToken).ConfigureAwait(false);
                return;
            }

            await worklistStore
                .ReleaseLeaseAsync(item.TenantId, item.PartyId, item.LeaseOwner!, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            observability.RecordFailed(currentStage, "exception");
            LogStageException(currentStage, ex.GetType().Name);
            await TryRecordBackoffSafeAsync(item, options, cancellationToken).ConfigureAwait(false);
        }
    }

    private void HandleCommandFailure(PendingErasureWorkItem item, string stage, PartyErasureCommandSubmissionResult result)
    {
        if (result.CredentialsUnavailable)
        {
            _ = _credentialFailures.Add(WorkIdentity(item));
            observability.RecordFailed(stage, "credentials_unavailable");
            return;
        }

        string outcome = result.Outcome == PartyErasureCommandOutcome.Rejected ? "rejected" : "transient";
        observability.RecordFailed(stage, outcome);
    }

    private async Task TryConvergeRejectedOrCompletedAsync(
        PendingErasureWorkItem item,
        PartiesErasureWorkerOptions options,
        CancellationToken cancellationToken)
    {
        string detailKey = PartySdkReadModelAddresses.Detail(item.TenantId, item.PartyId);
        ReadModelEntry<PartyDetailSdkReadModel> entry = await readModelStore
            .GetAsync<PartyDetailSdkReadModel>(ReadModelStoreName, detailKey, cancellationToken)
            .ConfigureAwait(false);
        string? status = entry.Value?.ErasureLifecycle?.Status;
        if (entry.Value is not null
            && entry.Value.LastSequenceNumber >= item.LastSequenceNumber
            && (string.Equals(status, nameof(ErasureStatus.Active), StringComparison.Ordinal)
                || string.Equals(status, nameof(ErasureStatus.Erased), StringComparison.Ordinal)))
        {
            await worklistStore
                .RemoveIfConvergedAsync(item.TenantId, item.PartyId, entry.Value.LastSequenceNumber, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        // Projection of PartyErasureCancelled has not landed yet; back off briefly so we do not tight-loop.
        await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
    }

    private async Task ReleaseAndPruneIfProjectedTerminalAsync(
        PendingErasureWorkItem item,
        CancellationToken cancellationToken)
    {
        string detailKey = PartySdkReadModelAddresses.Detail(item.TenantId, item.PartyId);
        ReadModelEntry<PartyDetailSdkReadModel> entry = await readModelStore
            .GetAsync<PartyDetailSdkReadModel>(ReadModelStoreName, detailKey, cancellationToken)
            .ConfigureAwait(false);
        if (entry.Value is not null
            && entry.Value.LastSequenceNumber >= item.LastSequenceNumber
            && string.Equals(entry.Value.ErasureLifecycle?.Status, nameof(ErasureStatus.Erased), StringComparison.Ordinal))
        {
            await worklistStore
                .RemoveIfConvergedAsync(item.TenantId, item.PartyId, entry.Value.LastSequenceNumber, cancellationToken)
                .ConfigureAwait(false);
            return;
        }

        await worklistStore
            .ReleaseLeaseAsync(item.TenantId, item.PartyId, item.LeaseOwner!, cancellationToken)
            .ConfigureAwait(false);
    }

    private Task RecordBackoffAsync(
        PendingErasureWorkItem item,
        PartiesErasureWorkerOptions options,
        CancellationToken cancellationToken)
        => worklistStore.RecordFailureBackoffAsync(
            item.TenantId,
            item.PartyId,
            item.LeaseOwner!,
            timeProvider.GetUtcNow(),
            options.PollInterval,
            options.MaxBackoff,
            cancellationToken);

    private async Task TryRecordBackoffSafeAsync(
        PendingErasureWorkItem item,
        PartiesErasureWorkerOptions options,
        CancellationToken cancellationToken)
    {
        try
        {
            await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            LogBackoffWriteFailed(ex.GetType().Name);
        }
    }

    private async Task<ErasureVerificationReport?> TryGetReusableReportAsync(
        PendingErasureWorkItem item,
        ErasureCertificate certificate,
        CancellationToken cancellationToken)
    {
        ErasureVerificationReport? existing = await erasureRecordStore
            .GetVerificationReportAsync(item.TenantId, item.PartyId, cancellationToken)
            .ConfigureAwait(false);
        return existing is not null && ErasureVerificationService.HasCompleteEvidence(existing)
            && string.Equals(existing.TenantId, item.TenantId, StringComparison.Ordinal)
            && string.Equals(existing.PartyId, item.PartyId, StringComparison.Ordinal)
            && existing.Timestamp >= certificate.Timestamp
            ? existing
            : null;
    }

    private static bool IsValidVerifiedCertificate(
        ErasureCertificate? certificate,
        string tenantId,
        string partyId)
        => certificate is not null
            && string.Equals(certificate.TenantId, tenantId, StringComparison.Ordinal)
            && string.Equals(certificate.PartyId, partyId, StringComparison.Ordinal)
            && certificate.VerificationStatus == ErasureVerificationStatus.Verified
            && certificate.KeyVersionsDestroyed is not null
            && certificate.KeyVersionsDestroyed.All(static version => version > 0);

    private static string MapVerificationFailureOutcome(ErasureVerificationOverallStatus status)
        => status switch
        {
            ErasureVerificationOverallStatus.Partial => "partial",
            ErasureVerificationOverallStatus.Pending => "pending",
            _ => "failed",
        };

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Overdue pending party erasures detected: OverdueCount={OverdueCount}, OldestAgeSeconds={OldestAgeSeconds}, ThresholdSeconds={ThresholdSeconds}.")]
    private partial void LogOverduePendingErasures(int overdueCount, double oldestAgeSeconds, double thresholdSeconds);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Party erasure reconciler stage {Stage} failed with {ExceptionType}.")]
    private partial void LogStageException(string stage, string exceptionType);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Party erasure reconciler lost its lease before stage {Stage}; stopping without further side effects.")]
    private partial void LogLeaseLost(string stage);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Party erasure reconciler could not persist failure backoff due to {ExceptionType}.")]
    private partial void LogBackoffWriteFailed(string exceptionType);
}
