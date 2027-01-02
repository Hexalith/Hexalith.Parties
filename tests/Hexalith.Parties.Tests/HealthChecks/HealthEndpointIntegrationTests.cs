using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

using Dapr.Client;

using Hexalith.Memories.Client.Rest;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.Server.Pipeline.Commands;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Erasure;
using Hexalith.Parties.HealthChecks;
using Hexalith.Parties.Search;
using Hexalith.Parties.Tests.Search;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using NSubstitute;
using NSubstitute.ClearExtensions;
using NSubstitute.ExceptionExtensions;

using Shouldly;

namespace Hexalith.Parties.Tests.HealthChecks;

public sealed class HealthEndpointIntegrationTests : IClassFixture<HealthEndpointIntegrationTests.HealthTestFactory>
{
    // Determine the expected owner independently of the registrations under test.
    private static readonly bool UsesFallback =
        typeof(Hexalith.EventStore.ServiceDefaults.EventStoreServiceDefaultsOptions).Assembly.GetName().Version < new Version(8, 2);

    private readonly HealthTestFactory _factory;

    public HealthEndpointIntegrationTests(HealthTestFactory factory)
    {
        _factory = factory;
        _factory.Reset();
    }

    [Fact]
    public void ProductionCompositionHasOneSidecarReadinessCheck()
    {
        using HttpClient client = _factory.CreateClient();
        IServiceProvider services = _factory.Services;
        var registrations = services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;
        HealthCheckRegistration sidecar = registrations.Single(check => check.Name == "dapr-sidecar");
        sidecar.Tags.ShouldContain("ready");
        sidecar.Tags.ShouldNotContain("live");
        sidecar.FailureStatus.ShouldBe(HealthStatus.Unhealthy);
        sidecar.Timeout.ShouldBe(TimeSpan.FromSeconds(3));
        if (UsesFallback)
        {
            sidecar.Factory(services).ShouldBeOfType<DaprSidecarHealthCheck>();
        }
        else
        {
            sidecar.Factory(services).GetType().Assembly.GetName().Name.ShouldBe("Hexalith.EventStore.ServiceDefaults");
        }

        registrations.ShouldContain(check => check.Name == "dapr-secretstore" && check.Tags.Contains("ready"));
        registrations.ShouldContain(check => check.Name == "route-catalog" && check.Tags.Contains("ready"));
    }

    [Fact]
    public async Task SidecarSamplesOncePerRequestAndRecoversAfterTimeoutAsync()
    {
        _factory.ConfigureHealthyDependencies();
        using HttpClient client = _factory.CreateClient();
        foreach (HttpStatusCode? response in new HttpStatusCode?[]
        {
            HttpStatusCode.NoContent, HttpStatusCode.OK, HttpStatusCode.ServiceUnavailable, null, HttpStatusCode.NoContent,
        })
        {
            _factory.Sidecar.Response = response;
            string expected = response == HttpStatusCode.NoContent ? "Healthy" : "Unhealthy";
            await ProbeAsync(client, "/ready", expected, sidecar: expected).WaitAsync(TimeSpan.FromSeconds(10));
            if (UsesFallback)
            {
                _factory.Sidecar.Requests.ShouldBeEmpty();
                await _factory.DaprClient.Received(1).CheckHealthAsync(Arg.Any<CancellationToken>());
                _factory.DaprClient.ClearReceivedCalls();
            }
            else
            {
                _factory.Sidecar.Requests.ShouldHaveSingleItem().ShouldBe("GET /v1.0/healthz/outbound");
                _factory.Sidecar.Requests.Clear();
                await _factory.DaprClient.DidNotReceive().CheckHealthAsync(Arg.Any<CancellationToken>());
            }
        }
    }

    [Fact]
    public async Task HealthEndpoint_RegisteredInfrastructureHealthy_Returns200WithSdkReadModelCheckAsync()
    {
        _factory.ConfigureHealthyDependencies();
        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/health", "Healthy");
        _factory.MappingState.KeyExists.ShouldBeFalse();
        _factory.MappingState.SaveAttempts.ShouldBe(1);
        _factory.MappingState.DeleteAttempts.ShouldBe(1);
        _factory.InventoryState.SerializedValues.ShouldBeEmpty();

        var entries = await _factory.CheckEntriesAsync("projection-actors", "party-read-models", "memories-search");
        entries.ShouldNotContainKey("projection-actors");
        entries["party-read-models"].Status.ShouldBe(HealthStatus.Healthy);
        entries["memories-search"].Status.ShouldBe(HealthStatus.Healthy);
    }

