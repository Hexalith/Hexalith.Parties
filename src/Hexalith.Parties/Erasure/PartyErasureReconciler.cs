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
    ILogger<PartyErasureReconciler> logger)
{
    private readonly string _leaseOwner = $"parties-erasure-worker-{UniqueIdHelper.GenerateSortableUniqueStringId()}";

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
        List<PendingErasureWorkItem> allItems = await CollectAllWorkItemsAsync(cancellationToken)
            .ConfigureAwait(false);
        UpdateMonitoringSnapshot(allItems, options, emitOverdueWarning: true);

        // Disabling the worker stops processing only; overdue monitoring above keeps running.
        if (!options.Enabled || allItems.Count == 0)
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
            if (item.Status == ErasureStatus.ErasurePending && now < item.RequestedAt + options.GracePeriod)
            {
                continue;
            }

            if (item.NextAttemptAt is { } nextAttempt && now < nextAttempt)
            {
                continue;
            }

            PendingErasureWorkItem? leased = await worklistStore
                .TryAcquireLeaseAsync(item.TenantId, item.PartyId, _leaseOwner, now, options.LeaseDuration, cancellationToken)
                .ConfigureAwait(false);
            if (leased is null)
            {
                continue;
            }

            processedAny = true;
            await ProcessLeasedItemAsync(leased, options, cancellationToken).ConfigureAwait(false);
        }

        if (processedAny)
        {
            List<PendingErasureWorkItem> remaining = await CollectAllWorkItemsAsync(cancellationToken)
                .ConfigureAwait(false);
            UpdateMonitoringSnapshot(remaining, options, emitOverdueWarning: false);
        }
    }

    private async Task<List<PendingErasureWorkItem>> CollectAllWorkItemsAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<string> tenants = await worklistStore
            .GetActiveTenantsAsync(cancellationToken)
            .ConfigureAwait(false);

        List<PendingErasureWorkItem> allItems = [];
        for (int index = 0; index < tenants.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            IReadOnlyList<PendingErasureWorkItem> tenantItems = await worklistStore
                .GetTenantWorkItemsAsync(tenants[index], cancellationToken)
                .ConfigureAwait(false);
            allItems.AddRange(tenantItems);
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

        // Credential state only matters while the worker processes items. A prior submission failure is
        // carried only while processable items remain, so restored credentials clear Degraded on their own.
        bool credentialsUnavailable = options.Enabled
            && (!commandSubmitter.AreCredentialsConfigured
                || (observability.Snapshot.CredentialsUnavailable && CountProcessable(items, options, now) > 0));
        observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(
            items.Count,
            overdueCount,
            oldestAgeSeconds,
            credentialsUnavailable));

        if (emitOverdueWarning && overdueCount > 0)
        {
            LogOverduePendingErasures(
                overdueCount,
                Math.Round(oldestAgeSeconds, 1),
                options.OverduePendingThreshold.TotalSeconds);
        }
    }

    private static int CountProcessable(
        IReadOnlyList<PendingErasureWorkItem> items,
        PartiesErasureWorkerOptions options,
        DateTimeOffset now)
    {
        int count = 0;
        for (int index = 0; index < items.Count; index++)
        {
            PendingErasureWorkItem item = items[index];
            // Items still inside their grace window cannot need credentials yet; backed-off items are retried.
            bool inGrace = item.Status == ErasureStatus.ErasurePending && now < item.RequestedAt + options.GracePeriod;
            if (!inGrace)
            {
                count++;
            }
        }

        return count;
    }

    private async Task<bool> TryRenewLeaseAsync(
        PendingErasureWorkItem item,
        PartiesErasureWorkerOptions options,
        string stage,
        CancellationToken cancellationToken)
    {
        bool renewed = await worklistStore
            .TryRenewLeaseAsync(
                item.TenantId,
                item.PartyId,
                _leaseOwner,
                timeProvider.GetUtcNow(),
                options.LeaseDuration,
                cancellationToken)
            .ConfigureAwait(false);
        if (!renewed)
        {
            observability.RecordFailed(stage, "lease_lost");
            LogLeaseLost(stage);
        }

        return renewed;
    }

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

            // Stage 1: Two-phase aggregate cancellation fence (ErasurePending -> ErasureInProgress).
            if (currentStatus == ErasureStatus.ErasurePending)
            {
                currentStage = "begin";
                DateTimeOffset now = timeProvider.GetUtcNow();
                if (now < item.RequestedAt + options.GracePeriod)
                {
                    await worklistStore
                        .ReleaseLeaseAsync(item.TenantId, item.PartyId, _leaseOwner, cancellationToken)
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
                    observability.SetCredentialsUnavailable(false);
                    observability.RecordCompleted(currentStage, "rejected");
                    await TryConvergeRejectedOrCompletedAsync(item, options, cancellationToken)
                        .ConfigureAwait(false);
                    return;
                }

                if (beginResult.Outcome != PartyErasureCommandOutcome.Completed)
                {
                    HandleCommandFailure(currentStage, beginResult);
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                observability.SetCredentialsUnavailable(false);
                observability.RecordCompleted(currentStage, "completed");
                currentStatus = ErasureStatus.ErasureInProgress;
            }

            // Stage 2: KMS key destruction, durable certificate persistence, and MarkPartyEncryptionKeyDeleted.
            if (currentStatus == ErasureStatus.ErasureInProgress)
            {
                currentStage = "key_destruction";
                ErasureCertificate? existingCertificate = await erasureRecordStore
                    .GetCertificateAsync(item.TenantId, item.PartyId, cancellationToken)
                    .ConfigureAwait(false);

                if (IsValidVerifiedCertificate(existingCertificate, item.TenantId, item.PartyId))
                {
                    verifiedCertificate = existingCertificate;
                }
                else
                {
                    if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                    {
                        return;
                    }

                    observability.RecordAttempt(currentStage);
                    ErasureCertificate? freshCertificate = await erasureOrchestrator
                        .ExecuteKeyDestructionAsync(item.TenantId, item.PartyId, cancellationToken)
                        .ConfigureAwait(false);
                    if (!IsValidVerifiedCertificate(freshCertificate, item.TenantId, item.PartyId))
                    {
                        observability.RecordFailed(currentStage, "destruction_failed");
                        await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                        return;
                    }

                    // Certificate write fence: never overwrite verified evidence persisted by another attempt.
                    ErasureCertificate? persistedCertificate = await erasureRecordStore
                        .GetCertificateAsync(item.TenantId, item.PartyId, cancellationToken)
                        .ConfigureAwait(false);
                    if (IsValidVerifiedCertificate(persistedCertificate, item.TenantId, item.PartyId))
                    {
                        verifiedCertificate = persistedCertificate;
                    }
                    else
                    {
                        await erasureRecordStore
                            .SaveCertificateAsync(freshCertificate!, cancellationToken)
                            .ConfigureAwait(false);
                        verifiedCertificate = freshCertificate;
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
                    HandleCommandFailure(currentStage, deletedResult);
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                observability.SetCredentialsUnavailable(false);
                observability.RecordCompleted(currentStage, "completed");
                currentStatus = ErasureStatus.KeyDestroyed;
            }

            // Stage 3: Store cleanup, durable verification report, MarkErasureVerified, and CompletePartyErasure.
            if (currentStatus is ErasureStatus.KeyDestroyed
                or ErasureStatus.VerificationInProgress
                or ErasureStatus.Verified)
            {
                currentStage = "verification";
                verifiedCertificate ??= await erasureRecordStore
                    .GetCertificateAsync(item.TenantId, item.PartyId, cancellationToken)
                    .ConfigureAwait(false);
                if (!IsValidVerifiedCertificate(verifiedCertificate, item.TenantId, item.PartyId))
                {
                    observability.RecordFailed(currentStage, "certificate_unavailable");
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                DateTimeOffset erasedAt;
                if (currentStatus != ErasureStatus.Verified)
                {
                    // Recovery: reuse a completed report persisted by an earlier pass (e.g. CompletePartyErasure
                    // committed but PartyErased not yet projected) instead of re-running cleanup.
                    ErasureVerificationReport? report = await TryGetReusableReportAsync(item, verifiedCertificate!, cancellationToken)
                        .ConfigureAwait(false);
                    if (report is null)
                    {
                        if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                        {
                            return;
                        }

                        observability.RecordAttempt(currentStage);
                        report = await erasureOrchestrator
                            .ExecuteVerificationAsync(item.TenantId, item.PartyId, verifiedCertificate!, cancellationToken)
                            .ConfigureAwait(false);
                        await erasureRecordStore
                            .SaveVerificationReportAsync(report, cancellationToken)
                            .ConfigureAwait(false);

                        if (report.OverallStatus != ErasureVerificationOverallStatus.Complete)
                        {
                            observability.RecordFailed(currentStage, MapVerificationFailureOutcome(report.OverallStatus));
                            await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                            return;
                        }

                        observability.RecordCompleted(currentStage, "completed");
                    }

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
                        HandleCommandFailure(currentStage, verifiedResult);
                        await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                        return;
                    }

                    observability.SetCredentialsUnavailable(false);
                    observability.RecordCompleted(currentStage, "completed");
                    erasedAt = report.Timestamp;
                }
                else
                {
                    ErasureVerificationReport? existingReport = await erasureRecordStore
                        .GetVerificationReportAsync(item.TenantId, item.PartyId, cancellationToken)
                        .ConfigureAwait(false);
                    if (existingReport is { OverallStatus: ErasureVerificationOverallStatus.Complete }
                        && string.Equals(existingReport.TenantId, item.TenantId, StringComparison.Ordinal)
                        && string.Equals(existingReport.PartyId, item.PartyId, StringComparison.Ordinal))
                    {
                        erasedAt = existingReport.Timestamp;
                    }
                    else
                    {
                        if (!await TryRenewLeaseAsync(item, options, currentStage, cancellationToken).ConfigureAwait(false))
                        {
                            return;
                        }

                        observability.RecordAttempt(currentStage);
                        ErasureVerificationReport report = await erasureOrchestrator
                            .ExecuteVerificationAsync(item.TenantId, item.PartyId, verifiedCertificate!, cancellationToken)
                            .ConfigureAwait(false);
                        await erasureRecordStore
                            .SaveVerificationReportAsync(report, cancellationToken)
                            .ConfigureAwait(false);
                        if (report.OverallStatus != ErasureVerificationOverallStatus.Complete)
                        {
                            observability.RecordFailed(currentStage, MapVerificationFailureOutcome(report.OverallStatus));
                            await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                            return;
                        }

                        observability.RecordCompleted(currentStage, "completed");
                        erasedAt = report.Timestamp;
                    }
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
                    ErasedAt = erasedAt,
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
                    HandleCommandFailure(currentStage, completeResult);
                    await RecordBackoffAsync(item, options, cancellationToken).ConfigureAwait(false);
                    return;
                }

                observability.SetCredentialsUnavailable(false);
                observability.RecordCompleted(currentStage, "completed");
                await ReleaseAndPruneIfProjectedTerminalAsync(item, cancellationToken).ConfigureAwait(false);
                return;
            }

            await worklistStore
                .ReleaseLeaseAsync(item.TenantId, item.PartyId, _leaseOwner, cancellationToken)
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

    private void HandleCommandFailure(string stage, PartyErasureCommandSubmissionResult result)
    {
        if (result.CredentialsUnavailable)
        {
            observability.SetCredentialsUnavailable(true);
            observability.RecordFailed(stage, "credentials_unavailable");
            return;
        }

        observability.SetCredentialsUnavailable(false);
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
            .ReleaseLeaseAsync(item.TenantId, item.PartyId, _leaseOwner, cancellationToken)
            .ConfigureAwait(false);
    }

    private Task RecordBackoffAsync(
        PendingErasureWorkItem item,
        PartiesErasureWorkerOptions options,
        CancellationToken cancellationToken)
        => worklistStore.RecordFailureBackoffAsync(
            item.TenantId,
            item.PartyId,
            _leaseOwner,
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
        return existing is { OverallStatus: ErasureVerificationOverallStatus.Complete }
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
