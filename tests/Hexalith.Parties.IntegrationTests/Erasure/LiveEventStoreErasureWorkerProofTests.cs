extern alias gateway;

using System.Globalization;
using System.Reflection;

using Dapr.Actors;
using Dapr.Actors.Runtime;

using Hexalith.EventStore.Server.Configuration;
using Hexalith.EventStore.Server.DomainServices;
using ServerEvents = Hexalith.EventStore.Server.Events;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Dapr.Client;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Routing;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.Server.Pipeline.Commands;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.ServiceDefaults.Routing;
using Hexalith.Parties.Authorization;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Queries;
using Hexalith.Parties.Contracts.Routing;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Erasure;
using Hexalith.Parties.HealthChecks;
using Hexalith.Parties.Projections.Erasure;
using Hexalith.Parties.Projections.Handlers;
using Hexalith.Parties.Projections.Models;
using Hexalith.Parties.Search;
using Hexalith.Parties.Security;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.IntegrationTests.Erasure;

/// <summary>
/// Gateway and worker component coverage with a test router and simulated redelivery. This exercises the real <c>EventStoreGateway</c> host
/// (<c>POST /api/v1/commands</c>, <c>POST /api/v1/commands/bound/workload</c>,
/// <c>GET /api/v1/commands/status/workload/{tenant}/{messageId}</c> with real <see cref="BoundWorkloadCommandProof"/>
/// and <c>DaprInternal</c> JWT workload assertions) and real <c>Hexalith.Parties</c> hosts
/// (<c>POST /process</c>, <c>POST /project/v2</c>, <c>POST /query</c>, and <see cref="PartyErasureReconcilerHostedService"/>)
/// across cancellation within grace period, mid-erasure host restart + lease expiry, and stale redelivery.
/// </summary>
[Collection("Non-parallel")]
public sealed class LiveEventStoreErasureWorkerProofTests
{
    private const string TenantId = "tenant-a";
    private const string JwtIssuer = "hexalith-dev";
    private const string JwtAudience = "hexalith-parties";
    private const string JwtSigningKey = "DevOnlySigningKey-AtLeast32Chars-MustBeSecure!";
    private const string AppChannelToken = "live-erasure-proof-dapr-channel-token";
    private static readonly JsonSerializerOptions s_webJsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task CancelWithinGracePeriod_ViaRealEventStoreGateway_NeverDeletesKeyAndRemainsReadableAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using LiveProofCluster cluster = new(
            gracePeriod: TimeSpan.FromMinutes(10),
            pollInterval: TimeSpan.FromMilliseconds(50),
            leaseDuration: TimeSpan.FromSeconds(2),
            maxBackoff: TimeSpan.FromMilliseconds(200));
        cluster.StartPartiesHost();

        string partyAId = UniqueIdHelper.GenerateSortableUniqueStringId();

        // 1. Create Party A via real EventStore gateway POST /api/v1/commands.
        await cluster.SubmitHumanCommandAsync(
            TenantId,
            partyAId,
            nameof(CreatePartyComposite),
            new CreatePartyComposite
            {
                PartyId = partyAId,
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Ada", LastName = "Lovelace" },
            },
            token);

        (await cluster.KeyStorage.KeyExistsAsync(TenantId, partyAId, token)).ShouldBeTrue();

        // 2. Submit EraseParty via real EventStore gateway.
        await cluster.SubmitHumanCommandAsync(
            TenantId,
            partyAId,
            nameof(EraseParty),
            new EraseParty { PartyId = partyAId, TenantId = TenantId },
            token);

        IPendingErasureWorklistStore worklist = cluster.ActivePartiesHost.Services.GetRequiredService<IPendingErasureWorklistStore>();
        (await worklist.GetTenantWorkItemsAsync(TenantId, token)).ShouldContain(item => item.PartyId == partyAId);

        // 3. Submit CancelPartyErasure within GracePeriod via real EventStore gateway.
        await cluster.SubmitHumanCommandAsync(
            TenantId,
            partyAId,
            nameof(CancelPartyErasure),
            new CancelPartyErasure { PartyId = partyAId, TenantId = TenantId },
            token);

        // Give reconciler a pass and confirm zero key deletions, Active status, readable detail, empty worklist.
        PartyErasureReconciler reconciler = cluster.ActivePartiesHost.Services.GetRequiredService<PartyErasureReconciler>();
        await reconciler.ProcessOnceAsync(token);

        cluster.KeyStorage.GetDeleteCallCount(TenantId, partyAId).ShouldBe(0);
        cluster.HasPendingProjectionRetry(TenantId, partyAId).ShouldBeFalse();
        (await cluster.KeyStorage.KeyExistsAsync(TenantId, partyAId, token)).ShouldBeTrue();
        (await worklist.GetTenantWorkItemsAsync(TenantId, token)).ShouldBeEmpty();
        (await worklist.GetActiveTenantsAsync(token)).ShouldBeEmpty();

        PartyDetail detail = await cluster.QueryPartyDetailAsync(TenantId, partyAId, token);
        detail.IsErased.ShouldBeFalse();
        detail.DisplayName.ShouldContain("Ada");

        PartyErasureStatusRecord status = await cluster.QueryErasureStatusAsync(TenantId, partyAId, token);
        status.Status.ShouldBe(nameof(ErasureStatus.Active));

