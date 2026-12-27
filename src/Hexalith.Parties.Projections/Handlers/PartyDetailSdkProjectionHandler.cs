using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.DomainService;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Erasure;
using Hexalith.Parties.Projections.Models;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Projections.Handlers;

/// <summary>
/// Persists the canonical aggregate-owned Party detail and processing-activity read models.
/// </summary>
public sealed partial class PartyDetailSdkProjectionHandler(
    IReadModelStore readModelStore,
    IReadModelBatchStore batchStore,
    IOptions<PartySdkReadModelOptions> options,
    ILoggerFactory? loggerFactory = null,
    IPendingErasureWorklistStore? worklistStore = null) :
    IAsyncDomainProjectionRebuildHandler,
    IDeclaresProjectionReadModelSlots
{
    private const string ProjectionRebuildRequiredReason = "projection-rebuild-required";
    private const string ErasureWorklistReconciliationReason = "erasure-worklist-reconciliation-required";
    private readonly ILogger? _processingFoldLogger = loggerFactory?.CreateLogger(
        "Hexalith.Parties.Projections.Handlers.PartyProcessingActivityFold");
    private readonly ILogger? _worklistLogger = loggerFactory?.CreateLogger<PartyDetailSdkProjectionHandler>();

    public static IReadOnlyList<ProjectionReadModelSlotDeclaration> ProjectionReadModelSlots { get; } =
    [
        new("party", PartyProjectionNames.Detail, PartySdkReadModelAddresses.DetailSlot,
            ProjectionReadModelSlotKind.AggregateOwned, declaresCanonicalWriter: true),
        new("party", PartyProjectionNames.Detail, PartySdkReadModelAddresses.ProcessingSlot,
            ProjectionReadModelSlotKind.AggregateOwned, declaresCanonicalWriter: true),
    ];

    public string Domain => "party";

    public string ProjectionType => PartyProjectionNames.Detail;

    public DomainProjectionRebuildSemantics RebuildSemantics => DomainProjectionRebuildSemantics.FullReplay;

    private async Task<DomainProjectionHandlerResult> ProjectInlineAsync(
        ProjectionRequest request,
        string dispatchId,
        CancellationToken cancellationToken)
    {
        Validate(request, dispatchId);
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Events.Length == 0)
        {
            return DomainProjectionHandlerResult.Completed();
        }

        string storeName = StoreName;
        var scope = new ReadModelBatchScope(storeName, request.TenantId, Domain, request.AggregateId, ProjectionType, dispatchId);
        scope.Validate();
        // Only empty initialization retains a manifest across deliveries. Normal committed
        // nonexpiring envelopes compact through owner-supported recovery without retaining
        // personal data outside the canonical erasure keys.
        ReadModelBatchScope initializationScope = scope with
        {
            ProjectionType = $"{ProjectionType}.initialization",
            BatchId = "empty-v1",
        };
        initializationScope = initializationScope with { BatchId = $"initialize-{initializationScope.ComputeScopeHash()}" };
        string key = PartySdkReadModelAddresses.Detail(request.TenantId, request.AggregateId);
        string processingKey = PartySdkReadModelAddresses.Processing(request.TenantId, request.AggregateId);
        if (!await RecoverInitializationAsync(initializationScope, scope, key, processingKey, cancellationToken).ConfigureAwait(false))
        {
            return DeliveryFailure("projection-recovery-incomplete");
        }

        Task<ReadModelEntry<PartyDetailSdkReadModel>> detailRead = readModelStore
            .GetAsync<PartyDetailSdkReadModel>(storeName, key, cancellationToken);
        Task<ReadModelEntry<PartyProcessingSdkReadModel>> processingRead = readModelStore
            .GetAsync<PartyProcessingSdkReadModel>(storeName, processingKey, cancellationToken);
        await Task.WhenAll(detailRead, processingRead).ConfigureAwait(false);
        ReadModelEntry<PartyDetailSdkReadModel> current = await detailRead.ConfigureAwait(false);
        ReadModelEntry<PartyProcessingSdkReadModel> currentProcessing = await processingRead.ConfigureAwait(false);
        // Detail and Processing are one coordinated aggregate-owned projection. If only one slot
        // survives, its checkpoint cannot prove the missing slot contains the prior history. A
        // live delivery must therefore stop and request a full replay instead of reconstructing
        // the missing row from only the newly delivered tail.
        if ((current.Value is null) != (currentProcessing.Value is null))
        {
            return DeliveryFailure(ProjectionRebuildRequiredReason);
        }

#if HEXALITH_EVENTSTORE_NONEXPIRING_RECOVERY
        if (currentProcessing.Value is null && request.Events.Length > PartyProcessingBucket.Capacity)
        {
            return await ProjectBucketsAsync(request, dispatchId, cancellationToken).ConfigureAwait(false);
        }
#endif

        string? deliveryFailure = null;
        if (current.Value is null && currentProcessing.Value is null)
        {
            deliveryFailure = PartySdkProjectionFold.GetDeliveryFailureReason(request.Events, long.MinValue);
        }
        if (deliveryFailure == PartySdkProjectionFold.UnresolvedOrUnsupportedEventReason)
        {
            var initialization = new ReadModelBatch(initializationScope,
            [
                ReadModelBatchOperation.Write(key, new PartyDetailSdkReadModel(), ReadModelBatchConcurrency.CreateOnly),
                ReadModelBatchOperation.Write(processingKey, new PartyProcessingSdkReadModel(), ReadModelBatchConcurrency.CreateOnly),
            ]) { RetainManifestForRecovery = true };
            ReadModelBatchResult initialized = await batchStore.ExecuteAsync(initialization, cancellationToken).ConfigureAwait(false);
            if (!initialized.IsSuccess)
            {
                return ReadModelBatchProjectionResultMapper.Map(initialized);
            }

            // A competing writer may have advanced or erased either slot during reconciliation.
            // Reload both before auditing; the initialization manifest never carries event data.
            detailRead = readModelStore.GetAsync<PartyDetailSdkReadModel>(storeName, key, cancellationToken);
            processingRead = readModelStore.GetAsync<PartyProcessingSdkReadModel>(storeName, processingKey, cancellationToken);
            await Task.WhenAll(detailRead, processingRead).ConfigureAwait(false);
            current = await detailRead.ConfigureAwait(false);
            currentProcessing = await processingRead.ConfigureAwait(false);
            if (current.Value is null || currentProcessing.Value is null)
            {
                return DeliveryFailure(ProjectionRebuildRequiredReason);
            }

            deliveryFailure = null;
        }

        if (currentProcessing.Value is { } storedProcessing)
        {
            try
            {
                ValidateProcessingSnapshot(storedProcessing, request);
            }
            catch (InvalidOperationException error) { return DeliveryFailure(error.Message); }
            if (RequiresBucketWriter(storedProcessing, request))
            {
#if HEXALITH_EVENTSTORE_NONEXPIRING_RECOVERY
                return await ProjectBucketsAsync(request, dispatchId, cancellationToken).ConfigureAwait(false);
#else
                return DeliveryFailure("processing-bucket-writer-requires-published-sdk-generation-support");
#endif
            }
        }
        deliveryFailure ??= PartySdkProjectionFold.GetDeliveryFailureReason(request.Events, Math.Min(
            current.Value?.LastSequenceNumber ?? long.MinValue, currentProcessing.Value?.LastSequenceNumber ?? long.MinValue));
        if (deliveryFailure is not null)
        {
            if (string.Equals(
                deliveryFailure,
                PartySdkProjectionFold.UnresolvedOrUnsupportedEventReason,
                StringComparison.Ordinal))
            {
                try
                {
                    deliveryFailure = await RecordUnresolvedProcessingAsync(request, storeName, key, processingKey, cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (InvalidOperationException)
                {
                    // A newly read snapshot failed validation. Redelivery re-reads both slots.
                }
            }

            return DeliveryFailure(deliveryFailure);
        }

        // Fold (Detail slot) stays silent by design — see its own XML doc for why the Processing
        // fold below is the sole logger carrier for this handler.
        PartyDetailSdkReadModel next = Fold(request, current.Value);
        PartyProcessingSdkReadModel nextProcessing = PartyProcessingActivityFold.Fold(request, currentProcessing.Value, _processingFoldLogger);
        if (current.Value is not null
            && next.LastSequenceNumber == current.Value.LastSequenceNumber
            && Equals(next.ErasureLifecycle, current.Value.ErasureLifecycle)
            && currentProcessing.Value is not null
            && nextProcessing.LastSequenceNumber == currentProcessing.Value.LastSequenceNumber)
        {
            bool reconciled = await ReconcileWorklistAsync(request, current.Value, cancellationToken).ConfigureAwait(false);
            return reconciled
                ? DomainProjectionHandlerResult.AlreadyCompleted()
                : DeliveryFailure(ErasureWorklistReconciliationReason);
        }

        ReadModelBatchConcurrency concurrency = current.ETag is { Length: > 0 } etag
            ? ReadModelBatchConcurrency.Match(etag)
            : ReadModelBatchConcurrency.CreateOnly;
        ReadModelBatchConcurrency processingConcurrency = currentProcessing.ETag is { Length: > 0 } processingEtag
            ? ReadModelBatchConcurrency.Match(processingEtag)
            : ReadModelBatchConcurrency.CreateOnly;
        var batch = new ReadModelBatch(
            scope,
            [
                ReadModelBatchOperation.Write(key, next, concurrency),
                ReadModelBatchOperation.Write(processingKey, nextProcessing, processingConcurrency),
            ]);

        ReadModelBatchResult result = await batchStore.ExecuteAsync(batch, cancellationToken).ConfigureAwait(false);
        DomainProjectionHandlerResult mapped = ReadModelBatchProjectionResultMapper.Map(result);
        if (mapped.Status is ProjectionDispatchStatus.Completed or ProjectionDispatchStatus.AlreadyCompleted)
        {
            bool reconciled = await ReconcileWorklistAsync(request, next, cancellationToken).ConfigureAwait(false);
            if (!reconciled)
            {
                return DeliveryFailure(ErasureWorklistReconciliationReason);
            }
        }

        return mapped;
    }

    public async Task<DomainProjectionRebuildPlan> PrepareRebuildAsync(
        ProjectionRequest request,
        string operationId,
        CancellationToken cancellationToken)
    {
        Validate(request, operationId);
        cancellationToken.ThrowIfCancellationRequested();
        string? deliveryFailure = PartySdkProjectionFold.GetDeliveryFailureReason(request.Events, long.MinValue);
        if (deliveryFailure is not null)
        {
            throw new InvalidOperationException(deliveryFailure);
        }

        // Fold (Detail slot) stays silent by design here too — same invariant as ProjectAsync.
        PartyDetailSdkReadModel candidate = Fold(request, current: null);
        PartyProcessingSdkReadModel processingCandidate = PartyProcessingActivityFold.Fold(request, current: null, _processingFoldLogger);
        string storeName = StoreName;
        string key = PartySdkReadModelAddresses.Detail(request.TenantId, request.AggregateId);
        string processingKey = PartySdkReadModelAddresses.Processing(request.TenantId, request.AggregateId);
        Task<ReadModelEntry<PartyDetailSdkReadModel>> detailRead = readModelStore
            .GetAsync<PartyDetailSdkReadModel>(storeName, key, cancellationToken);
        Task<ReadModelEntry<PartyProcessingSdkReadModel>> processingRead = readModelStore
            .GetAsync<PartyProcessingSdkReadModel>(storeName, processingKey, cancellationToken);
        await Task.WhenAll(detailRead, processingRead).ConfigureAwait(false);
        ReadModelEntry<PartyDetailSdkReadModel> current = await detailRead.ConfigureAwait(false);
        ReadModelEntry<PartyProcessingSdkReadModel> currentProcessing = await processingRead.ConfigureAwait(false);
        ReadModelBatchConcurrency concurrency = current?.ETag is { Length: > 0 } etag
            ? ReadModelBatchConcurrency.Match(etag)
            : ReadModelBatchConcurrency.CreateOnly;
        ReadModelBatchConcurrency processingConcurrency = currentProcessing?.ETag is { Length: > 0 } processingEtag
            ? ReadModelBatchConcurrency.Match(processingEtag)
            : ReadModelBatchConcurrency.CreateOnly;
        // Failed deliveries retain audit facts without advancing either checkpoint. A full
        // rebuild must cover those facts too, before any immutable generation is staged.
        long retainedAuditBoundary = long.MinValue;
        if (currentProcessing?.Value is { } retainedProcessing)
        {
            PartyProcessingBucketValidation.ValidateCoverage(retainedProcessing);
            retainedAuditBoundary = retainedProcessing.BucketGeneration is null
                ? retainedProcessing.Records.Select(record => record.SequenceNumber).DefaultIfEmpty(long.MinValue).Max()
                : retainedProcessing.LastRecordSequenceNumber ?? long.MinValue;
        }
        if (retainedAuditBoundary > processingCandidate.LastSequenceNumber
            || (current?.Value?.LastSequenceNumber ?? long.MinValue) > candidate.LastSequenceNumber
            || (currentProcessing?.Value?.LastSequenceNumber ?? long.MinValue) > processingCandidate.LastSequenceNumber
            || current?.Value?.ErasureSequenceNumber is not null && candidate.ErasureSequenceNumber is null
            || currentProcessing?.Value?.ErasureSequenceNumber is not null && processingCandidate.ErasureSequenceNumber is null)
        {
            throw new InvalidOperationException("processing-rebuild-would-replace-newer-authority");
        }
#if HEXALITH_EVENTSTORE_NONEXPIRING_RECOVERY
        if (processingCandidate.Records.Count > PartyProcessingBucket.Capacity)
        {
            string generation = Generation(operationId);
            ReadModelBatchOperation[] staged = BucketOperations(request, generation, processingCandidate.Records);
            PartyProcessingSdkReadModel metadata = ToBucketMetadata(processingCandidate, generation, processingCandidate.Records, processingCandidate.Records.Count);
            ValidateGeneration(request, metadata, processingCandidate.Records);
            return new DomainProjectionRebuildPlan(storeName,
                [ReadModelBatchOperation.Write(key, candidate, concurrency), ReadModelBatchOperation.Write(processingKey, metadata, processingConcurrency)])
            { StagedOperations = staged, DiscoverableRecovery = true,
                GenerationStagingMaxCanonicalManifestBytes = ReadModelBatchOptions.DefaultMaxCanonicalManifestBytes };
        }
#endif
        return new DomainProjectionRebuildPlan(
            storeName,
            [
                ReadModelBatchOperation.Write(key, candidate, concurrency),
                ReadModelBatchOperation.Write(
                    processingKey,
                    processingCandidate,
                    processingConcurrency),
            ])
        {
#if HEXALITH_EVENTSTORE_NONEXPIRING_RECOVERY
            DiscoverableRecovery = true,
#endif
        };
    }

    /// <summary>
    /// Folds new events into the Detail read model. Deliberately does not pass a logger to
    /// <see cref="PartySdkProjectionFold.DeserializeNew"/>: this handler's Processing-slot fold
    /// (<see cref="PartyProcessingActivityFold.Fold"/>) is the sole logger carrier for the whole
    /// Detail-slot handler, because every code path that calls this method
    /// (<see cref="ProjectAsync"/>, <see cref="PrepareRebuildAsync"/>) also calls
    /// <see cref="PartyProcessingActivityFold.Fold"/> over the exact same <c>request.Events</c> in
    /// the same call. That invariant depends on the Detail and Processing checkpoints staying in
    /// lockstep (both slots are aggregate-owned and advance from the same event stream); if a
    /// future change ever lets one slot's fold run without the other for the same delivery, this
    /// silence would start dropping diagnostics instead of merely avoiding a duplicate.
    /// </summary>
    internal static PartyDetailSdkReadModel Fold(ProjectionRequest request, PartyDetailSdkReadModel? current)
    {
        PartyDetail? detail = current?.Detail;
        PartyErasureStatusRecord? lifecycle = current?.ErasureLifecycle;
        DateTimeOffset? requestedAt = current?.ErasureRequestedAt;
        long? requestedSequence = current?.ErasureRequestedSequence;
        long lastSequence = current?.LastSequenceNumber ?? long.MinValue;
        long? erasureSequence = current?.ErasureSequenceNumber;
        DateTimeOffset? erasedAt = current?.ErasedAt;
        DateTimeOffset projectedAt = current?.ProjectedAt ?? DateTimeOffset.UnixEpoch;
        if (lifecycle is null && current is not null)
        {
            ProjectionEventDto[] prefix = [.. request.Events.Where(item => item.SequenceNumber <= lastSequence)];
            if (prefix.Length > 0 && prefix.Max(static item => item.SequenceNumber) == lastSequence
                && PartySdkProjectionFold.GetDeliveryFailureReason(prefix, long.MinValue) is null)
            {
                foreach ((ProjectionEventDto previous, IEventPayload? historical, _) in PartySdkProjectionFold.DeserializeNew(prefix, long.MinValue))
                {
                    ObserveRequest(previous, historical);
                    lifecycle = ApplyLifecycle(request, historical, lifecycle);
                }
            }
        }
        foreach ((ProjectionEventDto @event, IEventPayload? payload, bool advance) in
            PartySdkProjectionFold.DeserializeNew(request.Events, lastSequence))
        {
            ObserveRequest(@event, payload);
            lifecycle = ApplyLifecycle(request, payload, lifecycle);

            if (payload is PartyErased erased)
            {
                detail = PartyDetailProjectionHandler.ApplyErasure(request.AggregateId, detail) is { } redacted
                        ? redacted with
                        {
                            ErasedAt = erased.ErasedAt,
                            LastModifiedAt = erased.ErasedAt,
                        }
                        : null;
                erasureSequence = Math.Max(erasureSequence ?? long.MinValue, @event.SequenceNumber);
                erasedAt = erased.ErasedAt;
            }
            else if (payload is not null && erasureSequence is null)
            {
                PartyDetail? applied = PartyDetailProjectionHandler.Apply(request.AggregateId, payload, detail);
                if (applied is not null && !ReferenceEquals(applied, detail))
                {
                    applied = NormalizeEventTimestamps(applied, detail, @event.Timestamp.ToUniversalTime());
                }

                detail = applied ?? detail;
            }

            if (advance)
            {
                lastSequence = Math.Max(lastSequence, @event.SequenceNumber);
                projectedAt = PartySdkProjectionFold.ProjectedAt([@event], projectedAt);
            }
        }

        void ObserveRequest(ProjectionEventDto item, IEventPayload? payload)
        {
            if (payload is ErasePartyRequested requested)
            {
                requestedAt = requested.RequestedAt;
                requestedSequence = item.SequenceNumber;
            }
            else if (payload is PartyErasureCancelled or PartyErased)
            {
                requestedAt = null;
                requestedSequence = null;
            }
        }

        return new PartyDetailSdkReadModel
        {
            Detail = detail,
            ErasureRequestedAt = requestedAt,
            ErasureRequestedSequence = requestedSequence,
            ErasureLifecycle = lifecycle,
            LastSequenceNumber = lastSequence,
            ErasureSequenceNumber = erasureSequence,
            ErasedAt = erasedAt,
            ProjectedAt = projectedAt,
            ProjectionVersion = lastSequence == long.MinValue ? null : lastSequence.ToString(System.Globalization.CultureInfo.InvariantCulture),
        };
    }

    /// <summary>Derives lifecycle authority from a committed event, independently of cleanup fences.</summary>
    private static PartyErasureStatusRecord? ApplyLifecycle(
        ProjectionRequest request,
        IEventPayload? payload,
        PartyErasureStatusRecord? current)
    {
        if (current?.Status == ErasureStatus.Erased.ToString())
        {
            return current;
        }

        (ErasureStatus Status, DateTimeOffset At)? transition = payload switch
        {
            ErasePartyRequested requested => (ErasureStatus.ErasurePending, requested.RequestedAt),
            PartyErasureCancelled cancelled => (ErasureStatus.Active, cancelled.CancelledAt),
            PartyErasureStarted started => (ErasureStatus.ErasureInProgress, started.StartedAt),
            PartyEncryptionKeyDeleted deleted => (ErasureStatus.KeyDestroyed, deleted.DeletedAt),
            ErasureVerified verified => (ErasureStatus.Verified, verified.VerifiedAt),
            PartyErased erased => (ErasureStatus.Erased, erased.ErasedAt),
            _ => null,
        };
        return transition is { } committed ? new PartyErasureStatusRecord
        {
            PartyId = request.AggregateId,
            TenantId = request.TenantId,
            Status = committed.Status.ToString(),
            UpdatedAt = committed.At,
            ErasedAt = committed.Status == ErasureStatus.Erased ? committed.At : null,
        } : current;
    }

    private string StoreName => options.Value.GetStoreName();

    private async Task<bool> ReconcileWorklistAsync(
        ProjectionRequest request,
        PartyDetailSdkReadModel? model,
        CancellationToken cancellationToken)
    {
        if (worklistStore is null || model?.ErasureLifecycle is null)
        {
            return true;
        }

        if (!ContainsErasureLifecycleEvent(request.Events))
        {
            return true;
        }

        if (!Enum.TryParse(model.ErasureLifecycle.Status, ignoreCase: false, out ErasureStatus lifecycleStatus))
        {
            return true;
        }

        // A redelivery can precede the current checkpoint. Never combine request A's
        // delivery with request B's committed status, even on an AlreadyCompleted path.
        long effectiveSequence = model.LastSequenceNumber;
        DateTimeOffset? requestedAt = model.ErasureRequestedAt;
        long? requestedSequenceNumber = model.ErasureRequestedSequence;

        var reconciliation = new PendingErasureReconciliation(
            request.TenantId,
            request.AggregateId,
            lifecycleStatus,
            effectiveSequence,
            model.ErasureLifecycle.UpdatedAt,
            requestedAt ?? (lifecycleStatus == ErasureStatus.ErasurePending ? model.ErasureLifecycle.UpdatedAt : null),
            requestedSequenceNumber ?? (lifecycleStatus == ErasureStatus.ErasurePending ? effectiveSequence : null));

        try
        {
            await worklistStore.ReconcileAsync(reconciliation, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            if (_worklistLogger is not null)
            {
                LogWorklistReconciliationFailed(_worklistLogger, exception.GetType().Name);
            }

            return false;
        }
    }

    [LoggerMessage(
        EventId = 4809,
        Level = LogLevel.Warning,
        Message = "Pending-erasure worklist reconciliation failed with {ExceptionType}; delivery will be retried.")]
    private static partial void LogWorklistReconciliationFailed(ILogger logger, string exceptionType);

    private static bool ContainsErasureLifecycleEvent(ProjectionEventDto[] events)
    {
        for (int index = 0; index < events.Length; index++)
        {
            string shortName = ExtractShortEventTypeName(events[index].EventTypeName);
            if (shortName is nameof(ErasePartyRequested)
                or nameof(PartyErasureCancelled)
                or nameof(PartyErasureStarted)
                or nameof(PartyEncryptionKeyDeleted)
                or nameof(ErasureVerified)
                or nameof(PartyErased))
            {
                return true;
            }
        }

        return false;
    }

    private static string ExtractShortEventTypeName(string? eventTypeName)
    {
        if (string.IsNullOrWhiteSpace(eventTypeName))
        {
            return string.Empty;
        }

        string trimmed = eventTypeName.Split(',', 2)[0].Trim();
        int lastDot = trimmed.LastIndexOf('.');
        return lastDot >= 0 ? trimmed[(lastDot + 1)..] : trimmed;
    }

    private static void ValidateProcessingSnapshot(PartyProcessingSdkReadModel model, ProjectionRequest request)
    {
        PartyProcessingBucketValidation.ValidateCoverage(model);
        if (model.BucketGeneration is null && model.Records.Any(record => record.TenantId != request.TenantId || record.PartyId != request.AggregateId))
            throw new InvalidOperationException("processing-bucket-invalid");
    }

    private static bool RequiresBucketWriter(PartyProcessingSdkReadModel model, ProjectionRequest request)
#if HEXALITH_EVENTSTORE_NONEXPIRING_RECOVERY
        => model.BucketGeneration is not null || model.Records.Count + request.Events.Length > PartyProcessingBucket.Capacity;
#else
        => model.BucketGeneration is not null;
#endif

    private async Task<string> RecordUnresolvedProcessingAsync(
        ProjectionRequest request,
        string storeName,
        string detailKey,
        string processingKey,
        CancellationToken cancellationToken)
    {
        const string unresolved = PartySdkProjectionFold.UnresolvedOrUnsupportedEventReason;
        for (int attempt = 0; attempt < ReadModelWritePolicy.DefaultMaxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var processing = await readModelStore.GetAsync<PartyProcessingSdkReadModel>(storeName, processingKey, cancellationToken).ConfigureAwait(false);
            var detail = await readModelStore.GetAsync<PartyDetailSdkReadModel>(storeName, detailKey, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (processing.Value is not { } current || detail.Value is null || string.IsNullOrEmpty(processing.ETag))
                return ProjectionRebuildRequiredReason;
            ValidateProcessingSnapshot(current, request);
            if (RequiresBucketWriter(current, request)
                || PartySdkProjectionFold.GetDeliveryFailureReason(request.Events, current.LastSequenceNumber) != unresolved)
                return unresolved;

            // Audit only the processing slot. A conflict invalidates the observed pair, so the
            // next attempt must confirm that the companion detail row still exists as well.
            var next = PartyProcessingActivityFold.Fold(request, current, attempt == 0 ? _processingFoldLogger : null);
            cancellationToken.ThrowIfCancellationRequested();
            if (await readModelStore.TrySaveAsync(storeName, processingKey, next, processing.ETag, cancellationToken).ConfigureAwait(false))
                break;
        }
        return unresolved;
    }

    private async Task<bool> RecoverInitializationAsync(
        ReadModelBatchScope initializationScope,
        ReadModelBatchScope deliveryScope,
        string detailKey,
        string processingKey,
        CancellationToken cancellationToken)
    {
#if HEXALITH_EVENTSTORE_NONEXPIRING_RECOVERY
        if (batchStore is IReadModelRecoveryScopeStore scopedRecovery
            && !(await scopedRecovery.SettleRecoveryScopeAsync(deliveryScope, cancellationToken).ConfigureAwait(false)).IsResolved)
            return false;
#endif
        if (batchStore is not IReadModelPendingBatchRecoveryStore recoveryStore)
        {
            return true;
        }

        bool resolved = true;
        foreach (string key in new[] { detailKey, processingKey })
        {
            ReadModelPendingBatchRecoveryResult recovery = await recoveryStore
                .RecoverPendingAsync(initializationScope, key, cancellationToken).ConfigureAwait(false);
            if (!recovery.IsResolved
                && recovery.Reason is "recovery-scope-mismatch" or "invalid-recovery-evidence" or "recovery-manifest-unavailable")
            {
                // Terminal anchors validate the projection namespace before returning a scope
                // mismatch. Recover the normal delivery namespace before reading checkpoints.
#if HEXALITH_EVENTSTORE_NONEXPIRING_RECOVERY
                // Parties detail and processing writers have never used TTL/deadline retention.
                recovery = await recoveryStore.RecoverNonExpiringPendingAsync(deliveryScope, key, cancellationToken).ConfigureAwait(false);
#else
                recovery = await recoveryStore.RecoverPendingAsync(deliveryScope, key, cancellationToken).ConfigureAwait(false);
#endif
                resolved &= recovery.IsResolved || recovery.Reason == "recovery-manifest-unavailable";
            }
            else
            {
                resolved &= recovery.IsResolved;
            }
        }

        return resolved;
    }

    private static DomainProjectionHandlerResult DeliveryFailure(string reason)
        => DomainProjectionHandlerResult.Retryable(reason);

    private static PartyDetail NormalizeEventTimestamps(
        PartyDetail applied,
        PartyDetail? previous,
        DateTimeOffset eventTimestamp)
    {
        IReadOnlyList<NameHistoryEntry> nameHistory = applied.NameHistory;
        int existingHistoryCount = previous?.NameHistory.Count ?? 0;
        if (nameHistory.Count > existingHistoryCount)
        {
            NameHistoryEntry[] normalized = nameHistory.ToArray();
            for (int index = existingHistoryCount; index < normalized.Length; index++)
            {
                normalized[index] = normalized[index] with { ChangedAt = eventTimestamp };
            }

            nameHistory = normalized;
        }

        return applied with
        {
            NameHistory = nameHistory,
            CreatedAt = previous?.CreatedAt ?? eventTimestamp,
            LastModifiedAt = eventTimestamp,
        };
    }

    private static void Validate(ProjectionRequest request, string operationId)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(operationId);
        if (!string.Equals(request.Domain, "party", StringComparison.Ordinal))
        {
            throw new ArgumentException("Projection request domain is not supported.", nameof(request));
        }

        _ = PartySdkReadModelAddresses.Detail(request.TenantId, request.AggregateId);
    }
}
