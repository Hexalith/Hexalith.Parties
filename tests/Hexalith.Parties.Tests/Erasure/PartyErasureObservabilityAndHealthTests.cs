using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net.Sockets;
using System.Text;
using System.Net;
using System.Text.Json;

using Dapr.Client;

using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Erasure;
using Hexalith.Parties.HealthChecks;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Erasure;
using Hexalith.Parties.Search;
using Hexalith.Parties.Security;
using Hexalith.Parties.Tests.Search;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Tests.Erasure;

public sealed class PartyErasureObservabilityAndHealthTests
{
    private const string SentinelTenantId = "sentinel-tenant-xyz-999";
    private const string SentinelPartyId = "sentinel-party-abc-888";
    private const string SentinelFirstName = "SentinelFirstNamePii";
    private const string SentinelEmail = "sentinel.pii@example.test";
    private const string SentinelExceptionFragment = "SECRET_EXCEPTION_FRAGMENT_777";

    [Theory]
    [InlineData(200)]
    [InlineData(403)]
    [InlineData(0)]
    [InlineData(200, true)]
    [InlineData(403, true)]
    [InlineData(0, true)]
    public async Task NamedGatewayClientNeverEmitsTenantStatusPath(int status, bool inventory = false)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var logs = new CapturingLoggerProvider();
        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
        Extensions.PartiesServiceCollectionExtensions.AddErasureGatewayClient(services);
        _ = Extensions.PartiesServiceCollectionExtensions.SuppressErasureRequestTelemetry(services.AddHttpClient("inventory"));
        using var configured = services.BuildServiceProvider();
        using HttpClient client = configured.GetRequiredService<IHttpClientFactory>()
            .CreateClient(inventory ? "inventory" : BoundWorkloadPartyErasureCommandSubmitter.HttpClientName);
        using var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        int port = ((IPEndPoint)server.LocalEndpoint).Port;
        var spans = new ConcurrentBag<string>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "System.Net.Http",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => spans.Add(string.Join(" ", activity.TagObjects)),
        };
        ActivitySource.AddActivityListener(listener);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        Task<HttpResponseMessage> request = client.GetAsync(
            new Uri(inventory ? $"http://127.0.0.1:{port}/inventory/{SentinelTenantId}"
                : $"http://127.0.0.1:{port}/api/v1/commands/status/workload/{SentinelTenantId}/sentinel-message"), stop.Token);
        using TcpClient peer = await server.AcceptTcpClientAsync(token).AsTask().WaitAsync(TimeSpan.FromSeconds(10), token);
        using NetworkStream stream = peer.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        (await reader.ReadLineAsync(token)).ShouldNotBeNull().ShouldContain(SentinelTenantId);
        while (await reader.ReadLineAsync(token) is { Length: > 0 })
        {
        }

        if (status == 0)
        {
            stop.Cancel();
            await Should.ThrowAsync<OperationCanceledException>(() => request);
        }
        else
        {
            await stream.WriteAsync(Encoding.ASCII.GetBytes($"HTTP/1.1 {status} Result\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"), token);
            using HttpResponseMessage response = await request.ConfigureAwait(true);
            ((int)response.StatusCode).ShouldBe(status);
        }

        string telemetry = string.Join(" ", logs.Entries) + string.Join(" ", spans);
        telemetry.ShouldNotContain(SentinelTenantId);
        telemetry.ShouldNotContain("sentinel-message");
    }

    [Fact]
    public void OptionsValidator_ValidatesDefaultsAndRejectsInvalidBounds()
    {
        var validator = new PartiesErasureWorkerOptionsValidator();
        validator.Validate(null, new PartiesErasureWorkerOptions()).Succeeded.ShouldBeTrue();

        validator.Validate(null, new PartiesErasureWorkerOptions { GracePeriod = TimeSpan.FromSeconds(-1) }).Failed.ShouldBeTrue();
        validator.Validate(null, new PartiesErasureWorkerOptions { OverduePendingThreshold = TimeSpan.Zero }).Failed.ShouldBeTrue();
        validator.Validate(null, new PartiesErasureWorkerOptions { PollInterval = TimeSpan.Zero }).Failed.ShouldBeTrue();
        validator.Validate(null, new PartiesErasureWorkerOptions { LeaseDuration = TimeSpan.Zero }).Failed.ShouldBeTrue();
        validator.Validate(null, new PartiesErasureWorkerOptions
        {
            PollInterval = TimeSpan.FromSeconds(10),
            MaxBackoff = TimeSpan.FromSeconds(5),
        }).Failed.ShouldBeTrue();
        validator.Validate(null, new PartiesErasureWorkerOptions { CommandStatusPollInterval = TimeSpan.Zero }).Failed.ShouldBeTrue();
        validator.Validate(null, new PartiesErasureWorkerOptions { CommandStatusTimeout = TimeSpan.Zero }).Failed.ShouldBeTrue();
    }

    [Fact]
    public async Task MetricsOverdueWarningAndZeroPiiAudit_EmitCoarseTelemetryWithoutIdsOrExceptionMessagesAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        DateTimeOffset t0 = new(2026, 12, 26, 12, 0, 0, TimeSpan.Zero);
        var clock = new ManualTimeProvider(t0);
        var readModelStore = new InMemoryErasureReadModelStore();
        var recordStore = new InMemoryErasureRecordStore();
        IOptions<PartySdkReadModelOptions> readModelOptions = Options.Create(new PartySdkReadModelOptions
        {
            ReadModelStateStoreName = "statestore",
            HistoricalPrivateRecoveryReconciliationAttested = true,
        });
        var worklistStore = new PendingErasureWorklistStore(readModelStore, readModelOptions);

        using var loggerProvider = new CapturingLoggerProvider();
        using ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(loggerProvider));
        using var observability = new PartyErasureObservability();

        ConcurrentDictionary<string, double> latestGauges = new(StringComparer.Ordinal);
        ConcurrentBag<(string Instrument, long Value, KeyValuePair<string, object?>[] Tags)> counterEvents = [];

        using var otherWorker = new PartyErasureObservability();
        using var meterListener = new MeterListener();
        meterListener.InstrumentPublished = (instrument, listener) =>
        {
            if (ReferenceEquals(instrument.Meter.Scope, observability))
            {
                instrument.Meter.Name.ShouldBe("Hexalith.Parties");
                listener.EnableMeasurementEvents(instrument);
            }
        };
        meterListener.SetMeasurementEventCallback<int>((instrument, measurement, tags, _) =>
        {
            latestGauges[instrument.Name] = measurement;
            AssertTagsHaveNoSentinels(tags);
        });
        meterListener.SetMeasurementEventCallback<double>((instrument, measurement, tags, _) =>
        {
            latestGauges[instrument.Name] = measurement;
            AssertTagsHaveNoSentinels(tags);
        });
        meterListener.SetMeasurementEventCallback<long>((instrument, measurement, tags, _) =>
        {
            AssertTagsHaveNoSentinels(tags);
            counterEvents.Add((instrument.Name, measurement, tags.ToArray()));
        });
        meterListener.Start();

        // Seed an overdue pending erasure item carrying sentinel IDs.
        await worklistStore.ReconcileAsync(
            new PendingErasureReconciliation(
                SentinelTenantId,
                SentinelPartyId,
                ErasureStatus.ErasurePending,
                SequenceNumber: 2,
                TransitionAt: t0,
                RequestedAt: t0,
                RequestedSequenceNumber: 2),
            token);

        // Advance past GracePeriod (1m) + OverduePendingThreshold (5m) -> overdue.
        clock.Advance(TimeSpan.FromMinutes(10));

        IPartyErasureCommandSubmitter submitter = Substitute.For<IPartyErasureCommandSubmitter>();
        submitter.AreCredentialsConfigured.Returns(true);
        submitter.SubmitAndAwaitAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<object>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<Task<PartyErasureCommandSubmissionResult>>(_ =>
                throw new InvalidOperationException(
                    $"Failed for {SentinelTenantId}/{SentinelPartyId} ({SentinelFirstName}, {SentinelEmail}): {SentinelExceptionFragment}"));

        IPartyKeyManagementService keyService = Substitute.For<IPartyKeyManagementService>();
        keyService.DeleteKeyAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<Task<ErasureCertificate>>(_ =>
                throw new InvalidOperationException($"KMS error {SentinelTenantId}/{SentinelPartyId} {SentinelExceptionFragment}"));

        var verificationService = new ErasureVerificationService(
            [],
            loggerFactory.CreateLogger<ErasureVerificationService>(),
            clock);
        var orchestrator = new PartyErasureOrchestrator(
            keyService,
            verificationService,
            loggerFactory.CreateLogger<PartyErasureOrchestrator>(), Substitute.For<IPartyKeyRetryScheduler>(), Substitute.For<IKeyStorageBackend>()) { MaxRetries = 2 };

        // Also exercise orchestrator error logging to verify its [LoggerMessage] templates omit IDs and messages.
        (await orchestrator.ExecuteKeyDestructionAsync(SentinelTenantId, SentinelPartyId, token)).ShouldBeNull();

        IOptionsMonitor<PartiesErasureWorkerOptions> optionsMonitor = Substitute.For<IOptionsMonitor<PartiesErasureWorkerOptions>>();
        optionsMonitor.CurrentValue.Returns(new PartiesErasureWorkerOptions
        {
            GracePeriod = TimeSpan.FromMinutes(1),
            OverduePendingThreshold = TimeSpan.FromMinutes(5),
            PollInterval = TimeSpan.FromSeconds(5),
            LeaseDuration = TimeSpan.FromMinutes(2),
            MaxBackoff = TimeSpan.FromMinutes(5),
        });

        var protection = Substitute.For<IOptionsMonitor<CryptoShreddingOptions>>();
        protection.CurrentValue.Returns(new CryptoShreddingOptions());
        var reconciler = new PartyErasureReconciler(
            worklistStore,
            submitter,
            orchestrator,
            recordStore,
            readModelStore,
            readModelOptions,
            optionsMonitor,
            observability,
            clock,
            loggerFactory.CreateLogger<PartyErasureReconciler>(),
            new ErasurePrerequisites(new Uri("http://inventory.test"), protection, true, true));

        await reconciler.ProcessOnceAsync(token);
        meterListener.RecordObservableInstruments();

        latestGauges["parties.erasure.pending.count"].ShouldBe(1);
        latestGauges["parties.erasure.pending.overdue_count"].ShouldBe(1);
        latestGauges["parties.erasure.pending.oldest_age_seconds"].ShouldBeGreaterThanOrEqualTo(540);

        counterEvents.ShouldContain(e => e.Instrument == "parties.erasure.worker.attempts"
            && e.Tags.Any(t => t.Key == "stage" && Equals(t.Value, "begin")));
        counterEvents.ShouldContain(e => e.Instrument == "parties.erasure.worker.failed"
            && e.Tags.Any(t => t.Key == "stage" && Equals(t.Value, "begin"))
            && e.Tags.Any(t => t.Key == "outcome" && Equals(t.Value, "exception")));

        // Verify overdue warning log was emitted and ZERO captured logs leak sentinels.
        loggerProvider.Entries.ShouldContain(entry =>
            entry.Level == LogLevel.Warning
            && entry.Message.Contains("Overdue pending party erasures detected", StringComparison.Ordinal));
        foreach (CapturedLogEntry entry in loggerProvider.Entries)
        {
            AssertNoSentinels(entry.Message);
            if (entry.ExceptionText is not null)
            {
                AssertNoSentinels(entry.ExceptionText);
            }
        }
    }

    [Fact]
    public async Task HealthEndpoint_OverdueOrMissingCredentials_DegradesHealthWithoutFailingReadinessOrLeakingIdsAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        using var factory = new ErasureHealthTestFactory();
        using HttpClient client = factory.CreateClient();

        // Case 1: Missing outbound credentials -> /health reports Degraded on parties-erasure-worker, /ready returns 200 Healthy without it.
        factory.CommandSubmitter.AreCredentialsConfigured.Returns(false);
        factory.Observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(0, 0, 0, CredentialsUnavailable: true));

        using (HttpResponseMessage health = await client.GetAsync("/health", token))
        using (HttpResponseMessage ready = await client.GetAsync("/ready", token))
        {
            health.StatusCode.ShouldBe(HttpStatusCode.OK);
            ready.StatusCode.ShouldBe(HttpStatusCode.OK);

            string healthBody = await health.Content.ReadAsStringAsync(token);
            AssertNoSentinels(healthBody);
            using JsonDocument healthDoc = JsonDocument.Parse(healthBody);
            JsonElement worker = healthDoc.RootElement.GetProperty("results").GetProperty("parties-erasure-worker");
            worker.GetProperty("status").GetString().ShouldBe("Degraded");
            worker.GetProperty("data").GetProperty("credentialsAvailable").GetBoolean().ShouldBeFalse();

            string readyBody = await ready.Content.ReadAsStringAsync(token);
            using JsonDocument readyDoc = JsonDocument.Parse(readyBody);
            readyDoc.RootElement.GetProperty("results").TryGetProperty("parties-erasure-worker", out _).ShouldBeFalse();
        }

        // Case 2: Credentials available, overdue pending erasures > 0 -> /health Degraded, /ready 200 Healthy.
        factory.CommandSubmitter.AreCredentialsConfigured.Returns(true);
        factory.Observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(2, 1, 950.5, CredentialsUnavailable: false));

        using (HttpResponseMessage health = await client.GetAsync("/health", token))
        using (HttpResponseMessage ready = await client.GetAsync("/ready", token))
        {
            health.StatusCode.ShouldBe(HttpStatusCode.OK);
            ready.StatusCode.ShouldBe(HttpStatusCode.OK);

            string healthBody = await health.Content.ReadAsStringAsync(token);
            AssertNoSentinels(healthBody);
            using JsonDocument healthDoc = JsonDocument.Parse(healthBody);
            JsonElement worker = healthDoc.RootElement.GetProperty("results").GetProperty("parties-erasure-worker");
            worker.GetProperty("status").GetString().ShouldBe("Degraded");
            worker.GetProperty("data").GetProperty("overdueCount").GetInt32().ShouldBe(1);
            worker.GetProperty("data").GetProperty("pendingCount").GetInt32().ShouldBe(2);
            worker.GetProperty("data").GetProperty("credentialsAvailable").GetBoolean().ShouldBeTrue();
        }

        // Case 3: Credentials available and 0 overdue -> Healthy.
        factory.Observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(0, 0, 0, CredentialsUnavailable: false));
        using (HttpResponseMessage health = await client.GetAsync("/health", token))
        {
            health.StatusCode.ShouldBe(HttpStatusCode.OK);
            using JsonDocument healthDoc = JsonDocument.Parse(await health.Content.ReadAsStringAsync(token));
            healthDoc.RootElement.GetProperty("results").GetProperty("parties-erasure-worker").GetProperty("status").GetString()
                .ShouldBe("Healthy");
        }

        // Direct check: PartiesErasureWorkerHealthCheck never returns Unhealthy under any combination.
        var directCheck = factory.Services.GetRequiredService<PartiesErasureWorkerHealthCheck>();
        factory.CommandSubmitter.AreCredentialsConfigured.Returns(false);
        factory.Observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(5, 5, 99999, CredentialsUnavailable: true));
        HealthCheckResult directResult = await directCheck.CheckHealthAsync(new HealthCheckContext(), token);
        directResult.Status.ShouldBe(HealthStatus.Degraded);
        directResult.Status.ShouldNotBe(HealthStatus.Unhealthy);
    }

    private static void AssertTagsHaveNoSentinels(ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        foreach (KeyValuePair<string, object?> tag in tags)
        {
            tag.Key.ShouldBeOneOf("stage", "outcome");
            if (tag.Value is not null)
            {
                AssertNoSentinels(tag.Value.ToString()!);
            }
        }
    }

    private static void AssertNoSentinels(string text)
    {
        text.ShouldNotContain(SentinelTenantId);
        text.ShouldNotContain(SentinelPartyId);
        text.ShouldNotContain(SentinelFirstName);
        text.ShouldNotContain(SentinelEmail);
        text.ShouldNotContain(SentinelExceptionFragment);
    }

    private sealed class ErasureHealthTestFactory : WebApplicationFactory<Program>
    {
        public DaprClient DaprClient { get; } = Substitute.For<DaprClient>();

        public IPartyErasureCommandSubmitter CommandSubmitter { get; } = Substitute.For<IPartyErasureCommandSubmitter>();

        public PartyErasureObservability Observability { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("Parties:MemoriesSearch:Enabled", "false");
            builder.UseSetting("Parties:MemoriesSearch:Endpoint", string.Empty);
            builder.UseSetting("Parties:MemoriesSearch:TenantId", string.Empty);
            builder.UseSetting("Parties:MemoriesSearch:CaseId", string.Empty);
            builder.UseSetting("Parties:MemoriesSearch:ApiToken", string.Empty);
            builder.UseSetting("Parties:Erasure:PollInterval", "01:00:00");
            builder.UseSetting("Parties:Erasure:MaxBackoff", "01:00:00");
            builder.UseSetting("Authentication:JwtBearer:Issuer", "hexalith-dev");
            builder.UseSetting("Authentication:JwtBearer:Audience", "hexalith-parties");
            builder.UseSetting("Authentication:JwtBearer:SigningKey", "DevOnlySigningKey-AtLeast32Chars-MustBeSecure!");
            builder.UseSetting("Authentication:JwtBearer:RequireHttpsMetadata", "false");

            DaprClient.CheckHealthAsync(Arg.Any<CancellationToken>()).Returns(true);
            DaprClient.GetStateAsync<string?>(
                Arg.Any<string>(), Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>())
                .Returns((string?)null);
            DaprClient.GetMetadataAsync(Arg.Any<CancellationToken>())
                .Returns(new DaprMetadata(
                    "test",
                    [],
                    new Dictionary<string, string>(),
                    [new DaprComponentsMetadata("pubsub", "pubsub.redis", "v1", [])]));

            builder.ConfigureTestServices(services =>
            {
#if HEXALITH_EVENTSTORE_CATALOG_API
                var catalog = Substitute.For<Hexalith.EventStore.ServiceDefaults.Routing.IRouteCatalogAuthority>();
                catalog.ReadbackAsync(Arg.Any<CancellationToken>()).Returns(
                    new Hexalith.EventStore.Contracts.Routing.RouteCatalogGenerationReadback(
                        1, 1, "isolated", "isolated", "isolated", "Development", [], true));
                services.AddSingleton(catalog);
#endif
                var mappingState = new PartyMemoryMappingState();
                var inventoryState = new PartyMemoryTestReadModelStore();
                services.RemoveAll<DaprClient>();
                services.AddSingleton(DaprClient);
                services.RemoveAll<IPartyMemoryUnitMappingStore>();
                services.AddSingleton<IPartyMemoryUnitMappingStore>(new PartyMemoryUnitMappingStore(
                    mappingState.Client,
                    Options.Create(new PartyMemoryUnitMappingStoreOptions()),
                    NullLogger<PartyMemoryUnitMappingStore>.Instance));
                services.RemoveAll<IPartyMemoryIngestionIntentStore>();
                services.AddSingleton<IPartyMemoryIngestionIntentStore>(new PartyMemoryIngestionIntentStore(
                    inventoryState, Options.Create(new PartyMemoryUnitMappingStoreOptions())));
                services.RemoveAll<ITenantsReadinessProbe>();
                services.AddSingleton<ITenantsReadinessProbe>(new AlwaysReadyTenantsProbe());
                services.RemoveAll<Hexalith.Parties.Authorization.ITenantAccessService>();
                services.AddSingleton<Hexalith.Parties.Authorization.ITenantAccessService, Hexalith.Parties.Tests.Authorization.TestTenantAccessService>();

                services.RemoveAll<PartyErasureObservability>();
                services.AddSingleton(Observability);
                services.RemoveAll<IPartyErasureCommandSubmitter>();
                services.AddSingleton(CommandSubmitter);
                services.AddTransient<PartiesErasureWorkerHealthCheck>();
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                Observability.Dispose();
            }
        }
    }

    private sealed class AlwaysReadyTenantsProbe : ITenantsReadinessProbe
    {
        public Task<bool> IsReadyAsync(string serviceName, CancellationToken cancellationToken)
            => Task.FromResult(true);
    }
}
