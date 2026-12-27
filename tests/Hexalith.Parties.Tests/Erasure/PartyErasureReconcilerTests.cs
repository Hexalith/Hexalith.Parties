using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Client.Queries;
using Hexalith.EventStore.Contracts.Events;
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

    [Fact]
    public async Task LeaseLostDuringKeyDestruction_StopsBeforeNextSideEffectAndNeverOverwritesCertificateAsync()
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
            ILoggerFactory? loggerFactory = null)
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
                NullLogger<PartyErasureOrchestrator>.Instance);

            Submitter = new ProjectingFakeCommandSubmitter(this);

            IOptionsMonitor<PartiesErasureWorkerOptions> optionsMonitor = Substitute.For<IOptionsMonitor<PartiesErasureWorkerOptions>>();
            optionsMonitor.CurrentValue.Returns(options);
            OptionsMonitor = optionsMonitor;

            Reconciler = new PartyErasureReconciler(
                WorklistStore,
                Submitter,
                orchestrator,
                RecordStore,
                ReadModelStore,
                readModelOptions,
                optionsMonitor,
                Observability,
                Clock,
                loggerFactory?.CreateLogger<PartyErasureReconciler>() ?? NullLogger<PartyErasureReconciler>.Instance);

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
