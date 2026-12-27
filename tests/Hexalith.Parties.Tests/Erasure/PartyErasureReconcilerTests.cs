using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Testing.Fakes;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.DomainService;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Erasure;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Erasure;
using Hexalith.Parties.Projections.Handlers;
using Hexalith.Parties.Projections.Models;
using Hexalith.Parties.Projections.Services;
using Hexalith.Parties.Queries;
using Hexalith.Parties.Search;
using Hexalith.Parties.Security;

using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Tests.Erasure;

public sealed class PartyErasureReconcilerTests
{
    private const string StoreName = "statestore";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GraceDeadlineSerializesBothAggregateTurnsBeforeDestruction(bool cancelFirst)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset at = DateTimeOffset.UnixEpoch;
        const string tenant = "tenant-a";
        const string party = "party-race";
        using var h = new ReconcilerHarness(at, new() { GracePeriod = TimeSpan.FromMinutes(1) });
        await h.SeedPendingPartyAsync(tenant, party, at, token);
        var state = new PartyState();
        state.Apply(new PartyCreated { Type = PartyType.Person });
        state.Apply(new ErasePartyRequested { PartyId = party, TenantId = tenant, RequestedAt = at, RequestedBy = "operator" });
        var atTurn = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        h.Submitter.BeginTurn = async begin =>
        {
            if (cancelFirst)
            {
                atTurn.SetResult();
                await cancelFinished.Task.WaitAsync(token).ConfigureAwait(false);
            }

            DomainResult result = PartyAggregate.Handle(begin, state);
            if (result.IsRejection)
            {
                return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Rejected);
            }

