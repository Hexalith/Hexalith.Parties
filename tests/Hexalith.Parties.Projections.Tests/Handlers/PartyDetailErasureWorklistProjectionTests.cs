using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.DomainService;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Erasure;
using Hexalith.Parties.Projections.Handlers;
using Hexalith.Parties.Projections.Models;

using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Projections.Tests.Handlers;

public sealed class PartyDetailErasureWorklistProjectionTests
{
    private const string StoreName = "statestore";
    private static readonly IOptions<PartySdkReadModelOptions> s_options =
        Options.Create(new PartySdkReadModelOptions { ReadModelStateStoreName = StoreName });

    [Theory]
    [InlineData(2)]
    [InlineData(64)]
    public async Task OldDeliveryAfterFailedReplacementUsesCommittedRequestIdentity(int firstSequence)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var (store, batches, _) = CreateStore();
        var worklist = new PendingErasureWorklistStore(store, s_options);
        var handler = new PartyDetailSdkProjectionHandler(store, batches, s_options, worklistStore: worklist);
        DateTimeOffset now = DateTimeOffset.UnixEpoch;
        var first = new ErasePartyRequested { PartyId = "party-1", TenantId = "tenant-a", RequestedAt = now, RequestedBy = "operator" };
        List<ProjectionEventDto> events = [Event(new PartyCreated { Type = PartyType.Person }, 1, now)];
        for (int seq = 2; seq < firstSequence; seq++)
        {
            events.Add(Event(seq % 2 == 0 ? (IEventPayload)new PartyDeactivated() : new PartyReactivated(), seq, now));
        }

        events.Add(Event(first, firstSequence, now));
        ProjectionRequest old = Request([.. events]);
        (await handler.ProjectAsync(old, "old", token)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        var failure = Substitute.For<IPendingErasureWorklistStore>();
        failure.ReconcileAsync(Arg.Any<PendingErasureReconciliation>(), token).Returns(Task.FromException(new IOException()));
        var faulted = new PartyDetailSdkProjectionHandler(store, batches, s_options, worklistStore: failure);
        DateTimeOffset later = now.AddHours(1);
        ProjectionRequest replacement = Request([
            Event(new PartyErasureCancelled { PartyId = first.PartyId, TenantId = first.TenantId,
                CancelledAt = now, CancelledBy = "operator" }, firstSequence + 1, now),
            Event(first with { RequestedAt = later }, firstSequence + 2, later),
        ]);
        (await faulted.ProjectAsync(replacement, "fault", token)).Status.ShouldBe(ProjectionDispatchStatus.Retryable);
        (await handler.ProjectAsync(old, "stale", token)).Status.ShouldBe(ProjectionDispatchStatus.AlreadyCompleted);
        PendingErasureWorkItem repaired = (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        repaired.RequestedAt.ShouldBe(later);
        repaired.RequestedSequenceNumber.ShouldBe(firstSequence + 2);
    }

    [Fact]
    public async Task LiveDelivery_ReconcilesWorklistFoldsErasureStartedAndLeavesSlotsAndRebuildIntactAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var (store, batchStore, state) = CreateStore();
        var worklist = new PendingErasureWorklistStore(store, s_options);
        var handler = new PartyDetailSdkProjectionHandler(store, batchStore, s_options, worklistStore: worklist);

        PartyDetailSdkProjectionHandler.ProjectionReadModelSlots.Select(static s => s.Slot)
            .ShouldBe([PartySdkReadModelAddresses.DetailSlot, PartySdkReadModelAddresses.ProcessingSlot]);

        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        ProjectionRequest createdAndRequested = Request(
        [
            Event(new PartyCreated
            {
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" },
            }, 1, t0),
            Event(new ErasePartyRequested
            {
                PartyId = "party-1",
                TenantId = "tenant-a",
                RequestedAt = t0.AddSeconds(1),
                RequestedBy = "operator",
            }, 2, t0.AddSeconds(1)),
        ]);

        (await handler.ProjectAsync(createdAndRequested, "d-1", token)).Status.ShouldBe(ProjectionDispatchStatus.Completed);

        PendingErasureWorkItem pendingItem = (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        pendingItem.Status.ShouldBe(ErasureStatus.ErasurePending);
        pendingItem.RequestedAt.ShouldBe(t0.AddSeconds(1));
        pendingItem.RequestedSequenceNumber.ShouldBe(2);
        (await worklist.GetActiveTenantsAsync(token)).ShouldBe(["tenant-a"]);

        // PartyErasureStarted advances lifecycle to ErasureInProgress and folds under "Erasure" in Art.30 processing activity.
        ProjectionRequest started = Request(
        [
            Event(new PartyErasureStarted
            {
                PartyId = "party-1",
                TenantId = "tenant-a",
                StartedAt = t0.AddSeconds(2),
            }, 3, t0.AddSeconds(2)),
        ]);
        (await handler.ProjectAsync(started, "d-2", token)).Status.ShouldBe(ProjectionDispatchStatus.Completed);

        PartyDetailSdkReadModel detail = Deserialize<PartyDetailSdkReadModel>(state, PartySdkReadModelAddresses.Detail("tenant-a", "party-1"));
        detail.ErasureLifecycle.ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.ErasureInProgress));
        detail.ErasureLifecycle.UpdatedAt.ShouldBe(t0.AddSeconds(2));

