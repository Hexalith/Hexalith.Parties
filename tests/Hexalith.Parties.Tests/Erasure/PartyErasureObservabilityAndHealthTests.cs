using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net.Sockets;
using System.Text;
using System.Net;

using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Erasure;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Erasure;
using Hexalith.Parties.Security;
using Hexalith.Parties.Tests.HealthChecks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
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
        const string worker = "parties-erasure-worker";
        using HealthEndpointIntegrationTests.HealthTestFactory factory = new(new Dictionary<string, string>
        {
            ["Parties:Erasure:PollInterval"] = "01:00:00",
            ["Parties:Erasure:MaxBackoff"] = "01:00:00",
        });
        IPartyErasureCommandSubmitter submitter = factory.ConfigureHealthyDependencies();
        using HttpClient client = factory.CreateClient();
        var observability = factory.Services.GetRequiredService<PartyErasureObservability>();
        // Allow the initial sweep to finish before supplying deterministic monitoring snapshots.
        SpinWait.SpinUntil(() => !ReferenceEquals(observability.Snapshot, PartyErasureMonitorSnapshot.Empty),
            TimeSpan.FromSeconds(10)).ShouldBeTrue();

        async Task<HealthReportEntry> VerifyAsync(string expected)
        {
            string health = await HealthEndpointIntegrationTests.ProbeAsync(client, "/health", expected).ConfigureAwait(true);
            string ready = await HealthEndpointIntegrationTests.ProbeAsync(client, "/ready", "Healthy").ConfigureAwait(true);
            AssertNoSentinels(health);
            AssertNoSentinels(ready);
            var entry = (await factory.CheckEntriesAsync(worker).ConfigureAwait(true))[worker];
            entry.Tags.ShouldNotContain("ready");
            entry.Status.ToString().ShouldBe(expected);
            return entry;
        }

        submitter.AreCredentialsConfigured.Returns(false);
        observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(0, 0, 0, CredentialsUnavailable: true));
        HealthReportEntry missing = await VerifyAsync("Degraded");
        missing.Data["credentialsAvailable"].ShouldBe(false);

        submitter.AreCredentialsConfigured.Returns(true);
        observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(2, 1, 950.5, CredentialsUnavailable: false));
        HealthReportEntry overdue = await VerifyAsync("Degraded");
        overdue.Data["overdueCount"].ShouldBe(1);
        overdue.Data["pendingCount"].ShouldBe(2);
        overdue.Data["credentialsAvailable"].ShouldBe(true);

        observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(0, 0, 0, CredentialsUnavailable: false));
        await VerifyAsync("Healthy");

        submitter.AreCredentialsConfigured.Returns(false);
        observability.UpdateSnapshot(new PartyErasureMonitorSnapshot(5, 5, 99999, CredentialsUnavailable: true));
        var directCheck = ActivatorUtilities.CreateInstance<PartiesErasureWorkerHealthCheck>(factory.Services);
        HealthCheckResult directResult = await directCheck.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);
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
}