    [Fact]
    public async Task HealthEndpoint_ReadModelStoreUnreachable_ReturnsDegradedWithoutBlockingReadinessAsync()
    {
        _factory.ConfigureHealthyDependencies();
        _factory.DaprClient.GetByteStateAndETagAsync(
            Arg.Any<string>(), "party-sdk-read-model-health-probe", Arg.Any<ConsistencyMode?>(), Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync<HttpRequestException>();

        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/health", "Degraded");
        await ProbeAsync(client, "/ready", "Healthy");
        (await _factory.CheckEntriesAsync("party-read-models"))["party-read-models"].Status.ShouldBe(HealthStatus.Degraded);
    }

    [Fact]
    public async Task DisabledMemoriesMappingOutageDegradesHealthWithoutBlockingReadinessAsync()
    {
        _factory.ConfigureHealthyDependencies();
        _factory.MappingState.ReadFailure = new InvalidOperationException("private mapping backend details");
        using HttpClient client = _factory.CreateClient();
        string results = await ProbeAsync(client, "/health", "Degraded");
        results.ShouldNotContain("private mapping backend details");
        await ProbeAsync(client, "/ready", "Healthy");
        HealthReportEntry memories = (await _factory.CheckEntriesAsync("memories-search"))["memories-search"];
        memories.Status.ShouldBe(HealthStatus.Degraded);
        memories.Data["enabled"].ShouldBe(false);
        memories.Data["mappingStoreReachable"].ShouldBe(false);
    }

    [Fact]
    public async Task DisabledCleanupUsesProductionRegistrationAndRetainedCredentialsAsync()
    {
        using var handler = new MemoriesCleanupProbeHandler();
        using HealthTestFactory factory = new(new Dictionary<string, string>
        {
            ["Parties:MemoriesSearch:Enabled"] = "false",
            ["Parties:MemoriesSearch:Endpoint"] = "https://memories.example/retained/",
            ["Parties:MemoriesSearch:TenantId"] = "retained-tenant",
            ["Parties:MemoriesSearch:CaseId"] = "retained-case",
            ["Parties:MemoriesSearch:ApiToken"] = "synthetic-cleanup-token",
            ["Parties:MemoriesSearch:RequireApiToken"] = "true",
        }) { CleanupHandler = handler };
        factory.ConfigureHealthyDependencies();
        using HttpClient client = factory.CreateClient();
        HealthReportEntry result = (await factory.CheckEntriesAsync("memories-search"))["memories-search"];
        result.Status.ShouldBe(HealthStatus.Healthy);
        result.Data["enabled"].ShouldBe(false);
        result.Data["cleanupRouteReachable"].ShouldBe(true);
        result.Data["cleanupRouteStatus"].ShouldBe(204);
        result.Data["ingestionStatusRouteReachable"].ShouldBe(true);
        result.Data["ingestionStatusRouteStatus"].ShouldBe(404);
        result.Data["ingestionStatusAuthorizationVerified"].ShouldBe(false);
        result.Data["mappingStoreReachable"].ShouldBe(true);
        result.Data["ingestionInventoryReachable"].ShouldBe(true);
        factory.InventoryState.SerializedValues.ShouldBeEmpty();
        factory.Services.GetService<MemoriesClient>().ShouldBeNull();
        handler.Requests.Count.ShouldBe(2);
        var cleanup = handler.Requests.Where(request => request.Method == HttpMethod.Delete).ShouldHaveSingleItem();
        cleanup.Uri.ToString().ShouldStartWith(
            "https://memories.example/retained/api/v1/tenants/retained-tenant/cases/retained-case/memory-units/health-probe-");
        var statusRead = handler.Requests.Where(request => request.Method == HttpMethod.Get).ShouldHaveSingleItem();
        statusRead.Uri.ToString().ShouldStartWith("https://memories.example/retained/api/v1/ingest/health-probe-");
        handler.Requests.ShouldAllBe(request => request.Authorization == "Bearer synthetic-cleanup-token");
        factory.MappingState.KeyExists.ShouldBeFalse();

        string results = await ProbeAsync(client, "/health", "Healthy");
        foreach (string value in new[] { "retained-tenant", "retained-case", "memories.example", "synthetic-cleanup-token" })
        {
            results.ShouldNotContain(value);
        }

        handler.Requests.Count.ShouldBe(4);
        factory.MappingState.KeyExists.ShouldBeFalse();
        factory.InventoryState.SerializedValues.ShouldBeEmpty();
    }

    [Fact]
    public async Task ReadyEndpoint_RequiredDependenciesHealthy_Returns200Async()
    {
        _factory.ConfigureHealthyDependencies();
        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/ready", "Healthy");
        _factory.TenantsReadinessProbe.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task ReadyEndpoint_DisabledTenants_DoesNotCallTenantsAsync()
    {
        using HealthTestFactory factory = new(new Dictionary<string, string> { ["Tenants:Enabled"] = "false" });
        factory.ConfigureHealthyDependencies();
        factory.TenantsReadinessProbe.IsReady = false;
        using HttpClient client = factory.CreateClient();
        await ProbeAsync(client, "/ready", "Healthy");
        factory.TenantsReadinessProbe.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task ReadyEndpoint_PubSubDegraded_Returns200Async()
    {
        _factory.ConfigureHealthyDependencies();
        _factory.DaprClient.GetMetadataAsync(Arg.Any<CancellationToken>())
            .Returns(new DaprMetadata("test", [], new Dictionary<string, string>(), []));

        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/health", "Degraded", pubSub: "Degraded");
        (await _factory.CheckEntriesAsync("dapr-pubsub"))["dapr-pubsub"].Status.ShouldBe(HealthStatus.Degraded);
        await ProbeAsync(client, "/ready", "Healthy");
    }

    [Fact]
    public async Task ReadyEndpoint_TenantsIntegrationUnreachable_Returns503Async()
    {
        _factory.ConfigureHealthyDependencies();
        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/ready", "Healthy");
        _factory.TenantsReadinessProbe.IsReady = false;
        await ProbeAsync(client, "/ready", "Unhealthy");
        (await _factory.CheckEntriesAsync("tenants-integration"))["tenants-integration"].Status.ShouldBe(HealthStatus.Unhealthy);
        (await client.GetAsync("/alive")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AliveEndpoint_Always_Returns200Async()
    {
        _factory.ConfigureHealthyDependencies();
        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/ready", "Healthy");
        _factory.Sidecar.Response = HttpStatusCode.ServiceUnavailable;
        await ProbeAsync(client, "/ready", "Unhealthy", sidecar: "Unhealthy");
        (await client.GetAsync("/alive")).StatusCode.ShouldBe(HttpStatusCode.OK);
        _factory.Sidecar.Requests.Count.ShouldBe(UsesFallback ? 0 : 2);
        await _factory.DaprClient.Received(UsesFallback ? 2 : 0).CheckHealthAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HealthEndpoint_SidecarDown_Returns503Async()
    {
        _factory.ConfigureHealthyDependencies();
        _factory.Sidecar.Response = HttpStatusCode.ServiceUnavailable;
        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/health", "Unhealthy", sidecar: "Unhealthy");
    }

    [Fact]
    public async Task ReadyEndpoint_SidecarDown_Returns503Async()
    {
        _factory.ConfigureHealthyDependencies();
        _factory.Sidecar.Response = HttpStatusCode.ServiceUnavailable;
        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/ready", "Unhealthy", sidecar: "Unhealthy");
    }

    [Fact]
    public async Task HealthEndpoint_StateStoreDown_Returns503Async()
    {
        _factory.ConfigureHealthyDependencies();
        using HttpClient client = _factory.CreateClient();
        await ProbeAsync(client, "/ready", "Healthy");
        _factory.DaprClient.GetStateAsync<string?>(
            Arg.Any<string>(), Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>())
            .ThrowsAsync<HttpRequestException>();
        foreach (string path in new[] { "/ready", "/health" })
        {
            await ProbeAsync(client, path, "Unhealthy", stateStore: "Unhealthy");
        }

        (await client.GetAsync("/alive")).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ConfiguredComponentsAreUsedByProgramReadinessAndHealthAsync()
    {
        const string stateStore = "configured-security";
        const string readModelStore = "configured-read-models";
        const string pubSub = "configured-events";
        using HealthTestFactory factory = new(new Dictionary<string, string>
        {
            ["Parties:Security:StateStoreName"] = stateStore,
            ["EventStore:Projections:ReadModelStateStoreName"] = readModelStore,
            ["Tenants:PubSubName"] = pubSub,
        });
        factory.ConfigureHealthyDependencies();
        factory.DaprClient.GetStateAsync<string?>(
            Arg.Any<string>(), Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<string>(0) == stateStore
                ? (string?)null
                : throw new InvalidOperationException("Only the configured state store is available."));
        factory.DaprClient.GetByteStateAndETagAsync(
            Arg.Any<string>(), Arg.Any<string>(), Arg.Any<ConsistencyMode?>(), Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>())
            .Returns(call => call.ArgAt<string>(0) == readModelStore
                ? (Array.Empty<byte>(), string.Empty)
                : throw new InvalidOperationException("Only the configured read-model state store is available."));
        factory.DaprClient.GetMetadataAsync(Arg.Any<CancellationToken>()).Returns(new DaprMetadata(
            "test", [], new Dictionary<string, string>(),
            [new DaprComponentsMetadata(pubSub, "pubsub.redis", "v1", [])]));

        using HttpClient client = factory.CreateClient();
        string ready = await ProbeAsync(client, "/ready", "Healthy");
        string results = await ProbeAsync(client, "/health", "Healthy");
        foreach (string name in new[] { stateStore, readModelStore, pubSub })
        {
            ready.ShouldNotContain(name);
            results.ShouldNotContain(name);
        }

        var entries = await factory.CheckEntriesAsync("dapr-statestore", "dapr-pubsub", "party-read-models");
        entries["dapr-statestore"].Status.ShouldBe(HealthStatus.Healthy);
        entries["dapr-pubsub"].Status.ShouldBe(HealthStatus.Healthy);
        entries["dapr-statestore"].Description.ShouldNotBeNull().ShouldContain(stateStore);
        entries["dapr-pubsub"].Description.ShouldNotBeNull().ShouldContain(pubSub);
        entries["party-read-models"].Status.ShouldBe(HealthStatus.Healthy);
        entries["party-read-models"].Data["stateStore"].ShouldBe(readModelStore);
        await factory.DaprClient.Received().GetStateAsync<string?>(
            stateStore, "__health_check__", cancellationToken: Arg.Any<CancellationToken>());
        await factory.DaprClient.Received().GetByteStateAndETagAsync(
            readModelStore, Arg.Any<string>(), Arg.Any<ConsistencyMode?>(), Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>());
    }

    private HttpClient CreateAuthenticatedClient()
    {
        HttpClient client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTokenHelper.CreateToken(includeTenantClaim: true));
        return client;
    }

    internal static async Task<string> ProbeAsync(
        HttpClient client, string path, string expected,
        string sidecar = "Healthy", string stateStore = "Healthy", string pubSub = "Healthy")
    {
        using HttpResponseMessage response = await client.GetAsync(path, TestContext.Current.CancellationToken).ConfigureAwait(true);
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        response.StatusCode.ShouldBe(expected == "Unhealthy" ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK, body);
        if (UsesFallback)
        {
            body.ShouldBe(expected);
            return body;
        }

        using JsonDocument payload = JsonDocument.Parse(body);
        payload.RootElement.EnumerateObject().Select(field => field.Name).Order().ShouldBe(["results", "status"]);
        payload.RootElement.GetProperty("status").GetString().ShouldBe(expected, body);
        JsonElement results = payload.RootElement.GetProperty("results");
        results.GetProperty("dapr-sidecar").GetProperty("status").GetString().ShouldBe(sidecar);
        results.GetProperty("dapr-statestore").GetProperty("status").GetString().ShouldBe(stateStore);
        if (path == "/health")
        {
            results.GetProperty("dapr-pubsub").GetProperty("status").GetString().ShouldBe(pubSub);
        }
        else
        {
            results.TryGetProperty("dapr-pubsub", out _).ShouldBeFalse();
        }

        foreach (JsonProperty entry in results.EnumerateObject())
        {
            entry.Name.ShouldNotBe("party-read-models");
            entry.Name.ShouldNotBe("memories-search");
            entry.Name.ShouldNotBe("tenants-integration");
            entry.Name.ShouldNotBe("parties-erasure-worker");
            entry.Value.EnumerateObject().Select(field => field.Name).Order().ShouldBe(["duration", "reason", "status"]);
            entry.Value.GetProperty("reason").GetString().ShouldBeOneOf("ok", "degraded", "unavailable");
        }

        return body;
    }

    private static PartyDetail CreatePartyDetail(string partyId) => new()
    {
        Id = partyId,
        Type = PartyType.Person,
        DisplayName = "Ada Lovelace",
        SortName = "Lovelace, Ada",
        IsActive = true,
        PersonDetails = new PersonDetails
        {
            FirstName = "Ada",
            LastName = "Lovelace",
        },
        CreatedAt = DateTimeOffset.UtcNow,
        LastModifiedAt = DateTimeOffset.UtcNow,
    };

    public sealed class HealthTestFactory : WebApplicationFactory<Program>
    {
        private readonly IReadOnlyDictionary<string, string>? _settings;
        private readonly IPartyErasureCommandSubmitter _commandSubmitter = CreateDefaultCommandSubmitter();

        public HealthTestFactory()
            : this(settings: null)
        {
        }

        internal HealthTestFactory(IReadOnlyDictionary<string, string>? settings)
        {
            _settings = settings;
        }

        internal DaprClient DaprClient { get; } = Substitute.For<DaprClient>();
        internal ICommandRouter CommandRouter { get; } = Substitute.For<ICommandRouter>();
        internal SwitchableTenantsReadinessProbe TenantsReadinessProbe { get; } = new();
        internal PartyMemoryMappingState MappingState { get; } = new();
        internal PartyMemoryTestReadModelStore InventoryState { get; } = new();
        internal HttpMessageHandler? CleanupHandler { get; init; }

        internal SidecarProbeHandler Sidecar { get; } = new();

        private static IPartyErasureCommandSubmitter CreateDefaultCommandSubmitter()
        {
            IPartyErasureCommandSubmitter submitter = Substitute.For<IPartyErasureCommandSubmitter>();
            submitter.AreCredentialsConfigured.Returns(true);
            return submitter;
        }

        internal void Reset()
        {
            DaprClient.ClearSubstitute(ClearOptions.All);
            CommandRouter.ClearSubstitute(ClearOptions.All);
            CommandRouter.RouteCommandAsync(Arg.Any<SubmitCommand>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new CommandProcessingResult(true)));
            _commandSubmitter.ClearSubstitute(ClearOptions.All);
            _commandSubmitter.AreCredentialsConfigured.Returns(true);
            Sidecar.Response = HttpStatusCode.NoContent;
            Sidecar.Requests.Clear();
            TenantsReadinessProbe.Reset();
            MappingState.Reset();
            InventoryState.Reset();
        }

        internal IPartyErasureCommandSubmitter ConfigureHealthyDependencies()
        {
            _commandSubmitter.AreCredentialsConfigured.Returns(true);
            DaprClient.CheckHealthAsync(Arg.Any<CancellationToken>()).Returns(_ => Sidecar.Response switch
            {
                null => Task.FromException<bool>(new TaskCanceledException()),
                HttpStatusCode.NoContent => Task.FromResult(true),
                _ => Task.FromResult(false),
            });
            DaprClient.GetStateAsync<string?>(
                Arg.Any<string>(), Arg.Any<string>(), cancellationToken: Arg.Any<CancellationToken>())
                .Returns((string?)null);
            DaprClient.GetByteStateAndETagAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<ConsistencyMode?>(), Arg.Any<IReadOnlyDictionary<string, string>>(), Arg.Any<CancellationToken>())
                .Returns((Array.Empty<byte>(), string.Empty));
            DaprClient.GetMetadataAsync(Arg.Any<CancellationToken>())
                .Returns(new DaprMetadata("test", [], new Dictionary<string, string>(),
                    [new DaprComponentsMetadata("pubsub", "pubsub.redis", "v1", [])]));
            return _commandSubmitter;
        }

        internal async Task<IReadOnlyDictionary<string, HealthReportEntry>> CheckEntriesAsync(params string[] names)
        {
            var health = Services.GetRequiredService<HealthCheckService>();
            HealthReport report = await health.CheckHealthAsync(check => names.Contains(check.Name), TestContext.Current.CancellationToken).ConfigureAwait(true);
            return report.Entries;
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.UseEnvironment("Development");
            builder.UseSetting("Tenants:Enabled", "true");
            // These tests isolate local-only health from the Development Memories endpoint.
            builder.UseSetting("Parties:MemoriesSearch:Enabled", "false");
            builder.UseSetting("Parties:MemoriesSearch:Endpoint", string.Empty);
            builder.UseSetting("Parties:MemoriesSearch:TenantId", string.Empty);
            builder.UseSetting("Parties:MemoriesSearch:CaseId", string.Empty);
            builder.UseSetting("Parties:MemoriesSearch:ApiToken", string.Empty);
            foreach (KeyValuePair<string, string> setting in _settings ?? new Dictionary<string, string>())
            {
                builder.UseSetting(setting.Key, setting.Value);
            }

            CommandRouter.RouteCommandAsync(Arg.Any<SubmitCommand>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new CommandProcessingResult(true)));

            builder.UseSetting("Authentication:JwtBearer:Issuer", JwtTokenHelper.Issuer);
            builder.UseSetting("Authentication:JwtBearer:Audience", JwtTokenHelper.Audience);
            builder.UseSetting("Authentication:JwtBearer:SigningKey", JwtTokenHelper.SigningKey);
            builder.UseSetting("Authentication:JwtBearer:AllowedAlgorithms:0", SecurityAlgorithms.HmacSha256);
            builder.UseSetting("Authentication:JwtBearer:RequireHttpsMetadata", "false");

            builder.ConfigureTestServices(services =>
            {
#if HEXALITH_EVENTSTORE_CATALOG_API
                // This fixture supplies local health dependencies; activation itself is covered
                // by the descriptor-only Platform suite and EventStore owner tests.
                var catalog = Substitute.For<Hexalith.EventStore.ServiceDefaults.Routing.IRouteCatalogAuthority>();
                catalog.ReadbackAsync(Arg.Any<CancellationToken>()).Returns(
                    new Hexalith.EventStore.Contracts.Routing.RouteCatalogGenerationReadback(
                        1, 1, "isolated", "isolated", "isolated", "Development", [], true));
                services.AddSingleton(catalog);
#endif
                services.AddKeyedSingleton<HttpClient>("EventStore.Readiness", (_, _) => new HttpClient(Sidecar));
                services.AddSingleton(_commandSubmitter);

                services.RemoveAll<DaprClient>();
                services.AddSingleton(DaprClient);
                if (CleanupHandler is not null)
                {
                    services.AddHttpClient<PartyMemoryCleanupService>().ConfigurePrimaryHttpMessageHandler(() => CleanupHandler);
                }

                services.RemoveAll<IPartyMemoryUnitMappingStore>();
                services.AddSingleton<IPartyMemoryUnitMappingStore>(new PartyMemoryUnitMappingStore(
                    MappingState.Client,
                    Options.Create(new PartyMemoryUnitMappingStoreOptions()),
                    NullLogger<PartyMemoryUnitMappingStore>.Instance));
                services.RemoveAll<IPartyMemoryIngestionIntentStore>();
                services.AddSingleton<IPartyMemoryIngestionIntentStore>(new PartyMemoryIngestionIntentStore(
                    InventoryState, Options.Create(new PartyMemoryUnitMappingStoreOptions())));
                services.RemoveAll<ICommandRouter>();
                services.AddSingleton(CommandRouter);
                services.RemoveAll<ITenantsReadinessProbe>();
                services.AddSingleton<ITenantsReadinessProbe>(TenantsReadinessProbe);
                services.RemoveAll<Hexalith.Parties.Authorization.ITenantAccessService>();
                services.AddSingleton<Hexalith.Parties.Authorization.ITenantAccessService, Hexalith.Parties.Tests.Authorization.TestTenantAccessService>();
            });
        }
    }

    internal sealed class SwitchableTenantsReadinessProbe : ITenantsReadinessProbe
    {
        public int Calls { get; private set; }

        public bool IsReady { get; set; } = true;

        public Task<bool> IsReadyAsync(string serviceName, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(IsReady);
        }

        public void Reset()
        {
            Calls = 0;
            IsReady = true;
        }
    }
}

internal static class JwtTokenHelper
{
    internal const string Issuer = "hexalith-dev";
    internal const string Audience = "hexalith-parties";
    internal const string SigningKey = "DevOnlySigningKey-AtLeast32Chars-MustBeSecure!";

    internal static string CreateToken(bool includeTenantClaim)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(PartiesClaimTypes.Subject, "integration-test-user"),
        };

        if (includeTenantClaim)
        {
            claims.Add(new Claim(PartiesClaimTypes.EventStoreTenant, "tenant-a"));
        }

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