        PartyProcessingSdkReadModel processing = Deserialize<PartyProcessingSdkReadModel>(state, PartySdkReadModelAddresses.Processing("tenant-a", "party-1"));
        processing.Records.Single(record => record.SequenceNumber == 3).OperationCategory.ShouldBe("Erasure");
        processing.Records.Single(record => record.SequenceNumber == 3).EventType.ShouldBe(nameof(PartyErasureStarted));

        PendingErasureWorkItem inProgressItem = (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        inProgressItem.Status.ShouldBe(ErasureStatus.ErasureInProgress);
        inProgressItem.RequestedAt.ShouldBe(t0.AddSeconds(1));
        inProgressItem.RequestedSequenceNumber.ShouldBe(2);
        inProgressItem.LastSequenceNumber.ShouldBe(3);

        // Complete terminal erasure -> removes worklist item and prunes tenant pointer.
        ProjectionRequest terminal = Request(
        [
            Event(new PartyEncryptionKeyDeleted { PartyId = "party-1", TenantId = "tenant-a", DeletedAt = t0.AddSeconds(3) }, 4, t0.AddSeconds(3)),
            Event(new ErasureVerified { PartyId = "party-1", TenantId = "tenant-a", VerifiedAt = t0.AddSeconds(4), VerificationReportId = "rep-1" }, 5, t0.AddSeconds(4)),
            Event(new PartyErased { PartyId = "party-1", TenantId = "tenant-a", ErasedAt = t0.AddSeconds(5) }, 6, t0.AddSeconds(5)),
        ]);
        (await handler.ProjectAsync(terminal, "d-3", token)).Status.ShouldBe(ProjectionDispatchStatus.Completed);

        (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
        (await worklist.GetActiveTenantsAsync(token)).ShouldBeEmpty();

        // Stale duplicate redelivery of ErasePartyRequested after PartyErased must NEVER resurrect worklist entry.
        (await handler.ProjectAsync(createdAndRequested, "d-stale", token)).Status.ShouldBe(ProjectionDispatchStatus.AlreadyCompleted);
        (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
        (await worklist.GetActiveTenantsAsync(token)).ShouldBeEmpty();

        // PrepareRebuildAsync must perform zero worklist writes.
        IPendingErasureWorklistStore spyWorklist = Substitute.For<IPendingErasureWorklistStore>();
        var rebuildHandler = new PartyDetailSdkProjectionHandler(store, batchStore, s_options, worklistStore: spyWorklist);
        ProjectionRequest fullHistory = Request([.. createdAndRequested.Events, .. started.Events, .. terminal.Events]);
        DomainProjectionRebuildPlan plan = await rebuildHandler.PrepareRebuildAsync(fullHistory, "rebuild-1", token);
        plan.Operations.Count.ShouldBe(2);
        await spyWorklist.DidNotReceiveWithAnyArgs().ReconcileAsync(default!, default);
    }

    [Fact]
    public async Task TransientWorklistWriteFailure_ReturnsRetryableAndRedeliveryConvergesOnAlreadyCompletedAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var (store, batchStore, _) = CreateStore();
        var backingWorklist = new PendingErasureWorklistStore(store, s_options);
        IPendingErasureWorklistStore flakyWorklist = Substitute.For<IPendingErasureWorklistStore>();
        int calls = 0;
        flakyWorklist.ReconcileAsync(Arg.Any<PendingErasureReconciliation>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (Interlocked.Increment(ref calls) == 1)
                {
                    return Task.FromException(new IOException("transient worklist store outage"));
                }

                return backingWorklist.ReconcileAsync(call.Arg<PendingErasureReconciliation>(), call.Arg<CancellationToken>());
            });

        var handler = new PartyDetailSdkProjectionHandler(store, batchStore, s_options, worklistStore: flakyWorklist);
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        ProjectionRequest delivery = Request(
        [
            Event(new PartyCreated { Type = PartyType.Person, PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" } }, 1, t0),
            Event(new ErasePartyRequested { PartyId = "party-1", TenantId = "tenant-a", RequestedAt = t0.AddSeconds(1), RequestedBy = "operator" }, 2, t0.AddSeconds(1)),
        ]);

        DomainProjectionHandlerResult first = await handler.ProjectAsync(delivery, "fail-worklist", token);
        first.Status.ShouldBe(ProjectionDispatchStatus.Retryable);
        first.ReasonCode.ShouldBe("erasure-worklist-reconciliation-required");
        (await backingWorklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();

        DomainProjectionHandlerResult retry = await handler.ProjectAsync(delivery, "retry-worklist", token);
        retry.Status.ShouldBe(ProjectionDispatchStatus.AlreadyCompleted);
        (await backingWorklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem()
            .Status.ShouldBe(ErasureStatus.ErasurePending);
    }

    [Fact]
    public async Task BucketedDelivery_ReconcilesWorklistOnLiveAndRedeliveryAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var (store, batchStore, _) = CreateStore();
        var worklist = new PendingErasureWorklistStore(store, s_options);
        var handler = new PartyDetailSdkProjectionHandler(store, batchStore, s_options, worklistStore: worklist);

        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        List<ProjectionEventDto> events =
        [
            Event(new PartyCreated { Type = PartyType.Person, PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" } }, 1, t0),
        ];
        for (int seq = 2; seq <= 70; seq++)
        {
            events.Add(Event(seq % 2 == 0 ? (IEventPayload)new PartyDeactivated() : new PartyReactivated(), seq, t0.AddSeconds(seq)));
        }

        events.Add(Event(new ErasePartyRequested
        {
            PartyId = "party-1",
            TenantId = "tenant-a",
            RequestedAt = t0.AddSeconds(71),
            RequestedBy = "operator",
        }, 71, t0.AddSeconds(71)));

        ProjectionRequest bucketedRequest = Request([.. events]);
        (await handler.ProjectAsync(bucketedRequest, "bucket-live", token)).Status.ShouldBe(ProjectionDispatchStatus.Completed);

        PendingErasureWorkItem item = (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        item.Status.ShouldBe(ErasureStatus.ErasurePending);
        item.LastSequenceNumber.ShouldBe(71);

        // Subsequent single-event delivery over already-bucketed processing model
        ProjectionRequest started = Request([Event(new PartyErasureStarted
        {
            PartyId = "party-1",
            TenantId = "tenant-a",
            StartedAt = t0.AddSeconds(72),
        }, 72, t0.AddSeconds(72))]);

        (await handler.ProjectAsync(started, "bucket-start", token)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem()
            .Status.ShouldBe(ErasureStatus.ErasureInProgress);

        // Redelivery of started hits bucketed AlreadyCompleted path and stays converged
        (await handler.ProjectAsync(started, "bucket-start-retry", token)).Status.ShouldBe(ProjectionDispatchStatus.AlreadyCompleted);
        (await worklist.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem()
            .Status.ShouldBe(ErasureStatus.ErasureInProgress);
    }

    private static ProjectionRequest Request(ProjectionEventDto[] events)
        => new("tenant-a", "party", "party-1", events);

    private static ProjectionEventDto Event(IEventPayload payload, long sequenceNumber, DateTimeOffset timestamp)
        => new(
            payload.GetType().FullName!,
            JsonSerializer.SerializeToUtf8Bytes(payload, payload.GetType(), PartiesJsonOptions.Default),
            "json",
            sequenceNumber,
            timestamp,
            $"corr-{sequenceNumber}");

    private static T Deserialize<T>(Dictionary<string, byte[]> state, string key) where T : class
        => JsonSerializer.Deserialize<T>(state[key], PartiesJsonOptions.Default)!;

    private static (IReadModelStore Store, IReadModelBatchStore BatchStore, Dictionary<string, byte[]> State) CreateStore()
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        IReadModelBatchStore batchStore = Substitute.For<IReadModelBatchStore>();
        Dictionary<string, byte[]> state = new(StringComparer.Ordinal);
        Dictionary<string, string> etags = new(StringComparer.Ordinal);
        int version = 0;

        Configure<PartyDetailSdkReadModel>();
        Configure<PartyProcessingSdkReadModel>();
        Configure<PartyProcessingBucket>();
        Configure<PendingErasureTenantIndex>();
        Configure<PendingErasureTenantWorklist>();

        batchStore.ExecuteAsync(Arg.Any<ReadModelBatch>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            ReadModelBatch batch = call.Arg<ReadModelBatch>();
            foreach (ReadModelBatchOperation operation in batch.Operations)
            {
                state[operation.Key] = operation.CanonicalValue.ToArray();
                etags[operation.Key] = (++version).ToString(System.Globalization.CultureInfo.InvariantCulture);
            }

            return ReadModelBatchResult.Completed(batch.Scope.BatchId);
        });

        return (store, batchStore, state);

        void Configure<TValue>() where TValue : class
        {
            store.GetAsync<TValue>(StoreName, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                string key = call.ArgAt<string>(1);
                if (!state.TryGetValue(key, out byte[]? bytes))
                {
                    return new ReadModelEntry<TValue>(null, null);
                }

                return new ReadModelEntry<TValue>(
                    JsonSerializer.Deserialize<TValue>(bytes, PartiesJsonOptions.Default),
                    etags.GetValueOrDefault(key));
            });

            store.TrySaveAsync(StoreName, Arg.Any<string>(), Arg.Any<TValue>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    string key = call.ArgAt<string>(1);
                    string expectedEtag = call.ArgAt<string>(3);
                    string currentEtag = etags.GetValueOrDefault(key) ?? string.Empty;
                    if (!string.Equals(expectedEtag, currentEtag, StringComparison.Ordinal))
                    {
                        return false;
                    }

                    state[key] = JsonSerializer.SerializeToUtf8Bytes(call.Arg<TValue>(), PartiesJsonOptions.Default);
                    etags[key] = (++version).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    return true;
                });
        }
    }
}