            var started = result.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureStarted>();
            state.Apply(started);
            await h.ProjectEventAsync(tenant, party, started, token).ConfigureAwait(false);
            atTurn.SetResult();
            await cancelFinished.Task.WaitAsync(token).ConfigureAwait(false);
            return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Completed);
        };
        h.Clock.Advance(TimeSpan.FromMinutes(1));
        Task worker = h.Reconciler.ProcessOnceAsync(token);
        await atTurn.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
        var command = new CancelPartyErasure { PartyId = party, TenantId = tenant };
        var envelope = new CommandEnvelope("01HX00000000000000000000M1", tenant, "party", party,
            nameof(CancelPartyErasure), [], "01HX00000000000000000000C1", null, "operator", null);
        DomainResult cancellation = PartyAggregate.Handle(command, state, envelope);
        if (cancelFirst)
        {
            var cancelled = cancellation.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureCancelled>();
            state.Apply(cancelled);
            await h.ProjectEventAsync(tenant, party, cancelled, token);
        }
        else
        {
            cancellation.Events.ShouldHaveSingleItem().ShouldBeOfType<PartyErasureInProgress>().Message
                .ShouldBe("Deletion has already begun and cannot be cancelled.");
        }

        cancelFinished.SetResult();
        await worker.ConfigureAwait(true);
        h.KeyManagement.DeleteCallCount.ShouldBe(cancelFirst ? 0 : 1);
        (await h.WorklistStore.GetTenantWorkItemsAsync(tenant, token)).ShouldBeEmpty();
        (await h.QueryErasureStatusAsync(tenant, party, token)).ShouldNotBeNull().Status.ShouldBe(cancelFirst ? "Active" : "Erased");
        if (cancelFirst)
        {
            (await h.ReadModelStore.GetAsync<PartyDetailSdkReadModel>(StoreName, PartySdkReadModelAddresses.Detail(tenant, party), token))
                .Value.ShouldNotBeNull().Detail.ShouldNotBeNull().DisplayName.ShouldContain("Ada");
        }
    }

    [Theory]
    [InlineData("protection")]
    [InlineData("delivery")]
    [InlineData("attestation")]
    [InlineData("inventory")]
    [InlineData("inventory-path")]
    [InlineData("token")]
    [InlineData("malformed-token")]
    [InlineData("reload")]
    [InlineData("credentials")]
    public async Task RestartRequiresPrerequisitesAndConfirmedBegin(string missing)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new());
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        if (missing == "credentials")
        {
            // The start committed and projected, but the submitting host lost its reply.
            await h.ProjectEventAsync("tenant-a", "p1", new PartyErasureStarted
            {
                TenantId = "tenant-a", PartyId = "p1", StartedAt = h.Clock.GetUtcNow(),
            }, token);
            h.Submitter.AreCredentialsConfigured = false;
        }

        h.Protection.CurrentValue.Returns(new CryptoShreddingOptions { IsEnabled = missing != "protection" });
        h.DeliveryQualified = missing != "delivery";
        h.StartupProtectionEnabled = missing != "reload";
        Uri? endpoint = missing switch
        {
            "inventory" => null,
            "inventory-path" => new Uri("https://inventory.test/memories"),
            _ => new Uri("http://inventory.test"),
        };
        if (missing is "token" or "malformed-token")
        {
            h.Inventory = new() { Enabled = false, ApiToken = missing == "token" ? null : "bad\rtoken" };
        }

        await h.CreateWorker(missing != "attestation", endpoint)
            .ProcessOnceAsync(token);
        h.Submitter.Submitted.ShouldBeEmpty();
        h.KeyManagement.DeleteCallCount.ShouldBe(0);
        (await h.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).Count.ShouldBe(1);
        (await h.CreateHealthCheck().CheckHealthAsync(new HealthCheckContext(), token)).Status.ShouldBe(HealthStatus.Degraded);

        h.Inventory = new() { ApiToken = "synthetic-token" };
        h.DeliveryQualified = true;
        h.StartupProtectionEnabled = true;
        h.Submitter.AreCredentialsConfigured = true;
        h.Protection.CurrentValue.Returns(new CryptoShreddingOptions());
        await h.Restart().ProcessOnceAsync(token);
        h.Submitter.Submitted.First().CommandType.ShouldBe(nameof(BeginPartyErasure));
        h.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await h.WorklistStore.GetActiveTenantsAsync(token)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("credentials")]
    [InlineData("protection")]
    [InlineData("retry-fence")]
    public async Task FailureAfterBeginDefersDeletionUntilRecovery(string failure)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new());
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        bool recovering = false;
        h.RetryScheduler.FenceForErasureAsync("tenant-a", "p1", Arg.Any<CancellationToken>())
            .Returns(_ => failure == "retry-fence" && !recovering ? Task.FromException(new IOException()) : Task.CompletedTask);
        h.Submitter.BeginOverride = _ =>
        {
            h.Submitter.AreCredentialsConfigured = failure != "credentials";
            h.Protection.CurrentValue.Returns(new CryptoShreddingOptions { IsEnabled = failure != "protection" });
            return null;
        };
        await h.Reconciler.ProcessOnceAsync(token);
        h.KeyManagement.DeleteCallCount.ShouldBe(0);
        PendingErasureWorkItem retained = (await h.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        retained.NextAttemptAt.ShouldBe(h.Clock.GetUtcNow() + h.WorkerOptions.PollInterval);
        retained.ConfirmedBeginSequence.ShouldBe(retained.RequestedSequenceNumber);
        recovering = true;
        h.Submitter.AreCredentialsConfigured = true;
        h.Protection.CurrentValue.Returns(new CryptoShreddingOptions());
        h.Clock.Advance(h.WorkerOptions.PollInterval);
        await h.Restart().ProcessOnceAsync(token);
        h.Submitter.Submitted.Count(c => c.CommandType == nameof(BeginPartyErasure)).ShouldBe(1);
        h.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await h.WorklistStore.GetActiveTenantsAsync(token)).ShouldBeEmpty();
    }

    [Fact]
    public async Task RenewalResponseAfterLeaseExpiryCannotStartCleanup()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        int cleanups = 0;
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new(), (_, _, _) =>
        {
            cleanups++;
            return Task.FromResult(new ErasureVerificationStoreResult
            {
                StoreName = "inventory", Timestamp = DateTimeOffset.UnixEpoch, Status = ErasureStoreCleanupStatus.Cleaned,
            });
        });
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        int writes = 0;
        h.ReadModelStore.AfterConditionalWrite = value =>
        {
            // The first write projects KeyDestroyed. Delay the next renewal's response until expiry.
            if (value is PendingErasureTenantWorklist list && list.Items.TryGetValue("p1", out PendingErasureWorkItem? item)
                && item.Status == ErasureStatus.KeyDestroyed && ++writes == 2)
            {
                h.Clock.Advance(h.WorkerOptions.LeaseDuration);
            }
        };
        await h.Reconciler.ProcessOnceAsync(token);
        writes.ShouldBeGreaterThanOrEqualTo(2);
        cleanups.ShouldBe(0);
        h.Submitter.Submitted.Count.ShouldBe(2);
        (await h.RecordStore.GetVerificationReportAsync("tenant-a", "p1", token)).ShouldBeNull();
        await h.Restart().ProcessOnceAsync(token);
        cleanups.ShouldBe(1);
        h.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await h.WorklistStore.GetActiveTenantsAsync(token)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("delete")]
    [InlineData("certificate")]
    [InlineData("report")]
    public async Task FaultAtIrreversibleBoundaryRetainsCommittedStatusAndRestarts(string fault)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var transport = new InMemoryDaprStateClient();
        var records = new PartyErasureRecordStore(transport);
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new(), durableStore: records);
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        if (fault == "delete")
        {
            h.KeyManagement.OnDelete = () => throw new IOException();
        }

        transport.BeforeWrite = key =>
        {
            if ((fault == "certificate" && key == "tenant-a:erasure:p1") || (fault == "report" && key == "tenant-a:erasure-report:p1"))
            {
                throw new IOException();
            }
        };
        await h.Reconciler.ProcessOnceAsync(token);
        PendingErasureWorkItem retained = (await h.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        retained.NextAttemptAt.ShouldBe(h.Clock.GetUtcNow() + h.WorkerOptions.PollInterval);
        (await h.QueryErasureStatusAsync("tenant-a", "p1", token)).ShouldNotBeNull().Status
            .ShouldBe(fault == "report" ? "KeyDestroyed" : "ErasureInProgress");
        h.Submitter.Submitted.Count.ShouldBe(fault == "report" ? 2 : 1);
        (await records.GetVerificationReportAsync("tenant-a", "p1", token)).ShouldBeNull();
        transport.BeforeWrite = null;
        h.KeyManagement.OnDelete = null;
        h.Clock.Advance(h.WorkerOptions.PollInterval);
        await h.Restart().ProcessOnceAsync(token);
        h.Submitter.Submitted.Count(c => c.CommandType == nameof(BeginPartyErasure)).ShouldBe(1);
        if (fault != "delete")
        {
            h.KeyManagement.DeleteCallCount.ShouldBe(1);
        }

        (await h.QueryErasureStatusAsync("tenant-a", "p1", token)).ShouldNotBeNull().Status.ShouldBe("Erased");
        (await records.GetVerificationReportAsync("tenant-a", "p1", token)).ShouldNotBeNull().OverallStatus
            .ShouldBe(ErasureVerificationOverallStatus.Complete);
        (await h.WorklistStore.GetActiveTenantsAsync(token)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TakeoverDuringEvidenceWriteRejectsStaleWriterAndTerminalSubmission(bool certificate)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var transport = new InMemoryDaprStateClient();
        var records = new PartyErasureRecordStore(transport);
        int cleanups = 0;
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new(), (_, _, _) =>
            Task.FromResult(new ErasureVerificationStoreResult
            {
                StoreName = "inventory", Timestamp = DateTimeOffset.UnixEpoch,
                Status = !certificate && Interlocked.Increment(ref cleanups) == 1
                    ? ErasureStoreCleanupStatus.Failed : ErasureStoreCleanupStatus.Cleaned,
            }), durableStore: records);
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        var paused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release = new ManualResetEventSlim();
        transport.BeforeWrite = key =>
        {
            if (key == (certificate ? "tenant-a:erasure:p1" : "tenant-a:erasure-report:p1") && paused.TrySetResult())
            {
                release.Wait(token);
            }
        };
        Task stale = Task.Run(() => h.Reconciler.ProcessOnceAsync(token), token);
        try
        {
            await paused.Task.WaitAsync(TimeSpan.FromSeconds(10), token);
            h.Clock.Advance(h.WorkerOptions.LeaseDuration);
            await h.Restart().ProcessOnceAsync(token);
        }
        finally
        {
            release.Set();
            await stale.ConfigureAwait(true);
        }

        h.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await records.GetCertificateAsync("tenant-a", "p1", token)).ShouldNotBeNull().Timestamp.ShouldBe(DateTimeOffset.UnixEpoch);
        (await records.GetVerificationReportAsync("tenant-a", "p1", token)).ShouldNotBeNull().OverallStatus
            .ShouldBe(ErasureVerificationOverallStatus.Complete);
        transport.WrittenKeys.Count.ShouldBe(2);
        h.Submitter.Submitted.Count(c => c.CommandType == nameof(CompletePartyErasure)).ShouldBe(1);
        (await h.WorklistStore.GetActiveTenantsAsync(token)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("tenant-a")]
    [InlineData("tenant-b")]
    public async Task TenantFailureCannotBeClearedByOtherWorkOrBackoff(string denied)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new());
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        await h.SeedPendingPartyAsync("tenant-b", "p2", h.Clock.GetUtcNow(), token);
        h.Submitter.BeginOverride = start => start.TenantId == denied
            ? new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure, CredentialsUnavailable: true)
            : null;
        await h.Reconciler.ProcessOnceAsync(token);
        await h.Reconciler.ProcessOnceAsync(token);
        h.Observability.Snapshot.CredentialsUnavailable.ShouldBeTrue();
        h.Observability.Snapshot.PendingCount.ShouldBe(1);
        h.Submitter.BeginOverride = null;
        h.Clock.Advance(h.WorkerOptions.PollInterval);
        await h.Reconciler.ProcessOnceAsync(token);
        h.Observability.Snapshot.CredentialsUnavailable.ShouldBeFalse();
        h.Observability.Snapshot.PendingCount.ShouldBe(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResumedVerificationFencesRetriesAndRejectsLiveKeys(bool verified)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new());
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        h.Submitter.EnqueueResult(verified ? nameof(CompletePartyErasure) : nameof(MarkErasureVerified),
            new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure));
        await h.Reconciler.ProcessOnceAsync(token);
        h.RetryScheduler.ClearReceivedCalls();
        int submitted = h.Submitter.Submitted.Count;
        h.Backend.ListKeyVersionsAsync("tenant-a", "p1", token).Returns([1]);
        h.Clock.Advance(h.WorkerOptions.PollInterval);
        await h.Restart().ProcessOnceAsync(token);
        await h.RetryScheduler.Received(1).FenceForErasureAsync("tenant-a", "p1", token);
        h.Submitter.Submitted.Count.ShouldBe(submitted);
        h.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await h.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().Status
            .ShouldBe(verified ? ErasureStatus.Verified : ErasureStatus.KeyDestroyed);
    }

    [Theory]
    [InlineData("older")]
    [InlineData("empty")]
    [InlineData("memories-search")]
    [InlineData("sdk-read-models")]
    [InlineData("projection-cache")]
    public async Task CurrentCleanupReplacesIncompleteOrOlderReport(string previous)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var transport = new InMemoryDaprStateClient();
        var records = new PartyErasureRecordStore(transport);
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new(), durableStore: records);
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        await records.SaveVerificationReportAsync(new ErasureVerificationReport
        {
            TenantId = "tenant-a", PartyId = "p1", Timestamp = previous == "older" ? DateTimeOffset.UnixEpoch.AddDays(-1) : DateTimeOffset.UnixEpoch,
            StoreResults = new[] { "sdk-read-models", "projection-cache", "memories-search" }
                .Where(name => previous != "empty" && name != previous)
                .Select(name => new ErasureVerificationStoreResult
                {
                    StoreName = name, Status = ErasureStoreCleanupStatus.Cleaned, Timestamp = DateTimeOffset.UnixEpoch.AddDays(-1),
                }).ToList(),
            OverallStatus = ErasureVerificationOverallStatus.Complete,
        }, token);

        await h.Reconciler.ProcessOnceAsync(token);

        ErasureVerificationReport current = (await records.GetVerificationReportAsync("tenant-a", "p1", token)).ShouldNotBeNull();
        current.Timestamp.ShouldBeGreaterThanOrEqualTo(DateTimeOffset.UnixEpoch);
        current.StoreResults.Select(row => row.StoreName).Order().ShouldBe(["memories-search", "projection-cache", "sdk-read-models"]);
        current.StoreResults.ShouldAllBe(row => row.Status == ErasureStoreCleanupStatus.Cleaned);
        (await h.QueryErasureStatusAsync("tenant-a", "p1", token)).ShouldNotBeNull().Status.ShouldBe("Erased");
    }

    [Fact]
    public async Task TenantReadOutageDoesNotHideHealthyTenantAndDegradesUntilRescan()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var h = new ReconcilerHarness(DateTimeOffset.UnixEpoch, new());
        await h.SeedPendingPartyAsync("tenant-a", "p1", h.Clock.GetUtcNow(), token);
        await h.SeedPendingPartyAsync("tenant-b", "p2", h.Clock.GetUtcNow(), token);
        h.ReadModelStore.UnavailableKey = PendingErasureWorklistAddresses.TenantWorklist("tenant-a");
        await h.Reconciler.ProcessOnceAsync(token);
        h.Observability.Snapshot.ScanIncomplete.ShouldBeTrue();
        (await h.CreateHealthCheck().CheckHealthAsync(new HealthCheckContext(), token)).Status.ShouldBe(HealthStatus.Degraded);
        (await h.QueryErasureStatusAsync("tenant-b", "p2", token)).ShouldNotBeNull().Status.ShouldBe("Erased");
        h.ReadModelStore.UnavailableKey = null;
        await h.Reconciler.ProcessOnceAsync(token);
        h.Observability.Snapshot.ScanIncomplete.ShouldBeFalse();
        h.KeyManagement.DeleteCallCount.ShouldBe(2);
    }

    [Fact]
    public async Task GracePeriodDeferral_DefersUntilElapsedThenCompletesEndToEndAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.FromMinutes(5),
            PollInterval = TimeSpan.FromSeconds(5),
            LeaseDuration = TimeSpan.FromMinutes(2),
            MaxBackoff = TimeSpan.FromMinutes(5),
        });

        await harness.SeedPendingPartyAsync("tenant-a", "party-grace", t0, token);

        // 4m59s after request: still inside grace period -> zero commands, zero key deletions.
        harness.Clock.Advance(TimeSpan.FromMinutes(4) + TimeSpan.FromSeconds(59));
        await harness.Reconciler.ProcessOnceAsync(token);

        harness.Submitter.Submitted.ShouldBeEmpty();
        harness.KeyManagement.DeleteCallCount.ShouldBe(0);
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).Count.ShouldBe(1);

        // Advance past grace period -> drives Begin -> KeyDestroy -> Cert -> MarkKeyDeleted -> Verify -> Report -> MarkVerified -> Complete.
        harness.Clock.Advance(TimeSpan.FromSeconds(1));
        await harness.Reconciler.ProcessOnceAsync(token);

        harness.Submitter.Submitted.Select(static s => s.CommandType).ShouldBe(
        [
            nameof(BeginPartyErasure),
            nameof(MarkPartyEncryptionKeyDeleted),
            nameof(MarkErasureVerified),
            nameof(CompletePartyErasure),
        ]);
        harness.Submitter.Submitted.ShouldAllBe(s => s.PrincipalId == PartiesErasureWorkerOptions.DefaultPrincipalId);
        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        harness.RecordStore.SaveStatusCallCount.ShouldBe(0);

        ErasureCertificate? cert = await harness.RecordStore.GetCertificateAsync("tenant-a", "party-grace", token);
        cert.ShouldNotBeNull();
        cert.VerificationStatus.ShouldBe(ErasureVerificationStatus.Verified);

        ErasureVerificationReport? report = await harness.RecordStore.GetVerificationReportAsync("tenant-a", "party-grace", token);
        report.ShouldNotBeNull();
        report.OverallStatus.ShouldBe(ErasureVerificationOverallStatus.Complete);

        MarkErasureVerified verifiedCmd = (MarkErasureVerified)harness.Submitter.Submitted
            .Single(s => s.CommandType == nameof(MarkErasureVerified)).Payload;
        verifiedCmd.VerificationReportId.ShouldNotBeNullOrWhiteSpace();
        verifiedCmd.VerificationReportId.Length.ShouldBe(26);

        PartyErasureStatusRecord? status = await harness.QueryErasureStatusAsync("tenant-a", "party-grace", token);
        status.ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Erased));

        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
        (await harness.WorklistStore.GetActiveTenantsAsync(token)).ShouldBeEmpty();
    }

    [Fact]
    public async Task CancelWithinGracePeriod_PrunesWorklistAndNeverDeletesKeyAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.FromMinutes(5),
        });

        await harness.SeedPendingPartyAsync("tenant-a", "party-cancel", t0, token);
        harness.Clock.Advance(TimeSpan.FromMinutes(2));

        await harness.ProjectEventAsync("tenant-a", "party-cancel", new PartyErasureCancelled
        {
            PartyId = "party-cancel",
            TenantId = "tenant-a",
            CancelledAt = harness.Clock.GetUtcNow(),
            CancelledBy = "operator",
        }, token);

        harness.Clock.Advance(TimeSpan.FromMinutes(10));
        await harness.Reconciler.ProcessOnceAsync(token);

        harness.Submitter.Submitted.ShouldBeEmpty();
        harness.KeyManagement.DeleteCallCount.ShouldBe(0);
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
        (await harness.QueryErasureStatusAsync("tenant-a", "party-cancel", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Active));
    }

    [Fact]
    public async Task ConcurrentCancelWinsBeginFence_NeverDeletesKeyAndPrunesAfterCancelProjectsAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.Zero,
            PollInterval = TimeSpan.FromSeconds(5),
            MaxBackoff = TimeSpan.FromMinutes(5),
        });

        await harness.SeedPendingPartyAsync("tenant-a", "party-race", t0, token);

        // Simulate CancelPartyErasure winning on the aggregate before BeginPartyErasure reaches it,
        // while the projection for PartyErasureCancelled has not landed yet.
        harness.Submitter.EnqueueResult(
            nameof(BeginPartyErasure),
            new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Rejected, nameof(PartyErasureInProgress)));

        await harness.Reconciler.ProcessOnceAsync(token);

        harness.KeyManagement.DeleteCallCount.ShouldBe(0);
        (await harness.RecordStore.GetCertificateAsync("tenant-a", "party-race", token)).ShouldBeNull();
        PendingErasureWorkItem deferred = (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token))
            .ShouldHaveSingleItem();
        deferred.NextAttemptAt.ShouldNotBeNull();

        // Now PartyErasureCancelled projects -> worklist removes the item cleanly without tight looping.
        await harness.ProjectEventAsync("tenant-a", "party-race", new PartyErasureCancelled
        {
            PartyId = "party-race",
            TenantId = "tenant-a",
            CancelledAt = harness.Clock.GetUtcNow().AddSeconds(1),
            CancelledBy = "operator",
        }, token);

        harness.Clock.Advance(TimeSpan.FromSeconds(30));
        await harness.Reconciler.ProcessOnceAsync(token);

        harness.KeyManagement.DeleteCallCount.ShouldBe(0);
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
    }

    [Fact]
    public async Task FailedEventAppends_KeepCommittedStatusAuthorityAndReusePersistedCertificateWithoutReShreddingAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.Zero,
            PollInterval = TimeSpan.FromSeconds(5),
            LeaseDuration = TimeSpan.FromMinutes(2),
            MaxBackoff = TimeSpan.FromMinutes(5),
        });

        await harness.SeedPendingPartyAsync("tenant-a", "party-fault", t0, token);

        // 1. Fail MarkPartyEncryptionKeyDeleted after key destruction & SaveCertificateAsync.
        harness.Submitter.EnqueueResult(
            nameof(MarkPartyEncryptionKeyDeleted),
            new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure));

        await harness.Reconciler.ProcessOnceAsync(token);

        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await harness.RecordStore.GetCertificateAsync("tenant-a", "party-fault", token)).ShouldNotBeNull();
        // Committed stream is still ErasureInProgress (NOT KeyDestroyed).
        (await harness.QueryErasureStatusAsync("tenant-a", "party-fault", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.ErasureInProgress));

        // 2. Fail MarkErasureVerified after store cleanup & SaveVerificationReportAsync.
        harness.Submitter.EnqueueResult(
            nameof(MarkErasureVerified),
            new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure));

        harness.Clock.Advance(TimeSpan.FromSeconds(10));
        await harness.Reconciler.ProcessOnceAsync(token);

        // Certificate was reused — DeleteKeyAsync was NEVER called a second time.
        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await harness.RecordStore.GetVerificationReportAsync("tenant-a", "party-fault", token)).ShouldNotBeNull();
        // Committed stream is still KeyDestroyed (NOT Verified), even though cleanup redacted detail.
        (await harness.QueryErasureStatusAsync("tenant-a", "party-fault", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.KeyDestroyed));

        // 3. Fail CompletePartyErasure after MarkErasureVerified succeeds.
        harness.Submitter.EnqueueResult(
            nameof(CompletePartyErasure),
            new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure));

        harness.Clock.Advance(TimeSpan.FromSeconds(10));
        await harness.Reconciler.ProcessOnceAsync(token);

        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await harness.QueryErasureStatusAsync("tenant-a", "party-fault", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Verified));

        // 4. Final retry completes CompletePartyErasure using persisted Complete report and drains worklist.
        harness.Clock.Advance(TimeSpan.FromSeconds(10));
        await harness.Reconciler.ProcessOnceAsync(token);

        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await harness.QueryErasureStatusAsync("tenant-a", "party-fault", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Erased));
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
    }

    [Fact]
    public async Task PartialOrFailedStoreCleanup_WithholdsTerminalEventsUntilCleanupSucceedsAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        bool cleanupShouldFail = true;
        using ReconcilerHarness harness = new(
            t0,
            new PartiesErasureWorkerOptions
            {
                GracePeriod = TimeSpan.Zero,
                PollInterval = TimeSpan.FromSeconds(5),
                MaxBackoff = TimeSpan.FromMinutes(5),
            },
            extraCleanup: (_, _, _) => Task.FromResult(new ErasureVerificationStoreResult
            {
                StoreName = "memories-search",
                Status = cleanupShouldFail ? ErasureStoreCleanupStatus.Failed : ErasureStoreCleanupStatus.Cleaned,
                Timestamp = t0.AddSeconds(1),
                ErrorMessage = cleanupShouldFail ? "cleanup-incomplete" : null,
            }));

        await harness.SeedPendingPartyAsync("tenant-a", "party-partial", t0, token);

        await harness.Reconciler.ProcessOnceAsync(token);

        // Persisted non-complete report, but NEITHER MarkErasureVerified NOR CompletePartyErasure was submitted.
        ErasureVerificationReport? partialReport = await harness.RecordStore
            .GetVerificationReportAsync("tenant-a", "party-partial", token);
        partialReport.ShouldNotBeNull();
        partialReport.OverallStatus.ShouldBe(ErasureVerificationOverallStatus.Partial);
        harness.Submitter.Submitted.Select(static s => s.CommandType).ShouldBe(
        [
            nameof(BeginPartyErasure),
            nameof(MarkPartyEncryptionKeyDeleted),
        ]);
        (await harness.QueryErasureStatusAsync("tenant-a", "party-partial", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.KeyDestroyed));

        // Cleanup recovers -> next pass completes verification & terminal PartyErased.
        cleanupShouldFail = false;
        harness.Clock.Advance(TimeSpan.FromSeconds(10));
        await harness.Reconciler.ProcessOnceAsync(token);

        ErasureVerificationReport? completeReport = await harness.RecordStore
            .GetVerificationReportAsync("tenant-a", "party-partial", token);
        completeReport.ShouldNotBeNull().OverallStatus.ShouldBe(ErasureVerificationOverallStatus.Complete);
        (await harness.QueryErasureStatusAsync("tenant-a", "party-partial", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Erased));
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
    }

    [Fact]
    public async Task CrashRestartLeaseTakeoverAndBackoffCap_RespectLeaseExpiryAndMaxBackoffAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        PartiesErasureWorkerOptions options = new()
        {
            GracePeriod = TimeSpan.Zero,
            PollInterval = TimeSpan.FromSeconds(5),
            LeaseDuration = TimeSpan.FromMinutes(2),
            MaxBackoff = TimeSpan.FromSeconds(15),
        };
        using ReconcilerHarness harness = new(t0, options);

        await harness.SeedPendingPartyAsync("tenant-a", "party-crash", t0, token);

        // Simulate a dead worker holding an active lease mid-flight.
        PendingErasureWorkItem? deadLease = await harness.WorklistStore
            .TryAcquireLeaseAsync("tenant-a", "party-crash", "dead-worker-instance", t0, options.LeaseDuration, token);
        deadLease.ShouldNotBeNull();

        // Active lease prevents second reconciler from double-executing.
        harness.Clock.Advance(TimeSpan.FromSeconds(60));
        await harness.Reconciler.ProcessOnceAsync(token);
        harness.Submitter.Submitted.ShouldBeEmpty();

        // Advance past LeaseDuration -> second reconciler takes over; inject repeated transient failures to prove MaxBackoff cap.
        harness.Clock.Advance(TimeSpan.FromSeconds(61));
        harness.Submitter.EnqueueResult(nameof(BeginPartyErasure), new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure));
        harness.Submitter.EnqueueResult(nameof(BeginPartyErasure), new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure));
        harness.Submitter.EnqueueResult(nameof(BeginPartyErasure), new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure));

        DateTimeOffset fail1 = harness.Clock.GetUtcNow();
        await harness.Reconciler.ProcessOnceAsync(token);
        PendingErasureWorkItem afterFail1 = (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        afterFail1.NextAttemptAt.ShouldBe(fail1 + TimeSpan.FromSeconds(5));

        harness.Clock.Advance(TimeSpan.FromSeconds(5));
        DateTimeOffset fail2 = harness.Clock.GetUtcNow();
        await harness.Reconciler.ProcessOnceAsync(token);
        PendingErasureWorkItem afterFail2 = (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        afterFail2.NextAttemptAt.ShouldBe(fail2 + TimeSpan.FromSeconds(10));

        harness.Clock.Advance(TimeSpan.FromSeconds(10));
        DateTimeOffset fail3 = harness.Clock.GetUtcNow();
        await harness.Reconciler.ProcessOnceAsync(token);
        PendingErasureWorkItem afterFail3 = (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem();
        // 5s -> 10s -> capped at MaxBackoff (15s, not 20s).
        afterFail3.NextAttemptAt.ShouldBe(fail3 + TimeSpan.FromSeconds(15));

        // Advance past capped backoff -> converges to Erased.
        harness.Clock.Advance(TimeSpan.FromSeconds(15));
        await harness.Reconciler.ProcessOnceAsync(token);
        (await harness.QueryErasureStatusAsync("tenant-a", "party-crash", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Erased));
    }

    [Fact]
    public async Task StaleWorklistAfterCancelAndReRequest_RejectsStaleBeginAndWaitsForSecondGraceWindowAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        DateTimeOffset secondRequest = t0.AddMinutes(3);
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.FromMinutes(5),
            PollInterval = TimeSpan.FromSeconds(5),
            MaxBackoff = TimeSpan.FromMinutes(1),
        });

        // Worklist still holds request #1; the aggregate already committed cancel + request #2.
        await harness.SeedPendingPartyAsync("tenant-a", "party-stale", t0, token);
        PartyState aggregate = new();
        aggregate.Apply(new PartyCreated { Type = PartyType.Person, PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" } });
        aggregate.Apply(new ErasePartyRequested { PartyId = "party-stale", TenantId = "tenant-a", RequestedAt = t0, RequestedBy = "operator" });
        aggregate.Apply(new PartyErasureCancelled { PartyId = "party-stale", TenantId = "tenant-a", CancelledAt = t0.AddMinutes(1), CancelledBy = "operator" });
        aggregate.Apply(new ErasePartyRequested { PartyId = "party-stale", TenantId = "tenant-a", RequestedAt = secondRequest, RequestedBy = "operator" });
        harness.Submitter.BeginOverride = begin =>
        {
            DomainResult decision = PartyAggregate.Handle(begin, aggregate);
            return decision.IsRejection
                ? new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Rejected)
                : null;
        };

        // Request #1's grace has elapsed, request #2's has not: the stale Begin is rejected and nothing is shredded.
        harness.Clock.Advance(TimeSpan.FromMinutes(5));
        await harness.Reconciler.ProcessOnceAsync(token);

        BeginPartyErasure staleBegin = (BeginPartyErasure)harness.Submitter.Submitted.ShouldHaveSingleItem().Payload;
        staleBegin.ExpectedRequestedAt.ShouldBe(t0);
        staleBegin.GracePeriodEndsAt.ShouldBe(t0.AddMinutes(5));
        harness.KeyManagement.DeleteCallCount.ShouldBe(0);
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().RequestedAt.ShouldBe(t0);

        // The worklist converges on request #2; still inside #2's grace window -> no further commands.
        await harness.ProjectEventAsync("tenant-a", "party-stale", new PartyErasureCancelled { PartyId = "party-stale", TenantId = "tenant-a", CancelledAt = t0.AddMinutes(1), CancelledBy = "operator" }, token);
        await harness.ProjectEventAsync("tenant-a", "party-stale", new ErasePartyRequested { PartyId = "party-stale", TenantId = "tenant-a", RequestedAt = secondRequest, RequestedBy = "operator" }, token);
        harness.Clock.Advance(TimeSpan.FromMinutes(2));
        await harness.Reconciler.ProcessOnceAsync(token);
        harness.Submitter.Submitted.Count.ShouldBe(1);
        harness.KeyManagement.DeleteCallCount.ShouldBe(0);

        // After #2's grace ends, the matching Begin is accepted and erasure completes.
        harness.Clock.Advance(TimeSpan.FromMinutes(1));
        await harness.Reconciler.ProcessOnceAsync(token);
        BeginPartyErasure acceptedBegin = (BeginPartyErasure)harness.Submitter.Submitted[1].Payload;
        acceptedBegin.ExpectedRequestedAt.ShouldBe(secondRequest);
        acceptedBegin.GracePeriodEndsAt.ShouldBe(secondRequest.AddMinutes(5));
        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await harness.QueryErasureStatusAsync("tenant-a", "party-stale", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Erased));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LeaseLostDuringKeyDestruction_StopsBeforeNextSideEffectAndNeverOverwritesCertificateAsync(bool failed)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.Zero,
            LeaseDuration = TimeSpan.FromMinutes(2),
        });
        await harness.SeedPendingPartyAsync("tenant-a", "party-lease", t0, token);

        ErasureCertificate replicaCertificate = new()
        {
            TenantId = "tenant-a",
            PartyId = "party-lease",
            Timestamp = t0.AddSeconds(30),
            KeyVersionsDestroyed = [1, 2],
            VerificationStatus = ErasureVerificationStatus.Verified,
        };

        // KMS destruction outlives the lease: another replica takes over and persists its own evidence first.
        harness.KeyManagement.OnDelete = async () =>
        {
            harness.Clock.Advance(TimeSpan.FromMinutes(3));
            (await harness.WorklistStore.TryAcquireLeaseAsync(
                "tenant-a", "party-lease", "replica-2", harness.Clock.GetUtcNow(), TimeSpan.FromMinutes(2), token)
                .ConfigureAwait(false))
                .ShouldNotBeNull();
            await harness.RecordStore.SaveCertificateAsync(replicaCertificate, token).ConfigureAwait(false);
            if (failed)
            {
                throw new IOException();
            }
        };

        await harness.Reconciler.ProcessOnceAsync(token);

        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        harness.Submitter.Submitted.Select(static s => s.CommandType).ShouldBe([nameof(BeginPartyErasure)]);
        ErasureCertificate persisted = (await harness.RecordStore.GetCertificateAsync("tenant-a", "party-lease", token)).ShouldNotBeNull();
        persisted.Timestamp.ShouldBe(replicaCertificate.Timestamp);
        persisted.KeyVersionsDestroyed.ShouldBe([1, 2]);
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().LeaseOwner.ShouldBe("replica-2");
    }

    [Fact]
    public async Task WorkerDisabled_RunsNoCommandsButKeepsOverdueMonitoringAndDegradedHealthAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        using var logs = new CapturingLoggerProvider();
        using var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(logs));
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            Enabled = false,
            GracePeriod = TimeSpan.FromMinutes(1),
            OverduePendingThreshold = TimeSpan.FromMinutes(15),
        }, loggerFactory: loggerFactory);
        harness.Submitter.AreCredentialsConfigured = false;
        await harness.SeedPendingPartyAsync("tenant-a", "party-off", t0, token);

        harness.Clock.Advance(TimeSpan.FromMinutes(16));
        await harness.Reconciler.ProcessOnceAsync(token);

        harness.Submitter.Submitted.ShouldBeEmpty();
        harness.KeyManagement.DeleteCallCount.ShouldBe(0);
        PartyErasureMonitorSnapshot snapshot = harness.Observability.Snapshot;
        snapshot.PendingCount.ShouldBe(1);
        snapshot.OverdueCount.ShouldBe(1);
        snapshot.OldestAgeSeconds.ShouldBeGreaterThanOrEqualTo(TimeSpan.FromMinutes(15).TotalSeconds);
        snapshot.CredentialsUnavailable.ShouldBeFalse();
        logs.Entries.ShouldContain(e => e.Level == LogLevel.Warning && e.Message.Contains("Overdue pending party erasures", StringComparison.Ordinal));
        logs.Entries.ShouldAllBe(e => !e.Message.Contains("party-off", StringComparison.Ordinal) && !e.Message.Contains("tenant-a", StringComparison.Ordinal));
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().LeaseOwner.ShouldBeNull();

        HealthCheckResult health = await harness.CreateHealthCheck().CheckHealthAsync(
            new HealthCheckContext { Registration = new HealthCheckRegistration("parties-erasure-worker", harness.CreateHealthCheck(), HealthStatus.Degraded, []) },
            token);
        health.Status.ShouldBe(HealthStatus.Degraded);
        health.Description.ShouldNotBeNull().ShouldNotContain("party-off");
    }

    [Fact]
    public async Task CredentialsFailureFlag_ClearsWhenNothingProcessableRemainsWithoutASuccessfulCommandAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        using ReconcilerHarness harness = new(t0, new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.Zero,
            PollInterval = TimeSpan.FromSeconds(5),
            MaxBackoff = TimeSpan.FromMinutes(5),
        });
        await harness.SeedPendingPartyAsync("tenant-a", "party-creds", t0, token);
        harness.Submitter.EnqueueResult(
            nameof(BeginPartyErasure),
            new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure, CredentialsUnavailable: true));
        HealthCheckContext context = new()
        {
            Registration = new HealthCheckRegistration("parties-erasure-worker", harness.CreateHealthCheck(), HealthStatus.Degraded, []),
        };

        await harness.Reconciler.ProcessOnceAsync(token);
        harness.Observability.Snapshot.CredentialsUnavailable.ShouldBeTrue();
        (await harness.CreateHealthCheck().CheckHealthAsync(context, token)).Status.ShouldBe(HealthStatus.Degraded);

        // While the processable item is backing off, the failure flag is carried.
        harness.Clock.Advance(TimeSpan.FromSeconds(1));
        await harness.Reconciler.ProcessOnceAsync(token);
        harness.Observability.Snapshot.CredentialsUnavailable.ShouldBeTrue();

        // Once nothing is processable (the request is cancelled), Degraded clears without any successful command.
        await harness.ProjectEventAsync("tenant-a", "party-creds", new PartyErasureCancelled
        {
            PartyId = "party-creds",
            TenantId = "tenant-a",
            CancelledAt = harness.Clock.GetUtcNow(),
            CancelledBy = "operator",
        }, token);
        await harness.Reconciler.ProcessOnceAsync(token);
        harness.Submitter.Submitted.Count.ShouldBe(1);
        harness.Observability.Snapshot.CredentialsUnavailable.ShouldBeFalse();
        (await harness.CreateHealthCheck().CheckHealthAsync(context, token)).Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    public async Task CompletedButUnprojectedTerminalEvents_ReusePersistedReportWithoutSecondCleanupAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        int cleanupCalls = 0;
        using ReconcilerHarness harness = new(
            t0,
            new PartiesErasureWorkerOptions { GracePeriod = TimeSpan.Zero },
            extraCleanup: (_, _, _) =>
            {
                cleanupCalls++;
                return Task.FromResult(new ErasureVerificationStoreResult
                {
                    StoreName = "memories-search",
                    Status = ErasureStoreCleanupStatus.Cleaned,
                    Timestamp = t0.AddSeconds(1),
                });
            });
        await harness.SeedPendingPartyAsync("tenant-a", "party-lag", t0, token);

        // MarkErasureVerified and CompletePartyErasure commit, but their events have not projected yet.
        harness.Submitter.EnqueueResult(nameof(MarkErasureVerified), new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Completed));
        harness.Submitter.EnqueueResult(nameof(CompletePartyErasure), new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Completed));
        await harness.Reconciler.ProcessOnceAsync(token);

        cleanupCalls.ShouldBe(1);
        harness.RecordStore.SaveVerificationReportCallCount.ShouldBe(1);
        ErasureVerificationReport firstReport = (await harness.RecordStore.GetVerificationReportAsync("tenant-a", "party-lag", token)).ShouldNotBeNull();
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldHaveSingleItem().Status.ShouldBe(ErasureStatus.KeyDestroyed);

        // The next sweep sees the stale KeyDestroyed item: it reuses the persisted report instead of re-running cleanup.
        harness.Clock.Advance(TimeSpan.FromSeconds(10));
        await harness.Reconciler.ProcessOnceAsync(token);

        cleanupCalls.ShouldBe(1);
        harness.RecordStore.SaveVerificationReportCallCount.ShouldBe(1);
        (await harness.RecordStore.GetVerificationReportAsync("tenant-a", "party-lag", token)).ShouldBeSameAs(firstReport);
        harness.KeyManagement.DeleteCallCount.ShouldBe(1);
        (await harness.QueryErasureStatusAsync("tenant-a", "party-lag", token))
            .ShouldNotBeNull().Status.ShouldBe(nameof(ErasureStatus.Erased));
        (await harness.WorklistStore.GetTenantWorkItemsAsync("tenant-a", token)).ShouldBeEmpty();
    }

    private sealed class ReconcilerHarness : IDisposable
    {
        private readonly Dictionary<string, long> _sequences = new(StringComparer.Ordinal);
        private readonly PartyDetailSdkProjectionHandler _projectionHandler;
        private readonly PartySdkQueryService _queryService;

        public ReconcilerHarness(
            DateTimeOffset initialUtc,
            PartiesErasureWorkerOptions options,
            ErasureStoreCleanupDelegate? extraCleanup = null,
            ILoggerFactory? loggerFactory = null,
            IPartyErasureRecordStore? durableStore = null)
        {
            WorkerOptions = options;
            Clock = new ManualTimeProvider(initialUtc);
            ReadModelStore = new InMemoryErasureReadModelStore();
            RecordStore = new InMemoryErasureRecordStore();
            KeyManagement = new FakeKeyManagementService(Clock);
            Observability = new PartyErasureObservability();

            IOptions<PartySdkReadModelOptions> readModelOptions = Options.Create(new PartySdkReadModelOptions
            {
                ReadModelStateStoreName = StoreName,
                HistoricalPrivateRecoveryReconciliationAttested = true,
            });
            WorklistStore = new PendingErasureWorklistStore(ReadModelStore, readModelOptions);
            _projectionHandler = new PartyDetailSdkProjectionHandler(
                ReadModelStore,
                ReadModelStore,
                readModelOptions,
                NullLoggerFactory.Instance,
                WorklistStore);

            var eraser = new PartySdkReadModelEraser(
                ReadModelStore,
                ReadModelStore,
                readModelOptions,
                timeProvider: Clock);

            List<ErasureStoreCleanupDelegate> cleanups =
            [
                async (tenantId, partyId, ct) =>
                {
                    await eraser.EraseAsync(tenantId, partyId, ct).ConfigureAwait(false);
                    return new ErasureVerificationStoreResult
                    {
                        StoreName = "sdk-read-models",
                        Status = ErasureStoreCleanupStatus.Cleaned,
                        Timestamp = Clock.GetUtcNow(),
                    };
                },
            ];
            foreach (string store in new[] { "projection-cache", "memories-search" })
            {
                cleanups.Add((_, _, _) => Task.FromResult(new ErasureVerificationStoreResult
                {
                    StoreName = store, Status = ErasureStoreCleanupStatus.Cleaned, Timestamp = Clock.GetUtcNow(),
                }));
            }

            if (extraCleanup is not null)
            {
                cleanups.Add(extraCleanup);
            }

            var verificationService = new ErasureVerificationService(
                cleanups,
                NullLogger<ErasureVerificationService>.Instance,
                Clock);
            var orchestrator = new PartyErasureOrchestrator(
                KeyManagement,
                verificationService,
                NullLogger<PartyErasureOrchestrator>.Instance, RetryScheduler, Backend);

            Submitter = new ProjectingFakeCommandSubmitter(this);

            IOptionsMonitor<PartiesErasureWorkerOptions> optionsMonitor = Substitute.For<IOptionsMonitor<PartiesErasureWorkerOptions>>();
            optionsMonitor.CurrentValue.Returns(options);
            OptionsMonitor = optionsMonitor;

            Protection.CurrentValue.Returns(new CryptoShreddingOptions());
            CreateWorker = (attested, endpoint) => new PartyErasureReconciler(
                WorklistStore, Submitter, orchestrator, durableStore ?? RecordStore, ReadModelStore,
                Options.Create(new PartySdkReadModelOptions
                {
                    ReadModelStateStoreName = StoreName,
                    HistoricalPrivateRecoveryReconciliationAttested = attested,
                }),
                optionsMonitor, Observability, Clock,
                loggerFactory?.CreateLogger<PartyErasureReconciler>() ?? NullLogger<PartyErasureReconciler>.Instance,
                new ErasurePrerequisites(endpoint, new Compliance.PartyPayloadProtectionOptions(
                    Options.Create(new CryptoShreddingOptions { IsEnabled = StartupProtectionEnabled }), Protection), DeliveryQualified, Inventory.HasCleanupCredentials));
            Reconciler = Restart();

            _queryService = new PartySdkQueryService(
                ReadModelStore,
                readModelOptions,
                Clock,
                new LocalFuzzyPartySearchProvider(),
                RecordStore,
                Substitute.For<IQueryCursorCodec>(),
                new PartySdkLastKnownReadModelCache(),
                NullLogger<PartySdkQueryService>.Instance);
        }

        public ManualTimeProvider Clock { get; }

        public PartiesErasureWorkerOptions WorkerOptions { get; }

        public IOptionsMonitor<PartiesErasureWorkerOptions> OptionsMonitor { get; }

        public PartiesErasureWorkerHealthCheck CreateHealthCheck() => new(Observability, Submitter, OptionsMonitor);

        public InMemoryErasureReadModelStore ReadModelStore { get; }

        public InMemoryErasureRecordStore RecordStore { get; }

        public PendingErasureWorklistStore WorklistStore { get; }

        public FakeKeyManagementService KeyManagement { get; }

        public ProjectingFakeCommandSubmitter Submitter { get; }

        public PartyErasureObservability Observability { get; }

        public IOptionsMonitor<CryptoShreddingOptions> Protection { get; } = Substitute.For<IOptionsMonitor<CryptoShreddingOptions>>();
        public Func<bool, Uri?, PartyErasureReconciler> CreateWorker { get; }
        public bool StartupProtectionEnabled { get; set; } = true;

        public PartyMemorySearchOptions Inventory { get; set; } = new() { RequireApiToken = false };
        public IKeyStorageBackend Backend { get; } = Substitute.For<IKeyStorageBackend>();
        public IPartyKeyRetryScheduler RetryScheduler { get; } = Substitute.For<IPartyKeyRetryScheduler>();

        public bool DeliveryQualified { get; set; } = true;

        public PartyErasureReconciler Restart() => CreateWorker(true, new Uri("http://inventory.test"));
        public PartyErasureReconciler Reconciler { get; }

        public async Task SeedPendingPartyAsync(string tenantId, string partyId, DateTimeOffset requestedAt, CancellationToken token)
        {
            await ProjectEventAsync(tenantId, partyId, new PartyCreated
            {
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" },
            }, token).ConfigureAwait(false);

            await ProjectEventAsync(tenantId, partyId, new ErasePartyRequested
            {
                PartyId = partyId,
                TenantId = tenantId,
                RequestedAt = requestedAt,
                RequestedBy = "operator",
            }, token).ConfigureAwait(false);
        }

        public async Task ProjectEventAsync(string tenantId, string partyId, IEventPayload payload, CancellationToken token)
        {
            string key = $"{tenantId}::{partyId}";
            long seq = _sequences.GetValueOrDefault(key) + 1;
            _sequences[key] = seq;

            var dto = new ProjectionEventDto(
                payload.GetType().FullName!,
                JsonSerializer.SerializeToUtf8Bytes(payload, payload.GetType(), PartiesJsonOptions.Default),
                "json",
                seq,
                Clock.GetUtcNow(),
                $"corr-{seq}");
            var request = new ProjectionRequest(tenantId, "party", partyId, [dto]);
            DomainProjectionHandlerResult result = await _projectionHandler
                .ProjectAsync(request, $"dispatch-{partyId}-{seq}", token)
                .ConfigureAwait(false);
            result.Status.ShouldBeOneOf(ProjectionDispatchStatus.Completed, ProjectionDispatchStatus.AlreadyCompleted);
        }

        public async Task<PartyErasureStatusRecord?> QueryErasureStatusAsync(string tenantId, string partyId, CancellationToken token)
        {
            QueryResult result = await _queryService.GetErasureStatusAsync(
                new QueryEnvelope(
                    tenantId,
                    "party",
                    partyId,
                    PartyDetailQueryTypes.GetErasureStatusQueryType,
                    "{}"u8.ToArray(),
                    "corr-query",
                    "operator",
                    entityId: partyId),
                token).ConfigureAwait(false);
            result.Success.ShouldBeTrue();
            return result.GetPayload().Deserialize<PartyErasureStatusRecord>(PartiesJsonOptions.Default);
        }

        public void Dispose() => Observability.Dispose();
    }

    private sealed record SubmittedCommand(
        string TenantId,
        string PartyId,
        string CommandType,
        object Payload,
        string PrincipalId);

    private sealed class ProjectingFakeCommandSubmitter(ReconcilerHarness harness) : IPartyErasureCommandSubmitter
    {
        private readonly Dictionary<string, Queue<PartyErasureCommandSubmissionResult>> _overrides = new(StringComparer.Ordinal);

        public List<SubmittedCommand> Submitted { get; } = [];

        public bool AreCredentialsConfigured { get; set; } = true;

        public Func<BeginPartyErasure, Task<PartyErasureCommandSubmissionResult>>? BeginTurn { get; set; }

        public Func<BeginPartyErasure, PartyErasureCommandSubmissionResult?>? BeginOverride { get; set; }

        public void EnqueueResult(string commandType, PartyErasureCommandSubmissionResult result)
        {
            if (!_overrides.TryGetValue(commandType, out Queue<PartyErasureCommandSubmissionResult>? queue))
            {
                queue = new Queue<PartyErasureCommandSubmissionResult>();
                _overrides[commandType] = queue;
            }

            queue.Enqueue(result);
        }

        public async Task<PartyErasureCommandSubmissionResult> SubmitAndAwaitAsync(
            string tenantId,
            string partyId,
            string commandType,
            object payload,
            string principalId,
            CancellationToken cancellationToken = default)
        {
            Submitted.Add(new SubmittedCommand(tenantId, partyId, commandType, payload, principalId));

            if (_overrides.TryGetValue(commandType, out Queue<PartyErasureCommandSubmissionResult>? queue) && queue.Count > 0)
            {
                return queue.Dequeue();
            }

            if (payload is BeginPartyErasure beginPayload && BeginOverride?.Invoke(beginPayload) is { } beginResult)
            {
                return beginResult;
            }

            if (payload is BeginPartyErasure start)
            {
                if (BeginTurn is not null)
                {
                    return await BeginTurn(start).ConfigureAwait(false);
                }

                if ((await harness.QueryErasureStatusAsync(tenantId, partyId, cancellationToken).ConfigureAwait(false))
                    ?.Status == nameof(ErasureStatus.ErasureInProgress))
                {
                    return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Completed);
                }
            }

            IEventPayload committed = payload switch
            {
                BeginPartyErasure begin => new PartyErasureStarted
                {
                    PartyId = begin.PartyId,
                    TenantId = begin.TenantId,
                    StartedAt = begin.StartedAt,
                },
                MarkPartyEncryptionKeyDeleted deleted => new PartyEncryptionKeyDeleted
                {
                    PartyId = deleted.PartyId,
                    TenantId = deleted.TenantId,
                    DeletedAt = deleted.DeletedAt,
                },
                MarkErasureVerified verified => new ErasureVerified
                {
                    PartyId = verified.PartyId,
                    TenantId = verified.TenantId,
                    VerifiedAt = verified.VerifiedAt,
                    VerificationReportId = verified.VerificationReportId,
                },
                CompletePartyErasure completed => new PartyErased
                {
                    PartyId = completed.PartyId,
                    TenantId = completed.TenantId,
                    ErasedAt = completed.ErasedAt,
                },
                _ => throw new InvalidOperationException($"Unexpected erasure command type: {commandType}"),
            };

            await harness.ProjectEventAsync(tenantId, partyId, committed, cancellationToken).ConfigureAwait(false);
            return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Completed);
        }
    }

    private sealed class FakeKeyManagementService(TimeProvider clock) : IPartyKeyManagementService
    {
        public int DeleteCallCount { get; private set; }

        public Func<Task>? OnDelete { get; set; }

        public Task<PartyKeyInfo> CreateKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<byte[]> GetKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<byte[]> GetKeyVersionAsync(string tenantId, string partyId, int version, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<PartyKeyInfo> RotateKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public async Task<ErasureCertificate> DeleteKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        {
            DeleteCallCount++;
            if (OnDelete is not null)
            {
                await OnDelete().ConfigureAwait(false);
            }

            return new ErasureCertificate
            {
                TenantId = tenantId,
                PartyId = partyId,
                Timestamp = clock.GetUtcNow(),
                KeyVersionsDestroyed = [1],
                VerificationStatus = ErasureVerificationStatus.Verified,
            };
        }
    }
}