        cluster.EventStoreState.ObservedCommands
            .Where(c => c.AggregateId == partyAId && c.UserId == PartiesErasureWorkerOptions.DefaultPrincipalId)
            .ShouldBeEmpty();
    }

    [Fact]
    public async Task SingleErasePartyCommand_ViaRealEventStoreGatewayAndHostRestart_ConvergesToErasedAndResistsStaleRedeliveryAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using LiveProofCluster cluster = new(
            gracePeriod: TimeSpan.Zero,
            pollInterval: TimeSpan.FromMilliseconds(50),
            leaseDuration: TimeSpan.FromSeconds(2),
            maxBackoff: TimeSpan.FromMilliseconds(150));

        // Keep the failure armed for the entire lifetime of host one.
        var failed = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        cluster.EventStoreState.OnPublishedFailure = failed;
        cluster.EventStoreState.ShouldFailCommandTransiently = command =>
            string.Equals(command.CommandType, nameof(MarkPartyEncryptionKeyDeleted), StringComparison.Ordinal);

        cluster.StartPartiesHost();

        string partyBId = UniqueIdHelper.GenerateSortableUniqueStringId();

        // 1. Create Party B via real EventStore gateway POST /api/v1/commands.
        await cluster.SubmitHumanCommandAsync(
            TenantId,
            partyBId,
            nameof(CreatePartyComposite),
            new CreatePartyComposite
            {
                PartyId = partyBId,
                Type = PartyType.Person,
                PersonDetails = new PersonDetails { FirstName = "Grace", LastName = "Hopper" },
            },
            token);

        (await cluster.KeyStorage.KeyExistsAsync(TenantId, partyBId, token)).ShouldBeTrue();
        (await cluster.QueryPartyDetailAsync(TenantId, partyBId, token)).DisplayName.ShouldContain("Grace");
        (await cluster.QueryPartyIndexAsync(TenantId, token)).Items.ShouldContain(i => i.Id == partyBId);
        (await cluster.QueryPartySearchAsync(TenantId, "Grace", token)).Items.ShouldContain(i => i.Party.Id == partyBId);

        // Confirm the persisted PartyCreated event payload in EventStore is encrypted (json+pdenc-v1).
        EventEnvelope createdEnvelope = cluster.EventStoreState.GetEvents(TenantId, "party", partyBId)
            .Single(e => e.Metadata.EventTypeName == typeof(PartyCreated).FullName);
        createdEnvelope.Metadata.SerializationFormat.ShouldBe("json+pdenc-v1");
        foreach (ServerEvents.EventEnvelope persisted in cluster.CreationBatch)
        {
            EventStorePayloadProtectionMetadataCarrier.Read(persisted.Extensions).State.ShouldBe(PayloadProtectionState.Protected);
            Encoding.UTF8.GetString(persisted.Payload).ShouldNotContain("Grace");
            Encoding.UTF8.GetString(persisted.Payload).ShouldNotContain("Hopper");
        }

        // 2. Submit ONLY ONE EraseParty command via real EventStore gateway.
        await cluster.SubmitHumanCommandAsync(
            TenantId,
            partyBId,
            nameof(EraseParty),
            new EraseParty { PartyId = partyBId, TenantId = TenantId },
            token);

        // 3. Wait for Host #1's REAL PartyErasureReconcilerHostedService to drive BeginPartyErasure through
        //    real POST /api/v1/commands/bound/workload, destroy the key, persist the verified certificate,
        //    and hit the injected transient MarkPartyEncryptionKeyDeleted failure.
        string failedId = await failed.Task.WaitAsync(TimeSpan.FromSeconds(15), token);
        (await cluster.EventStoreState.ReadStatusAsync(TenantId, failedId, token)).ShouldNotBeNull()
            .Status.ShouldBe(CommandStatus.PublishFailed);
        ErasureCertificate original = (await cluster.RecordStore.GetCertificateAsync(TenantId, partyBId, token)).ShouldNotBeNull();
        original.KeyVersionsDestroyed.ShouldNotBeEmpty();
        var worklist = cluster.ActivePartiesHost.Services.GetRequiredService<IPendingErasureWorklistStore>();
        PendingErasureWorkItem checkpoint = (await worklist.GetTenantWorkItemsAsync(TenantId, token)).ShouldHaveSingleItem();
        checkpoint.Status.ShouldBe(ErasureStatus.ErasureInProgress);
        checkpoint.LeaseOwner.ShouldNotBeNullOrWhiteSpace();
        cluster.StopPartiesHost();
        cluster.EventStoreState.GetEvents(TenantId, "party", partyBId).Last().Metadata.EventTypeName
            .ShouldBe(typeof(PartyErasureStarted).FullName);
        cluster.EventStoreState.ShouldFailCommandTransiently = null;
        cluster.EventStoreState.OnPublishedFailure = null;
        DateTimeOffset expiry = checkpoint.LeaseExpiresAt!.Value;
        var clock = new LeaseClock(expiry.AddTicks(-1));
        cluster.EventStoreState.WorkerClock = clock;
        cluster.StartPartiesHost();
        // Host two must observe the old lease before it can take over.
        await WaitUntilAsync(() => Task.FromResult(cluster.ActivePartiesHost.Services
            .GetRequiredService<PartyErasureObservability>().Snapshot.PendingCount == 1), TimeSpan.FromSeconds(10), token);
        clock.GetUtcNow().ShouldBeLessThan(expiry);
        cluster.EventStoreState.ObservedCommands.Count(c => c.CommandType == nameof(MarkPartyEncryptionKeyDeleted)).ShouldBe(1);
        await AssertColdReadBlockerAsync(cluster, partyBId, token);
        clock.AdvanceTo(expiry);

        // 4. Host #2's REAL PartyErasureReconcilerHostedService automatically takes over the expired lease,
        //    reuses the persisted verified certificate (no second DeleteKeyAsync!), drives MarkPartyEncryptionKeyDeleted,
        //    cleans read models, persists the Complete verification report, and commits MarkErasureVerified + CompletePartyErasure.
        await WaitUntilAsync(
            async () =>
            {
                IReadOnlyList<EventEnvelope> events = cluster.EventStoreState.GetEvents(TenantId, "party", partyBId);
                bool erasedCommitted = events.Any(e => e.Metadata.EventTypeName == typeof(PartyErased).FullName);
                if (!erasedCommitted)
                {
                    return false;
                }

                IPendingErasureWorklistStore host2Worklist = cluster.ActivePartiesHost.Services.GetRequiredService<IPendingErasureWorklistStore>();
                return (await host2Worklist.GetTenantWorkItemsAsync(TenantId, token).ConfigureAwait(false)).Count == 0
                    && !cluster.HasPendingProjectionRetry(TenantId, partyBId);
            },
            TimeSpan.FromSeconds(20),
            token);

        // 5. Assert component convergence across EventStore stream, KMS, records, projections, search, and worklist.
        IReadOnlyList<EventEnvelope> finalEvents = cluster.EventStoreState.GetEvents(TenantId, "party", partyBId);
        finalEvents.Select(static e => e.Metadata.EventTypeName).ShouldBe(
        [
            typeof(PartyCreated).FullName,
            typeof(PartyDisplayNameDerived).FullName,
            typeof(ErasePartyRequested).FullName,
            typeof(PartyErasureStarted).FullName,
            typeof(PartyEncryptionKeyDeleted).FullName,
            typeof(ErasureVerified).FullName,
            typeof(PartyErased).FullName,
        ]);

        // All 4 automated lifecycle commands ran through real bound-workload endpoints as parties-erasure-worker.
        LiveEventStoreState.ObservedGatewayCommand[] workerCommands =
        [
            .. cluster.EventStoreState.ObservedCommands
                .Where(c => c.AggregateId == partyBId && c.UserId == PartiesErasureWorkerOptions.DefaultPrincipalId),
        ];
        workerCommands.Select(static c => c.CommandType).ShouldContain(nameof(BeginPartyErasure));
        string[] attempts = [.. workerCommands.Where(static c => c.CommandType == nameof(MarkPartyEncryptionKeyDeleted))
            .Select(static c => c.MessageId).Distinct()];
        attempts.Length.ShouldBe(2);
        attempts[0].ShouldBe(failedId);
        attempts[1].ShouldNotBe(failedId);
        workerCommands.Single(c => c.MessageId == attempts[1]).ObservedAt
            .ShouldBeGreaterThanOrEqualTo(checkpoint.LeaseExpiresAt.Value);
        workerCommands.Select(static c => c.CommandType).ShouldContain(nameof(MarkErasureVerified));
        workerCommands.Select(static c => c.CommandType).ShouldContain(nameof(CompletePartyErasure));

        // Encryption key was destroyed exactly once (cert reused across Host #1 -> Host #2 restart) and ciphertext can no longer decrypt.
        cluster.KeyStorage.GetDeleteCallCount(TenantId, partyBId).ShouldBe(1);
        (await cluster.KeyStorage.KeyExistsAsync(TenantId, partyBId, token)).ShouldBeFalse();
        IEventPayloadProtectionService protection = cluster.ActivePartiesHost.Services.GetRequiredService<IEventPayloadProtectionService>();
        _ = await Should.ThrowAsync<Exception>(() => protection.UnprotectEventPayloadAsync(
            new AggregateIdentity(TenantId, "party", partyBId),
            createdEnvelope.Metadata.EventTypeName,
            createdEnvelope.Payload,
            createdEnvelope.Metadata.SerializationFormat,
            token));

        // Persisted verified certificate and Complete verification report.
        ErasureCertificate? certificate = await cluster.RecordStore.GetCertificateAsync(TenantId, partyBId, token);
        certificate.ShouldNotBeNull().VerificationStatus.ShouldBe(ErasureVerificationStatus.Verified);
        certificate.Timestamp.ShouldBe(original.Timestamp);
        certificate.KeyVersionsDestroyed.ShouldBe(original.KeyVersionsDestroyed);
        ErasureVerificationReport? report = await cluster.RecordStore.GetVerificationReportAsync(TenantId, partyBId, token);
        report.ShouldNotBeNull().OverallStatus.ShouldBe(ErasureVerificationOverallStatus.Complete);

        // Redacted PartyDetail tombstone, Erased status, removed from PartyIndex and PartySearch.
        // The persisted PartyDetail is a redacted, PII-free tombstone; GetParty fails closed for erased parties.
        PartyDetailSdkReadModel persistedDetail = (await cluster.ReadPersistedDetailAsync(TenantId, partyBId, token)).ShouldNotBeNull();
        PartyDetail erasedDetail = persistedDetail.Detail.ShouldNotBeNull();
        erasedDetail.IsErased.ShouldBeTrue();
        string persistedDetailJson = JsonSerializer.Serialize(persistedDetail, PartiesJsonOptions.Default);
        persistedDetailJson.ShouldNotContain("Grace");
        persistedDetailJson.ShouldNotContain("Hopper");
        (await cluster.TryQueryPartyDetailAsync(TenantId, partyBId, token)).Success.ShouldBeFalse();
        (await cluster.QueryErasureStatusAsync(TenantId, partyBId, token)).Status.ShouldBe(nameof(ErasureStatus.Erased));
        (await cluster.QueryPartyIndexAsync(TenantId, token)).Items.ShouldNotContain(i => i.Id == partyBId);
        (await cluster.QueryPartySearchAsync(TenantId, "Grace", token)).Items.ShouldNotContain(i => i.Party.Id == partyBId);

        IPendingErasureWorklistStore finalWorklist = cluster.ActivePartiesHost.Services.GetRequiredService<IPendingErasureWorklistStore>();
        cluster.HasPendingProjectionRetry(TenantId, partyBId).ShouldBeFalse();
        (await finalWorklist.GetTenantWorkItemsAsync(TenantId, token)).ShouldBeEmpty();
        (await finalWorklist.GetActiveTenantsAsync(token)).ShouldBeEmpty();

        // 6. Stale duplicate /project/v2 redelivery of ErasePartyRequested after PartyErased must NEVER resurrect worklist or detail.
        EventEnvelope requestedEnvelope = finalEvents.Single(e => e.Metadata.EventTypeName == typeof(ErasePartyRequested).FullName);
        ProjectionDispatchResponse redelivery = await cluster.RedeliverProjectV2Async(TenantId, partyBId, [requestedEnvelope], token);
        redelivery.Outcomes.ShouldAllBe(o => o.Status == ProjectionDispatchStatus.AlreadyCompleted);

        (await finalWorklist.GetTenantWorkItemsAsync(TenantId, token)).ShouldBeEmpty();
        (await finalWorklist.GetActiveTenantsAsync(token)).ShouldBeEmpty();
        (await cluster.ReadPersistedDetailAsync(TenantId, partyBId, token)).ShouldNotBeNull().Detail.ShouldNotBeNull().IsErased.ShouldBeTrue();
        (await cluster.TryQueryPartyDetailAsync(TenantId, partyBId, token)).Success.ShouldBeFalse();
        (await cluster.QueryPartyIndexAsync(TenantId, token)).Items.ShouldNotContain(i => i.Id == partyBId);
    }

    // Characterize the pinned server boundary separately from the bridge's redacted
    // redelivery. These internal methods have no public entry point outside the actor.
    private static async Task AssertColdReadBlockerAsync(LiveProofCluster cluster, string partyId, CancellationToken token)
    {
        var identity = new AggregateIdentity(TenantId, "party", partyId);
        var protection = cluster.ActivePartiesHost.Services.GetRequiredService<IEventPayloadProtectionService>();
        var host = ActorHost.CreateForTest<AggregateActor>(new ActorTestOptions { ActorId = new ActorId(identity.ActorId) });
        var actor = new AggregateActor(host, NullLogger<AggregateActor>.Instance, Substitute.For<IDomainServiceInvoker>(),
            Substitute.For<ServerEvents.ISnapshotManager>(), protection, cluster.EventStoreState,
            Substitute.For<ServerEvents.IEventPublisher>(), Options.Create(new EventDrainOptions()),
            Options.Create(new BackpressureOptions()), Substitute.For<ServerEvents.IDeadLetterPublisher>());
        var read = typeof(AggregateActor).GetMethod("EnsureEventsReadableForDomainAsync", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var error = await Should.ThrowAsync<ServerEvents.ProtectedDataUnreadableException>(() =>
            (Task)read.Invoke(actor, [identity, cluster.CreationBatch, token])!).ConfigureAwait(false);
        error.Reason.ShouldBe(UnreadableProtectedDataReason.KeyInvalidatedOrDeleted);
        error.SequenceNumber.ShouldBe(1);

        Type builder = typeof(AggregateActor).Assembly.GetType("Hexalith.EventStore.Server.Projections.ProjectionEventWireBuilder", true)!;
        var build = (Task)builder.GetMethod("BuildAsync")!.Invoke(null, [protection, identity, cluster.CreationBatch, token])!;
        await build.ConfigureAwait(false);
        object result = build.GetType().GetProperty("Result")!.GetValue(build)!;
        result.GetType().GetProperty("UnreadableReason")!.GetValue(result).ShouldBe(UnreadableProtectedDataReason.KeyInvalidatedOrDeleted);
        result.GetType().GetProperty("Events")!.GetValue(result).ShouldBeNull();
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> predicate, TimeSpan timeout, CancellationToken token)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (await predicate().ConfigureAwait(false))
            {
                return;
            }

            await Task.Delay(50, token).ConfigureAwait(false);
        }

        (await predicate().ConfigureAwait(false)).ShouldBeTrue($"Timed out after {timeout.TotalSeconds:0.#}s waiting for live erasure convergence.");
    }

    private sealed class LeaseClock(DateTimeOffset initial) : TimeProvider
    {
        private long _ticks = initial.UtcTicks;
        public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);
        public void AdvanceTo(DateTimeOffset value) => Interlocked.Exchange(ref _ticks, value.UtcTicks);
    }

    private sealed class LiveProofCluster : IDisposable
    {
        private readonly string _rsaPrivateKeyPkcs8Base64;
        private readonly string _rsaPublicKeySpkiBase64;
        private readonly TimeSpan _gracePeriod;
        private readonly TimeSpan _pollInterval;
        private readonly TimeSpan _leaseDuration;
        private readonly TimeSpan _maxBackoff;
        private readonly CommittedRouteCatalogSnapshot _catalogSnapshot;
        private readonly string _projectionCatalogFingerprint;
        private readonly IRouteCatalogAuthority _catalogAuthority;
        private readonly LiveGatewayFactory _gatewayFactory;
        private LivePartiesFactory? _partiesFactory;

        public LiveProofCluster(
            TimeSpan gracePeriod,
            TimeSpan pollInterval,
            TimeSpan leaseDuration,
            TimeSpan maxBackoff)
        {
            _gracePeriod = gracePeriod;
            _pollInterval = pollInterval;
            _leaseDuration = leaseDuration;
            _maxBackoff = maxBackoff;

            using (RSA rsa = RSA.Create(2048))
            {
                _rsaPrivateKeyPkcs8Base64 = Convert.ToBase64String(rsa.ExportPkcs8PrivateKey());
                _rsaPublicKeySpkiBase64 = Convert.ToBase64String(rsa.ExportSubjectPublicKeyInfo());
            }

            ProjectionDispatchRoute[] projectionRoutes =
            [
                new ProjectionDispatchRoute("party", PartyProjectionNames.Detail),
                new ProjectionDispatchRoute("party", PartyProjectionNames.Index),
            ];
            _projectionCatalogFingerprint = ProjectionRouteCatalogFingerprint.Compute(
                "parties",
                "v1",
                projectionRoutes,
                projectionRoutes);
            _catalogSnapshot = BuildPartiesCatalogSnapshot(_projectionCatalogFingerprint);
            _catalogAuthority = CreateCatalogAuthority(_catalogSnapshot);

            ReadModelStore = new LiveErasureReadModelStore();
            RecordStore = new LiveErasureRecordStore();
            KeyStorage = new LiveKeyStorageBackend();
            EventStoreState = new LiveEventStoreState();

            _gatewayFactory = new LiveGatewayFactory(
                _rsaPublicKeySpkiBase64,
                _catalogAuthority,
                EventStoreState,
                new LivePartiesDomainCommandRouter(this));
            _ = _gatewayFactory.Server;
        }

        public LiveErasureReadModelStore ReadModelStore { get; }

        public LiveErasureRecordStore RecordStore { get; }

        public LiveKeyStorageBackend KeyStorage { get; }

        public LiveEventStoreState EventStoreState { get; }

        public IReadOnlyList<ServerEvents.EventEnvelope> CreationBatch { get; set; } = [];

        public LivePartiesFactory? TryGetActivePartiesHost() => _partiesFactory;

        public LivePartiesFactory ActivePartiesHost
            => _partiesFactory ?? throw new InvalidOperationException("No active Parties host.");

        public CommittedRouteCatalogSnapshot CatalogSnapshot => _catalogSnapshot;

        public string ProjectionCatalogFingerprint => _projectionCatalogFingerprint;

        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> _pendingProjectionRetries = new(StringComparer.Ordinal);

        public void RecordProjectionDelivery(string tenantId, string partyId, bool terminal)
        {
            string key = $"{tenantId}:{partyId}";
            if (terminal)
            {
                _ = _pendingProjectionRetries.TryRemove(key, out _);
            }
            else
            {
                _pendingProjectionRetries[key] = true;
            }
        }

        public bool HasPendingProjectionRetry(string tenantId, string partyId)
            => _pendingProjectionRetries.ContainsKey($"{tenantId}:{partyId}");

        public void StartPartiesHost()
        {
            StopPartiesHost();
            var factory = new LivePartiesFactory(
                _rsaPrivateKeyPkcs8Base64,
                _gracePeriod,
                _pollInterval,
                _leaseDuration,
                _maxBackoff,
                EventStoreState.WorkerClock,
                _catalogAuthority,
                _projectionCatalogFingerprint,
                ReadModelStore,
                RecordStore,
                KeyStorage,
                () => _gatewayFactory.Server.CreateHandler(),
                _gatewayFactory.Server.BaseAddress);
            // Complete TestServer initialization before exposing ActivePartiesHost to gateway callbacks.
            _ = factory.Server;
            _partiesFactory = factory;
        }

        public void StopPartiesHost()
        {
            _partiesFactory?.Dispose();
            _partiesFactory = null;
        }

        public async Task SubmitHumanCommandAsync(
            string tenantId,
            string partyId,
            string commandType,
            object payload,
            CancellationToken cancellationToken)
        {
            using HttpClient client = _gatewayFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateHumanJwt(tenantId));
            string messageId = UniqueIdHelper.GenerateSortableUniqueStringId();
            var request = new SubmitCommandRequest(
                MessageId: messageId,
                Tenant: tenantId,
                Domain: "party",
                AggregateId: partyId,
                CommandType: commandType,
                Payload: JsonSerializer.SerializeToElement(payload, PartiesJsonOptions.Default),
                CorrelationId: messageId);

            using HttpResponseMessage response = await client
                .PostAsJsonAsync("/api/v1/commands", request, s_webJsonOptions, cancellationToken)
                .ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            response.StatusCode.ShouldBe(HttpStatusCode.Accepted, $"Command {commandType} failed ({(int)response.StatusCode}): {body}");
        }

        public async Task<PartyDetailSdkReadModel?> ReadPersistedDetailAsync(string tenantId, string partyId, CancellationToken cancellationToken)
            => (await ReadModelStore
                .GetAsync<PartyDetailSdkReadModel>("statestore", PartySdkReadModelAddresses.Detail(tenantId, partyId), cancellationToken)
                .ConfigureAwait(false)).Value;

        public Task<QueryResult> TryQueryPartyDetailAsync(string tenantId, string partyId, CancellationToken cancellationToken)
            => SendQueryToActivePartiesAsync(
                new QueryEnvelope(
                    tenantId,
                    "party",
                    partyId,
                    "GetParty",
                    "{}"u8.ToArray(),
                    UniqueIdHelper.GenerateSortableUniqueStringId(),
                    "operator",
                    entityId: partyId),
                cancellationToken);

        public async Task<PartyDetail> QueryPartyDetailAsync(string tenantId, string partyId, CancellationToken cancellationToken)
        {
            QueryResult result = await SendQueryToActivePartiesAsync(
                new QueryEnvelope(
                    tenantId,
                    "party",
                    partyId,
                    "GetParty",
                    "{}"u8.ToArray(),
                    UniqueIdHelper.GenerateSortableUniqueStringId(),
                    "operator",
                    entityId: partyId),
                cancellationToken).ConfigureAwait(false);
            result.Success.ShouldBeTrue();
            return result.GetPayload().Deserialize<PartyDetail>(PartiesJsonOptions.Default)!;
        }

        public async Task<PartyErasureStatusRecord> QueryErasureStatusAsync(string tenantId, string partyId, CancellationToken cancellationToken)
        {
            QueryResult result = await SendQueryToActivePartiesAsync(
                new QueryEnvelope(
                    tenantId,
                    "party",
                    partyId,
                    "GetErasureStatus",
                    "{}"u8.ToArray(),
                    UniqueIdHelper.GenerateSortableUniqueStringId(),
                    "operator",
                    entityId: partyId),
                cancellationToken).ConfigureAwait(false);
            result.Success.ShouldBeTrue();
            return result.GetPayload().Deserialize<PartyErasureStatusRecord>(PartiesJsonOptions.Default)!;
        }

        public async Task<PagedResult<PartyIndexEntry>> QueryPartyIndexAsync(string tenantId, CancellationToken cancellationToken)
        {
            QueryResult result = await SendQueryToActivePartiesAsync(
                new QueryEnvelope(
                    tenantId,
                    "party",
                    "parties",
                    "PartyIndex",
                    JsonSerializer.SerializeToUtf8Bytes(new { page = 1, pageSize = 50 }, PartiesJsonOptions.Default),
                    UniqueIdHelper.GenerateSortableUniqueStringId(),
                    "operator"),
                cancellationToken).ConfigureAwait(false);
            result.Success.ShouldBeTrue();
            return result.GetPayload().Deserialize<PagedResult<PartyIndexEntry>>(PartiesJsonOptions.Default)!;
        }

        public async Task<PagedResult<PartySearchResult>> QueryPartySearchAsync(string tenantId, string searchText, CancellationToken cancellationToken)
        {
            QueryResult result = await SendQueryToActivePartiesAsync(
                new QueryEnvelope(
                    tenantId,
                    "party",
                    "parties",
                    "PartySearch",
                    JsonSerializer.SerializeToUtf8Bytes(new { query = searchText, page = 1, pageSize = 50 }, PartiesJsonOptions.Default),
                    UniqueIdHelper.GenerateSortableUniqueStringId(),
                    "operator"),
                cancellationToken).ConfigureAwait(false);
            result.Success.ShouldBeTrue();
            return result.GetPayload().Deserialize<PagedResult<PartySearchResult>>(PartiesJsonOptions.Default)!;
        }

        public async Task<ProjectionDispatchResponse> RedeliverProjectV2Async(
            string tenantId,
            string partyId,
            IReadOnlyList<EventEnvelope> events,
            CancellationToken cancellationToken)
        {
            ProjectionEventDto[] dtos = [.. events.Select(e => new ProjectionEventDto(
                e.Metadata.EventTypeName,
                e.Payload,
                e.Metadata.SerializationFormat,
                e.Metadata.SequenceNumber,
                e.Metadata.Timestamp,
                e.Metadata.CorrelationId))];
            var dispatchRequest = new ProjectionDispatchRequest(
                new ProjectionRequest(tenantId, "party", partyId, dtos),
                [PartyProjectionNames.Detail, PartyProjectionNames.Index],
                $"redeliver-{UniqueIdHelper.GenerateSortableUniqueStringId()}",
                _projectionCatalogFingerprint);

            using HttpRequestMessage httpRequest = await CreateEventStoreToPartiesRequestAsync(
                "/project/v2",
                EventStoreWorkloadOperations.DomainServiceProject,
                dispatchRequest,
                cancellationToken).ConfigureAwait(false);
            using HttpClient partiesClient = ActivePartiesHost.CreateClient();
            using HttpResponseMessage response = await partiesClient.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, $"POST /project/v2 failed: {body}");
            return JsonSerializer.Deserialize<ProjectionDispatchResponse>(body, PartiesJsonOptions.Default)!;
        }

        public async Task<HttpRequestMessage> CreateEventStoreToPartiesRequestAsync<TPayload>(
            string path,
            string workloadOperation,
            TPayload body,
            CancellationToken cancellationToken)
        {
            IWorkloadAssertionIssuer issuer = _gatewayFactory.Services.GetRequiredService<IWorkloadAssertionIssuer>();
            string? assertion = await issuer
                .IssueAsync(new WorkloadAssertionRequest("parties", workloadOperation), cancellationToken)
                .ConfigureAwait(false);
            assertion.ShouldNotBeNullOrWhiteSpace();

            var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = JsonContent.Create(body, options: PartiesJsonOptions.Default),
            };
            request.Headers.TryAddWithoutValidation("X-Hexalith-Workload-Assertion", assertion);
            request.Headers.TryAddWithoutValidation("dapr-api-token", AppChannelToken);
            request.Headers.TryAddWithoutValidation("dapr-caller-app-id", "eventstore");
            request.Headers.TryAddWithoutValidation("X-Hexalith-Route-Catalog-Root", _catalogSnapshot.RootDigest);
            request.Headers.TryAddWithoutValidation("X-Hexalith-Route-Catalog-Epoch", _catalogSnapshot.Epoch.ToString(CultureInfo.InvariantCulture));
            return request;
        }

        private async Task<QueryResult> SendQueryToActivePartiesAsync(QueryEnvelope envelope, CancellationToken cancellationToken)
        {
            using HttpRequestMessage request = await CreateEventStoreToPartiesRequestAsync(
                "/query",
                EventStoreWorkloadOperations.DomainServiceQuery,
                envelope,
                cancellationToken).ConfigureAwait(false);
            using HttpClient partiesClient = ActivePartiesHost.CreateClient();
            using HttpResponseMessage response = await partiesClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, $"POST /query ({envelope.QueryType}) failed: {body}");
            return JsonSerializer.Deserialize<QueryResult>(body, PartiesJsonOptions.Default)!;
        }

        public void Dispose()
        {
            StopPartiesHost();
            _gatewayFactory.Dispose();
        }

        private static string CreateHumanJwt(string tenantId)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSigningKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            Claim[] claims =
            [
                new(PartiesClaimTypes.Subject, "live-proof-operator"),
                new(PartiesClaimTypes.EventStoreTenant, tenantId),
                new("eventstore:domain", "party"),
                new("eventstore:permission", "commands:*"),
            ];
            var token = new JwtSecurityToken(
                issuer: JwtIssuer,
                audience: JwtAudience,
                claims: claims,
                notBefore: DateTime.UtcNow.AddMinutes(-1),
                expires: DateTime.UtcNow.AddMinutes(30),
                signingCredentials: credentials);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static CommittedRouteCatalogSnapshot BuildPartiesCatalogSnapshot(string projectionFingerprint)
        {
            IReadOnlyList<RouteContractDeclaration> declarations = PartiesCatalogDeclarations.Routes;
            RouteCatalogEntry[] entries =
            [
                .. declarations.Select(declaration => new RouteCatalogEntry(
                    declaration.RouteId,
                    1,
                    RouteCatalogCodec.ComputeDeclarationDigest(declaration),
                    "parties",
                    PartiesCatalogDeclarations.ReceiverMethods[declaration.RouteId],
                    "v1",
                    declaration.CredentialKind,
                    declaration.Operation,
                    false,
                    TenantId)),
            ];
            IdempotencyCatalogEntry[] idempotency =
            [
                .. PartiesCatalogDeclarations.Commands.Select(cmd =>
                {
                    var raw = new IdempotencyCatalogEntry(
                        cmd.Route.RouteId,
                        1,
                        cmd.Route.Domain,
                        cmd.Route.MessageType!,
                        cmd.AdapterId,
                        cmd.OperationId,
                        cmd.PolicyVersion,
                        cmd.DescriptorSchema,
                        RouteCatalogCodec.ComputeDescriptorDigest(cmd.DescriptorSchema),
                        cmd.RetentionTier == IdempotencyReplayRetentionTier.Mutation ? "mutation" : "commit",
                        "gen-1",
                        ["gen-1"],
                        "secretstore",
                        "idempotency-digest-key",
                        "map-1",
                        [new DigestKeyMapReference("gen-1", "key-1")],
                        "eventstore",
                        string.Empty);
                    return raw with { ContentDigest = RouteCatalogCodec.ComputeIdempotencyEntryDigest(raw) };
                }),
            ];
            RouteCatalogEnvelope catalog = RouteCatalogCodec.Seal(new RouteCatalogEnvelope(
                2,
                1,
                "Development",
                false,
                declarations,
                entries,
                idempotency,
                string.Empty,
                string.Empty));
            string rootDigest = RouteCatalogCodec.ComputeRootDigest(catalog);
            return new CommittedRouteCatalogSnapshot(
                RouteCatalogCodec.Encode(catalog),
                rootDigest,
                1,
                auxiliaryOperations:
                [
                    new RouteCatalogAuxiliaryOperation(
                        "eventstore",
                        "api/v1/commands/bound/workload",
                        EventStoreWorkloadOperations.GatewayCommandSubmit,
                        "party"),
                    new RouteCatalogAuxiliaryOperation(
                        "eventstore",
                        "api/v1/commands/status/workload/{tenant}/{messageId}",
                        EventStoreWorkloadOperations.GatewayCommandStatus,
                        "party")
                    {
                        Http = new RouteCatalogHttpTransport("eventstore", "GET", "v1"),
                    },
                ],
                projectionCapabilities:
                [
                    new RouteCatalogProjectionCapability(
                        "parties",
                        "party",
                        "v1",
                        projectionFingerprint,
                        [PartyProjectionNames.Detail, PartyProjectionNames.Index]),
                ]);
        }

        private static IRouteCatalogAuthority CreateCatalogAuthority(CommittedRouteCatalogSnapshot snapshot)
        {
            IRouteCatalogAuthority authority = Substitute.For<IRouteCatalogAuthority>();
            authority.AcquireAsync(Arg.Any<CancellationToken>())
                .Returns(_ => new RouteCatalogDispatchLease(snapshot, () => Task.CompletedTask));
            authority.ReadbackAsync(Arg.Any<CancellationToken>())
                .Returns(new RouteCatalogGenerationReadback(1, 1, snapshot.RootDigest, snapshot.RootDigest, snapshot.RootDigest, "Development", [], true));
            return authority;
        }
    }

    private sealed class LivePartiesDomainCommandRouter(LiveProofCluster cluster) : ICommandRouter
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> _aggregateLocks = new(StringComparer.Ordinal);

        public Task<CommandProcessingResult> RouteFencedCommandAsync(
            SubmitCommand command,
            IdempotencyExecutionContext executionContext,
            CancellationToken cancellationToken = default)
            => RouteCommandAsync(command, cancellationToken);

        public Task<IdempotencyCheckResult> ReconcileFencedCommandAsync(
            SubmitCommand command,
            IdempotencyExecutionContext executionContext,
            CancellationToken cancellationToken = default)
            => Task.FromResult(new IdempotencyCheckResult(IdempotencyCheckOutcome.Miss, null));

        public async Task<CommandProcessingResult> RouteCommandAsync(
            SubmitCommand command,
            CancellationToken cancellationToken = default)
        {
            SemaphoreSlim aggregateLock = _aggregateLocks.GetOrAdd(
                $"{command.Tenant}:{command.Domain}:{command.AggregateId}",
                static _ => new SemaphoreSlim(1, 1));
            await aggregateLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                return await RouteCommandTurnAsync(command, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _ = aggregateLock.Release();
            }
        }

        private async Task<CommandProcessingResult> RouteCommandTurnAsync(
            SubmitCommand command,
            CancellationToken cancellationToken)
        {
            cluster.EventStoreState.RecordObservedCommand(command);

            if (cluster.TryGetActivePartiesHost() is not { } partiesHost
                || cluster.EventStoreState.ShouldFailCommandTransiently?.Invoke(command) == true)
            {
                await cluster.EventStoreState.WriteStatusAsync(
                    command.Tenant,
                    command.MessageId,
                    new CommandStatusRecord(
                        CommandStatus.PublishFailed,
                        DateTimeOffset.UtcNow,
                        command.AggregateId,
                        0,
                        null,
                        "InjectedTransientFailure",
                        null,
                        command.MessageId,
                        command.CorrelationId)
                    {
                        Domain = command.Domain,
                    },
                    cancellationToken).ConfigureAwait(false);
                if (cluster.EventStoreState.OnPublishedFailure is { } failure)
                {
                    // Hold the response until shutdown. The worker cannot see a retryable
                    // result, release its lease, or submit another attempt on host one.
                    failure.TrySetResult(command.MessageId);
                    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
                }

                return new CommandProcessingResult(
                    Accepted: false,
                    ErrorMessage: "InjectedTransientFailure",
                    CorrelationId: command.CorrelationId,
                    FailureReason: "InjectedTransientFailure");
            }

            IReadOnlyList<EventEnvelope> existing = cluster.EventStoreState.GetEvents(command.Tenant, command.Domain, command.AggregateId);
            object? currentState = existing.Count == 0
                ? null
                : new DomainServiceCurrentState(null, existing, 0, existing.Count);

            var envelope = new CommandEnvelope(
                command.MessageId,
                command.Tenant,
                command.Domain,
                command.AggregateId,
                command.CommandType,
                command.Payload,
                command.CorrelationId,
                command.MessageId,
                command.UserId,
                command.Extensions);
            var processRequest = new DomainServiceRequest(envelope, currentState);

            using HttpRequestMessage httpRequest = await cluster.CreateEventStoreToPartiesRequestAsync(
                "/process",
                EventStoreWorkloadOperations.DomainServiceProcess,
                processRequest,
                cancellationToken).ConfigureAwait(false);
            using HttpClient partiesClient = partiesHost.CreateClient();
            using HttpResponseMessage response = await partiesClient.SendAsync(httpRequest, cancellationToken).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            response.StatusCode.ShouldBe(HttpStatusCode.OK, $"POST /process ({command.CommandType}) failed ({(int)response.StatusCode}): {body}");

            DomainServiceWireResult wireResult = JsonSerializer.Deserialize<DomainServiceWireResult>(body, PartiesJsonOptions.Default)!;
            if (wireResult.IsRejection)
            {
                string rejectionType = wireResult.Events.FirstOrDefault()?.EventTypeName ?? "DomainRejection";
                await cluster.EventStoreState.WriteStatusAsync(
                    command.Tenant,
                    command.MessageId,
                    new CommandStatusRecord(
                        CommandStatus.Rejected,
                        DateTimeOffset.UtcNow,
                        command.AggregateId,
                        0,
                        rejectionType,
                        null,
                        null,
                        command.MessageId,
                        command.CorrelationId)
                    {
                        Domain = command.Domain,
                    },
                    cancellationToken).ConfigureAwait(false);
                return new CommandProcessingResult(
                    Accepted: false,
                    ErrorMessage: rejectionType,
                    CorrelationId: command.CorrelationId,
                    RejectionEventType: rejectionType);
            }

            IReadOnlyList<EventEnvelope> committed = [];
            if (wireResult.Events.Count > 0)
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;
                IEventPayloadProtectionService protection = partiesHost.Services.GetRequiredService<IEventPayloadProtectionService>();
                var identity = new AggregateIdentity(command.Tenant, command.Domain, command.AggregateId);
                List<Func<long, long, EventEnvelope>> factories = new(wireResult.Events.Count);
                // Use the packaged invoker conversion and EventPersister. Only actor storage
                // is substituted. Capture the exact envelopes staged by the real writer.
                var manager = Substitute.For<IActorStateManager>();
                var metadata = new ServerEvents.AggregateMetadata(existing.Count, now, null);
                manager.TryGetStateAsync<ServerEvents.AggregateMetadata>(identity.MetadataKey, cancellationToken)
                    .Returns(new ConditionalValue<ServerEvents.AggregateMetadata>(existing.Count > 0, metadata));
                var persister = new ServerEvents.EventPersister(manager,
                    NullLogger<ServerEvents.EventPersister>.Instance, protection);
                var convert = typeof(DaprDomainServiceInvoker).GetMethod("ToDomainResult",
                    BindingFlags.Static | BindingFlags.NonPublic)!.CreateDelegate<Func<DomainServiceWireResult, DomainResult>>();
                ServerEvents.EventPersistResult written = await persister.PersistEventsAsync(
                    identity, "Party", envelope, convert(wireResult), "v1", cancellationToken).ConfigureAwait(false);
                if (existing.Count == 0)
                {
                    cluster.CreationBatch = written.PersistedEnvelopes;
                }

                foreach (ServerEvents.EventEnvelope stored in written.PersistedEnvelopes)
                {
                    await manager.Received().SetStateAsync(Arg.Any<string>(), stored, cancellationToken).ConfigureAwait(false);
                    string eventTypeName = stored.EventTypeName;
                    byte[] persistedPayload = stored.Payload;
                    string persistedFormat = stored.SerializationFormat;
                    factories.Add((sequence, globalPosition) => new EventEnvelope(
                        new EventMetadata(
                            UniqueIdHelper.GenerateSortableUniqueStringId(),
                            command.AggregateId,
                            "Party",
                            command.Tenant,
                            command.Domain,
                            sequence,
                            globalPosition,
                            now,
                            command.CorrelationId,
                            command.MessageId,
                            command.UserId,
                            "v1",
                            eventTypeName,
                            1,
                            persistedFormat),
                        persistedPayload,
                        stored.Extensions is null ? null : new Dictionary<string, string>(stored.Extensions)));
                }

                committed = cluster.EventStoreState.AppendEvents(
                    command.Tenant,
                    command.Domain,
                    command.AggregateId,
                    factories);
            }

            await cluster.EventStoreState.WriteStatusAsync(
                command.Tenant,
                command.MessageId,
                new CommandStatusRecord(
                    CommandStatus.Completed,
                    DateTimeOffset.UtcNow,
                    command.AggregateId,
                    committed.Count,
                    null,
                    null,
                    null,
                    command.MessageId,
                    command.CorrelationId)
                {
                    Domain = command.Domain,
                    CommittedEventSequence = committed.Count > 0 ? committed[^1].Metadata.SequenceNumber : existing.Count,
                },
                cancellationToken).ConfigureAwait(false);

            if (committed.Count > 0)
            {
                // EventStore's immediate projection delivery is a full replay of the aggregate stream
                // (ProjectionUpdateOrchestrator reads GetEventsAsync(0)), not only the newly committed tail.
                await ProjectCommittedEventsAsync(
                    partiesHost,
                    command.Tenant,
                    command.AggregateId,
                    cluster.EventStoreState.GetEvents(command.Tenant, command.Domain, command.AggregateId),
                    cancellationToken).ConfigureAwait(false);
            }

            return new CommandProcessingResult(
                Accepted: true,
                CorrelationId: command.CorrelationId,
                EventCount: committed.Count);
        }

        private static PayloadProtectionResult RedactDestroyedProfilePayload(byte[] payload, string format)
        {
            // Mirrors PartyDomainProcessor.UnprotectEnvelopeOrRedactAsync: locally generated profile
            // redaction (encrypted markers -> JSON null) enters strict SDK JSON replay as "json".
            PayloadProtectionResult redacted = PartyPayloadProtectionService.RedactProtectedPayload(payload, format);
            redacted.SerializationFormat.ShouldBe("json-redacted");
            return redacted with { SerializationFormat = "json" };
        }

        private async Task ProjectCommittedEventsAsync(
            LivePartiesFactory partiesHost,
            string tenantId,
            string partyId,
            IReadOnlyList<EventEnvelope> history,
            CancellationToken cancellationToken)
        {
            IEventPayloadProtectionService protection = partiesHost.Services.GetRequiredService<IEventPayloadProtectionService>();
            var identity = new AggregateIdentity(tenantId, "party", partyId);
            List<ProjectionEventDto> dtos = new(history.Count);
            bool keyDestroyed = history.Any(static e => string.Equals(
                e.Metadata.EventTypeName,
                typeof(PartyEncryptionKeyDeleted).FullName,
                StringComparison.Ordinal));
            foreach (EventEnvelope envelope in history)
            {
                byte[] payload = envelope.Payload;
                string format = envelope.Metadata.SerializationFormat;
                if (!string.Equals(format, "json", StringComparison.OrdinalIgnoreCase))
                {
                    PayloadProtectionResult unprotected;
                    if (keyDestroyed)
                    {
                        unprotected = RedactDestroyedProfilePayload(payload, format);
                    }
                    else
                    {
                        try
                        {
                            unprotected = await protection
                                .UnprotectEventPayloadAsync(identity, envelope.Metadata.EventTypeName, payload, format, cancellationToken)
                                .ConfigureAwait(false);
                        }
                        catch (Exception ex) when (PartyEncryptionKeyDestroyedException.IsMatch(ex))
                        {
                            // After crypto-shredding, replayed personal data is delivered as json-redacted
                            // (mirrors PartyDomainProcessor's destroyed-key replay redaction).
                            keyDestroyed = true;
                            unprotected = RedactDestroyedProfilePayload(payload, format);
                        }
                    }

                    payload = unprotected.PayloadBytes;
                    format = unprotected.SerializationFormat;
                }

                dtos.Add(new ProjectionEventDto(
                    envelope.Metadata.EventTypeName,
                    payload,
                    format,
                    envelope.Metadata.SequenceNumber,
                    envelope.Metadata.Timestamp,
                    envelope.Metadata.CorrelationId));
            }

            var dispatchRequest = new ProjectionDispatchRequest(
                new ProjectionRequest(tenantId, "party", partyId, [.. dtos]),
                [PartyProjectionNames.Detail, PartyProjectionNames.Index],
                $"dispatch-{UniqueIdHelper.GenerateSortableUniqueStringId()}",
                cluster.ProjectionCatalogFingerprint);

            using HttpRequestMessage projectRequest = await cluster.CreateEventStoreToPartiesRequestAsync(
                "/project/v2",
                EventStoreWorkloadOperations.DomainServiceProject,
                dispatchRequest,
                cancellationToken).ConfigureAwait(false);
            using HttpClient partiesClient = partiesHost.CreateClient();
            using HttpResponseMessage projectResponse = await partiesClient.SendAsync(projectRequest, cancellationToken).ConfigureAwait(false);
            string projectBody = await projectResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            projectResponse.StatusCode.ShouldBe(HttpStatusCode.OK, $"POST /project/v2 failed ({(int)projectResponse.StatusCode}): {projectBody}");
            ProjectionDispatchResponse? dispatchResponse = JsonSerializer.Deserialize<ProjectionDispatchResponse>(projectBody, PartiesJsonOptions.Default);
            dispatchResponse.ShouldNotBeNull();
            // Retryable is a legitimate EventStore outcome: EventStore keeps the delivery pending and redelivers
            // the full stream later (here: on the next committed command for the aggregate). Anything other
            // than Completed / AlreadyCompleted / Retryable (handler exception, malformed outcome) fails hard.
            dispatchResponse.Outcomes.ShouldAllBe(
                o => o.Status == ProjectionDispatchStatus.Completed
                    || o.Status == ProjectionDispatchStatus.AlreadyCompleted
                    || o.Status == ProjectionDispatchStatus.Retryable,
                customMessage: $"POST /project/v2 returned a failed outcome: {projectBody}");
            cluster.RecordProjectionDelivery(
                tenantId,
                partyId,
                dispatchResponse.Outcomes.All(static o => o.Status is ProjectionDispatchStatus.Completed or ProjectionDispatchStatus.AlreadyCompleted));
        }
    }

    private sealed class LiveGatewayFactory(
        string partiesPublicKeySpkiBase64,
        IRouteCatalogAuthority catalogAuthority,
        LiveEventStoreState state,
        ICommandRouter commandRouter) : WebApplicationFactory<gateway::Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("APP_API_TOKEN", AppChannelToken);
            builder.UseSetting("Authentication:JwtBearer:Issuer", JwtIssuer);
            builder.UseSetting("Authentication:JwtBearer:Audience", JwtAudience);
            builder.UseSetting("Authentication:JwtBearer:SigningKey", JwtSigningKey);
            builder.UseSetting("Authentication:JwtBearer:AllowedAlgorithms:0", "HS256");
            builder.UseSetting("Authentication:JwtBearer:RequireHttpsMetadata", "false");
            builder.UseSetting("Authentication:DaprInternal:Audience", "eventstore");
            builder.UseSetting("Authentication:DaprInternal:AllowedCallers:0", "parties");
            builder.UseSetting("Authentication:WorkloadIssuer:Workload", "eventstore");
            builder.UseSetting("Authentication:BoundStreamRead:PublicKeys:parties", partiesPublicKeySpkiBase64);
            builder.UseSetting("Authentication:BoundCommand:AllowedDomains:parties", "party");
            builder.UseSetting("EventStore:SignalR:Enabled", "false");
            builder.UseSetting("EventStore:OpenApi:Enabled", "false");

            builder.ConfigureTestServices(services =>
            {
                services.AddEventStoreWorkloadAssertionIssuer();
                services.RemoveAll<IRouteCatalogAuthority>();
                services.AddSingleton(catalogAuthority);
                services.RemoveAll<ICommandStatusStore>();
                services.AddSingleton<ICommandStatusStore>(state);
                services.RemoveAll<ICommandArchiveStore>();
                services.AddSingleton<ICommandArchiveStore>(state);
                services.RemoveAll<ICommandRouter>();
                services.AddSingleton(commandRouter);
                services.RemoveAll<Hexalith.EventStore.Server.Projections.IProjectionActivationOutbox>();
                services.RemoveAll<ICommandCorrelationIndex>();
                services.RemoveAll<ICommandActivityTracker>();
                services.RemoveAll<IStreamActivityTracker>();
                services.RemoveAll<Hexalith.EventStore.Server.Projections.IProjectionUpdateOrchestrator>();
                services.AddSingleton(Substitute.For<Hexalith.EventStore.Server.Projections.IProjectionUpdateOrchestrator>());
                services.RemoveAll<DaprClient>();
                services.AddSingleton(Substitute.For<DaprClient>());
            });
        }
    }

    private sealed class LivePartiesFactory(
        string rsaPrivateKeyPkcs8Base64,
        TimeSpan gracePeriod,
        TimeSpan pollInterval,
        TimeSpan leaseDuration,
        TimeSpan maxBackoff,
        TimeProvider workerClock,
        IRouteCatalogAuthority catalogAuthority,
        string projectionCatalogFingerprint,
        LiveErasureReadModelStore readModelStore,
        LiveErasureRecordStore recordStore,
        LiveKeyStorageBackend keyStorage,
        Func<HttpMessageHandler> gatewayHandlerFactory,
        Uri gatewayBaseAddress) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("APP_API_TOKEN", AppChannelToken);
            builder.UseSetting("Authentication:JwtBearer:Issuer", JwtIssuer);
            builder.UseSetting("Authentication:JwtBearer:Audience", JwtAudience);
            builder.UseSetting("Authentication:JwtBearer:SigningKey", JwtSigningKey);
            builder.UseSetting("Authentication:JwtBearer:AllowedAlgorithms:0", "HS256");
            builder.UseSetting("Authentication:JwtBearer:RequireHttpsMetadata", "false");
            builder.UseSetting("Authentication:Workload:Audience", "parties");
            builder.UseSetting("Authentication:Workload:AllowedCallers:0", "eventstore");
            builder.UseSetting("Authentication:WorkloadIssuer:Workload", "parties");
            builder.UseSetting("Authentication:Workload:EventStoreAudience", "eventstore");
            builder.UseSetting("Authentication:BoundStreamRead:PrivateKey", rsaPrivateKeyPkcs8Base64);
            builder.UseSetting("Parties:Projections:ReadModelStateStoreName", "statestore");
            builder.UseSetting("Parties:Projections:HistoricalPrivateRecoveryReconciliationAttested", "true");
            builder.UseSetting("Parties:MemoriesSearch:Enabled", "false");
            builder.UseSetting("Parties:MemoriesSearch:Endpoint", "http://memories.test/");
            builder.UseSetting("Parties:MemoriesSearch:RequireApiToken", "false");
            builder.UseSetting("Parties:MemoriesSearch:TenantId", TenantId);
            builder.UseSetting("Parties:MemoriesSearch:CaseId", "parties");
            builder.UseSetting("Parties:MemoriesSearch:ApiToken", string.Empty);
            builder.UseSetting("Parties:Erasure:Enabled", "true");
            // Enable the test bridge only. The packaged boundary is probed separately and fails.
            builder.UseSetting("Parties:Erasure:PostShredDeliveryQualified", "true");
            builder.UseSetting("Parties:Erasure:GracePeriod", gracePeriod.ToString("c", CultureInfo.InvariantCulture));
            builder.UseSetting("Parties:Erasure:PollInterval", pollInterval.ToString("c", CultureInfo.InvariantCulture));
            builder.UseSetting("Parties:Erasure:LeaseDuration", leaseDuration.ToString("c", CultureInfo.InvariantCulture));
            builder.UseSetting("Parties:Erasure:MaxBackoff", maxBackoff.ToString("c", CultureInfo.InvariantCulture));
            builder.UseSetting("Parties:Erasure:CommandStatusPollInterval", "00:00:00.020");
            builder.UseSetting("Parties:Erasure:CommandStatusTimeout", "00:00:10");

            builder.ConfigureTestServices(services =>
            {
                // Keep JWT issuance, proof verification and scheduling on real time.
                services.RemoveAll<PartyErasureReconciler>();
                services.AddSingleton(sp => ActivatorUtilities.CreateInstance<PartyErasureReconciler>(sp, workerClock));
                services.PostConfigure<DomainProjectionIdentityOptions>(options =>
                {
                    options.AppId = "parties";
                    options.ServiceVersion = "v1";
                });
                services.PostConfigure<RouteCatalogHostOptions>(options =>
                {
                    options.Identity = new RouteCatalogHostIdentity("parties-host", "parties", "inv", "top", "auth");
                    options.InvocationTransportFactory = _ => gatewayHandlerFactory();
                });

                services.RemoveAll<IRouteCatalogAuthority>();
                services.AddSingleton(catalogAuthority);

                var projectionRegistry = new DomainProjectionCatalogRegistry();
                projectionRegistry.Register(
                    projectionCatalogFingerprint,
                    [
                        new ProjectionDispatchRoute("party", PartyProjectionNames.Detail),
                        new ProjectionDispatchRoute("party", PartyProjectionNames.Index),
                    ]);
                services.RemoveAll<DomainProjectionCatalogRegistry>();
                services.AddSingleton(projectionRegistry);

                DaprClient daprClient = Substitute.For<DaprClient>();
                daprClient.CheckHealthAsync(Arg.Any<CancellationToken>()).Returns(true);
                daprClient.GetStateAsync<string?>(
                    Arg.Any<string>(), Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>())
                    .Returns((string?)null);
                daprClient.GetStateAndETagAsync<List<KeyOperationAuditEntry>>(
                    Arg.Any<string>(), Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>())
                    .Returns((default(List<KeyOperationAuditEntry>)!, string.Empty));
                daprClient.TrySaveStateAsync(
                    Arg.Any<string>(), Arg.Any<string>(), Arg.Any<List<KeyOperationAuditEntry>>(),
                    Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>())
                    .Returns(true);
                daprClient.GetMetadataAsync(Arg.Any<CancellationToken>())
                    .Returns(new DaprMetadata("test", [], new Dictionary<string, string>(), []));
                services.RemoveAll<DaprClient>();
                services.AddSingleton(daprClient);
                services.RemoveAll<IPartyKeyRetryScheduler>();
                services.AddSingleton<IPartyKeyRetryScheduler>(new Security.InMemoryPartyKeyRetryScheduler());

                services.RemoveAll<IReadModelStore>();
                services.RemoveAll<IReadModelBatchStore>();
                services.AddSingleton<IReadModelStore>(readModelStore);
                services.AddSingleton<IReadModelBatchStore>(readModelStore);

                services.RemoveAll<IPartyErasureRecordStore>();
                services.AddSingleton<IPartyErasureRecordStore>(recordStore);

                services.RemoveAll<IKeyStorageBackend>();
                services.AddSingleton<IKeyStorageBackend>(keyStorage);

                services.AddHttpClient("PartyMemoryCleanupService")
                    .ConfigurePrimaryHttpMessageHandler(() => new EmptyMemoriesInventoryHandler());

                services.AddHttpClient("parties-erasure-eventstore-gateway", client =>
                {
                    client.BaseAddress = gatewayBaseAddress;
                    client.DefaultRequestHeaders.TryAddWithoutValidation("dapr-api-token", AppChannelToken);
                    client.DefaultRequestHeaders.TryAddWithoutValidation("dapr-caller-app-id", "parties");
                }).ConfigurePrimaryHttpMessageHandler(gatewayHandlerFactory);
            });
        }

        private sealed class EmptyMemoriesInventoryHandler : HttpMessageHandler
        {
            private bool _permanent = true;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                string query = request.RequestUri?.Query ?? string.Empty;
                string sourceUri = string.Empty;
                foreach (string segment in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    int separator = segment.IndexOf('=', StringComparison.Ordinal);
                    if (separator <= 0)
                    {
                        continue;
                    }

                    string name = segment[..separator];
                    string value = Uri.UnescapeDataString(segment[(separator + 1)..]);
                    if (string.Equals(name, "sourceUri", StringComparison.Ordinal))
                    {
                        sourceUri = value;
                    }
                    else if (string.Equals(name, "permanent", StringComparison.Ordinal) && bool.TryParse(value, out bool parsed))
                    {
                        _permanent = parsed;
                    }
                }

                if (request.Method == HttpMethod.Post)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
                }

                if (request.Method == HttpMethod.Delete)
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
                }

                string[] pathSegments = (request.RequestUri?.AbsolutePath ?? string.Empty)
                    .Split('/', StringSplitOptions.RemoveEmptyEntries);
                string tenantId = pathSegments.Length >= 4 ? Uri.UnescapeDataString(pathSegments[3]) : TenantId;

                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = JsonContent.Create(new
                    {
                        tenantId,
                        sourceUri,
                        version = "v1",
                        admissionClosed = true,
                        permanent = _permanent,
                        coverageComplete = true,
                        entries = Array.Empty<object>(),
                        nextCursor = (string?)null,
                    }),
                });
            }
        }
    }
}
