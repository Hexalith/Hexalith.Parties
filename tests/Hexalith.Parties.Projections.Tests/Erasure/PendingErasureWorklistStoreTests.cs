using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Erasure;

using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Projections.Tests.Erasure;

public sealed class PendingErasureWorklistStoreTests
{
    private const string StoreName = "statestore";
    private static readonly IOptions<PartySdkReadModelOptions> s_options =
        Options.Create(new PartySdkReadModelOptions { ReadModelStateStoreName = StoreName });

    [Fact]
    public async Task ConcurrentEnqueueInvalidatesOlderPruneEvenWithoutRedelivery()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var paused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        var (store, _) = CreateInMemoryStore(() =>
        {
            paused.TrySetResult();
            release.Wait(token);
        }, () => throw new IOException("Unexpected removal of a live tenant."));
        var sut = new PendingErasureWorklistStore(store, s_options);
        DateTimeOffset now = DateTimeOffset.UnixEpoch;
        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.ErasurePending, 2, now, now, 2), token);
        Task prune = Task.Run(() => sut.RemoveIfConvergedAsync("tenant-a", "party-1", 3, token), token);
        try
        {
            await paused.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
            await sut.ReconcileAsync(new("tenant-a", "party-2", ErasureStatus.ErasurePending, 4, now, now, 4), token);
        }
        finally
        {
            release.Set();
            await prune.ConfigureAwait(true);
        }

        (await sut.GetActiveTenantsAsync(token)).ShouldBe(["tenant-a"]);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().PartyId.ShouldBe("party-2");
    }

    [Fact]
    public async Task InterruptedPruneRedeliveryRepairsDiscoveryAndDelayedInsertCannotResurrectCancelledWork()
    {
        var (store, state) = CreateInMemoryStore();
        var sut = new PendingErasureWorklistStore(store, s_options);
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset now = DateTimeOffset.UnixEpoch;
        var cancelled = new PendingErasureReconciliation("tenant-a", "party-1", ErasureStatus.Active, 3, now, null, null);
        await sut.ReconcileAsync(cancelled, token);
        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.ErasurePending, 2, now, now, 2), token);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
        (await sut.GetActiveTenantsAsync(token)).ShouldBeEmpty();
        await sut.ReconcileAsync(new("tenant-a", "party-2", ErasureStatus.ErasurePending, 4, now, now, 4), token);
        state[PendingErasureWorklistAddresses.TenantsIndexKey] = JsonSerializer.SerializeToUtf8Bytes(new PendingErasureTenantIndex { Tenants = [] }, PartiesJsonOptions.Default);
        await sut.ReconcileAsync(cancelled, token);
        (await sut.GetActiveTenantsAsync(token)).ShouldBe(["tenant-a"]);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().PartyId.ShouldBe("party-2");
    }

    [Fact]
    public async Task TryRenewLeaseAsync_SucceedsOnlyForCurrentLeaseOwnerAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var (readModelStore, _) = CreateInMemoryStore();
        var sut = new PendingErasureWorklistStore(readModelStore, s_options);
        DateTimeOffset requestedAt = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.ErasurePending, 2, requestedAt, requestedAt, 2), token);

        (await sut.TryRenewLeaseAsync("tenant-a", "party-1", "worker-1", requestedAt, TimeSpan.FromMinutes(2), token)).ShouldBeFalse();
        (await sut.TryAcquireLeaseAsync("tenant-a", "party-1", "worker-1", requestedAt, TimeSpan.FromMinutes(2), token)).ShouldNotBeNull();

        DateTimeOffset renewAt = requestedAt.AddMinutes(1);
        (await sut.TryRenewLeaseAsync("tenant-a", "party-1", "worker-1", renewAt, TimeSpan.FromMinutes(2), token)).ShouldBeTrue();
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().LeaseExpiresAt.ShouldBe(renewAt + TimeSpan.FromMinutes(2));

        (await sut.TryRenewLeaseAsync("tenant-a", "party-1", "worker-1", renewAt.AddMinutes(2), TimeSpan.FromMinutes(2), token)).ShouldBeFalse();

        // Another replica takes over after expiry; the original owner can no longer renew.
        DateTimeOffset takeoverAt = renewAt.AddMinutes(3);
        (await sut.TryAcquireLeaseAsync("tenant-a", "party-1", "worker-2", takeoverAt, TimeSpan.FromMinutes(2), token)).ShouldNotBeNull();
        (await sut.TryRenewLeaseAsync("tenant-a", "party-1", "worker-1", takeoverAt, TimeSpan.FromMinutes(2), token)).ShouldBeFalse();
        (await sut.TryRenewLeaseAsync("tenant-a", "missing", "worker-2", takeoverAt, TimeSpan.FromMinutes(2), token)).ShouldBeFalse();
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().LeaseOwner.ShouldBe("worker-2");
    }

    [Fact]
    public async Task ReconcileAsync_UpsertsMonotonicallyPreservesRequestedAtAndPrunesTenantOnlyWhenEmptyAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var (readModelStore, rawState) = CreateInMemoryStore();
        var sut = new PendingErasureWorklistStore(readModelStore, s_options);

        DateTimeOffset requestedAt = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        DateTimeOffset startedAt = requestedAt.AddMinutes(1);
        DateTimeOffset erasedAt = requestedAt.AddMinutes(2);

        // Two parties in tenant-a and one in tenant-b
        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.ErasurePending, 2, requestedAt, requestedAt, 2), token);
        await sut.ReconcileAsync(new("tenant-a", "party-2", ErasureStatus.ErasurePending, 2, requestedAt.AddSeconds(10), requestedAt.AddSeconds(10), 2), token);
        await sut.ReconcileAsync(new("tenant-b", "party-3", ErasureStatus.ErasurePending, 2, requestedAt.AddSeconds(20), requestedAt.AddSeconds(20), 2), token);

        rawState.ShouldContainKey(PendingErasureWorklistAddresses.TenantsIndexKey);
        rawState.ShouldContainKey(PendingErasureWorklistAddresses.TenantWorklist("tenant-a"));
        rawState.ShouldContainKey(PendingErasureWorklistAddresses.TenantWorklist("tenant-b"));
        (await sut.GetActiveTenantsAsync(token)).ShouldBe(["tenant-a", "tenant-b"]);

        // Acquire lease on party-1, then advance status from ErasurePending -> ErasureInProgress
        PendingErasureWorkItem? leased = await sut.TryAcquireLeaseAsync(
            "tenant-a", "party-1", "worker-1", startedAt, TimeSpan.FromMinutes(2), token);
        leased.ShouldNotBeNull();
        leased.LeaseOwner.ShouldBe("worker-1");

        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.ErasureInProgress, 3, startedAt, null, null), token);

        PendingErasureWorkItem progressed = (await sut.GetTenantWorkItemsAsync("tenant-a", token))
            .Single(item => item.PartyId == "party-1");
        progressed.Status.ShouldBe(ErasureStatus.ErasureInProgress);
        progressed.RequestedAt.ShouldBe(requestedAt);
        progressed.RequestedSequenceNumber.ShouldBe(2);
        progressed.LastSequenceNumber.ShouldBe(3);
        progressed.LeaseOwner.ShouldBe("worker-1");

        // Stale sequence (< 3) is ignored
        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.Active, 2, requestedAt, null, null), token);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldContain(item => item.PartyId == "party-1");

        // Terminal Erased removes party-1, but tenant-a stays in index while party-2 remains
        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.Erased, 6, erasedAt, null, null), token);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).Select(item => item.PartyId).ShouldBe(["party-2"]);
        (await sut.GetActiveTenantsAsync(token)).ShouldBe(["tenant-a", "tenant-b"]);

        // Cancelling party-2 makes tenant-a empty and prunes tenant-a from global pointer
        await sut.ReconcileAsync(new("tenant-a", "party-2", ErasureStatus.Active, 3, erasedAt, null, null), token);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
        (await sut.GetActiveTenantsAsync(token)).ShouldBe(["tenant-b"]);
    }

    [Fact]
    public async Task TryAcquireLeaseAndBackoff_RespectsActiveLeaseExpiryAndMaxBackoffCapAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var (readModelStore, _) = CreateInMemoryStore();
        var sut = new PendingErasureWorklistStore(readModelStore, s_options);

        DateTimeOffset t0 = new(2026, 12, 26, 10, 0, 0, TimeSpan.Zero);
        await sut.ReconcileAsync(new("tenant-a", "party-1", ErasureStatus.ErasurePending, 2, t0, t0, 2), token);

        PendingErasureWorkItem? worker1Lease = await sut.TryAcquireLeaseAsync(
            "tenant-a", "party-1", "worker-1", t0, TimeSpan.FromMinutes(2), token);
        worker1Lease.ShouldNotBeNull();

        // Active non-expired lease blocks another worker
        (await sut.TryAcquireLeaseAsync("tenant-a", "party-1", "worker-2", t0.AddMinutes(1), TimeSpan.FromMinutes(2), token))
            .ShouldBeNull();

        // After lease expiry, worker-2 can take over
        PendingErasureWorkItem? worker2Lease = await sut.TryAcquireLeaseAsync(
            "tenant-a", "party-1", "worker-2", t0.AddMinutes(2), TimeSpan.FromMinutes(2), token);
        worker2Lease.ShouldNotBeNull();
        worker2Lease.LeaseOwner.ShouldBe("worker-2");

        // Record failure backoff: attempt 1 -> 5s, attempt 2 -> 10s, attempt 3 -> 15s (capped at maxBackoff)
        TimeSpan poll = TimeSpan.FromSeconds(5);
        TimeSpan maxBackoff = TimeSpan.FromSeconds(15);
        await sut.RecordFailureBackoffAsync("tenant-a", "party-1", "worker-2", t0.AddMinutes(2), poll, maxBackoff, token);

        PendingErasureWorkItem afterAttempt1 = (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        afterAttempt1.AttemptCount.ShouldBe(1);
        afterAttempt1.LeaseOwner.ShouldBeNull();
        afterAttempt1.NextAttemptAt.ShouldBe(t0.AddMinutes(2).AddSeconds(5));

        // Blocked before NextAttemptAt
        (await sut.TryAcquireLeaseAsync("tenant-a", "party-1", "worker-2", t0.AddMinutes(2).AddSeconds(4), TimeSpan.FromMinutes(2), token))
            .ShouldBeNull();

        // Eligible at NextAttemptAt
        DateTimeOffset t2 = t0.AddMinutes(2).AddSeconds(5);
        (await sut.TryAcquireLeaseAsync("tenant-a", "party-1", "worker-2", t2, TimeSpan.FromMinutes(2), token)).ShouldNotBeNull();
        await sut.RecordFailureBackoffAsync("tenant-a", "party-1", "worker-2", t2, poll, maxBackoff, token);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().NextAttemptAt.ShouldBe(t2.AddSeconds(10));

        DateTimeOffset t3 = t2.AddSeconds(10);
        (await sut.TryAcquireLeaseAsync("tenant-a", "party-1", "worker-2", t3, TimeSpan.FromMinutes(2), token)).ShouldNotBeNull();
        await sut.RecordFailureBackoffAsync("tenant-a", "party-1", "worker-2", t3, poll, maxBackoff, token);
        (await sut.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().NextAttemptAt.ShouldBe(t3.AddSeconds(15));
    }

    private static (IReadModelStore Store, Dictionary<string, byte[]> RawState) CreateInMemoryStore(Action? beforePrune = null, Action? afterPrune = null)
    {
        IReadModelStore store = Substitute.For<IReadModelStore>();
        Dictionary<string, byte[]> rawState = new(StringComparer.Ordinal);
        Dictionary<string, string> etags = new(StringComparer.Ordinal);
        int version = 0;

        Configure<PendingErasureTenantIndex>();
        Configure<PendingErasureTenantWorklist>();
        return (store, rawState);

        void Configure<TValue>() where TValue : class
        {
            store.GetAsync<TValue>(StoreName, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(call =>
            {
                string key = call.ArgAt<string>(1);
                if (!rawState.TryGetValue(key, out byte[]? bytes))
                {
                    return new ReadModelEntry<TValue>(null, null);
                }

                TValue? value = JsonSerializer.Deserialize<TValue>(bytes, PartiesJsonOptions.Default);
                return new ReadModelEntry<TValue>(value, etags.GetValueOrDefault(key));
            });

            store.TrySaveAsync(StoreName, Arg.Any<string>(), Arg.Any<TValue>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    string key = call.ArgAt<string>(1);
                    bool pruning = call.Arg<TValue>() is PendingErasureTenantIndex { Tenants.Count: 0 };
                    if (pruning)
                    {
                        beforePrune?.Invoke();
                    }

                    string expectedEtag = call.ArgAt<string>(3);
                    string currentEtag = etags.GetValueOrDefault(key) ?? string.Empty;
                    if (!string.Equals(expectedEtag, currentEtag, StringComparison.Ordinal))
                    {
                        return false;
                    }

                    rawState[key] = JsonSerializer.SerializeToUtf8Bytes(call.Arg<TValue>(), PartiesJsonOptions.Default);
                    etags[key] = (++version).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    if (pruning)
                    {
                        afterPrune?.Invoke();
                    }

                    return true;
                });
        }
    }
}
