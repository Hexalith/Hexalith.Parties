extern alias apphost;

using System.Collections.Concurrent;
using System.Diagnostics;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Security.Claims;
using System.Text;

using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;

using CommunityToolkit.Aspire.Hosting.Dapr;

using Hexalith.EventStore.Aspire;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Server.Events;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.IntegrationTests.Topology;

using StackExchange.Redis;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Hexalith.Parties.IntegrationTests.HealthChecks;

/// <summary>
/// Shared fixture that starts the full Parties Aspire topology (Parties service + DAPR sidecar
/// + in-memory state store/pub/sub) for Tier 3 health endpoint E2E tests.
/// Keycloak is disabled for fast startup; uses symmetric key JWT auth.
/// When the infrastructure is unavailable (no Docker, no DAPR), the fixture
/// captures the failure and exposes <see cref="IsAvailable"/> so tests can skip gracefully.
/// </summary>
/// <remarks>The ordinary profile retains unseeded defaults. The explicit complete mTLS profile
/// enables both optional services and qualifies the real subscription route. Its in-process
/// controlled host uses production subscription/access registrations without adding an endpoint.</remarks>
public class PartiesAspireTopologyFixture : IAsyncLifetime
{
    /// <summary>The symmetric signing key used only by this test topology and its gateway token.</summary>
    internal const string JwtSigningKey = "DevOnlySigningKey-AtLeast32Chars!";

    /// <summary>The issuer used only by this test topology and its gateway token.</summary>
    internal const string JwtIssuer = "hexalith-dev";

    private readonly Func<PartiesTopologySession, CancellationToken, Task<IDistributedApplicationTestingBuilder>> _createBuilder;
    private readonly bool _completeMtlsProfile;
    private readonly bool _memoriesReadinessScope;
    private readonly IReadOnlyDictionary<string, string>? _sidecarApiTokens;
    private readonly string? _oidcAuthority;
    private readonly Func<CancellationToken, Task<string>>? _adminTokenProvider;
    private readonly IReadOnlyList<string>? _extraTenantMembers;

    private readonly string _appChannelToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private readonly Func<DistributedApplication, CancellationToken, Task> _startApplication;
    private readonly bool _prepareCiBootstrap;
    private DistributedApplication? _app;
    private IDistributedApplicationTestingBuilder? _builder;
    private string? _ciMtlsCertificateDirectory;
    private string? _ciMtlsBootstrapScript;
    private HttpClient? _partiesClient;
    private HttpClient? _eventStoreClient;
    private IResourceBuilder<ContainerResource>? _redis;
    /// <summary>The inherited marker used only by this fixture's worker lifetimes.</summary>
    internal const string WorkerOwnershipVariable = "PARTIES_TEST_TOPOLOGY_OWNER";

    /// <summary>Gets this fixture lifetime's unguessable inherited ownership marker.</summary>
    internal string WorkerOwnershipMarker { get; }

    private readonly ConcurrentDictionary<int, long> _ownedWorkers = [];
    // Forwarded CLI termination may outlast daprd's default five-second graceful shutdown before children are killed.
    private static readonly TimeSpan s_cliTerminationGrace = TimeSpan.FromSeconds(10);
    private string? _cliLauncherDirectory;
    private CancellationTokenSource? _workerObservationCancellation;
    private Task? _workerObservation;
    private string[]? _workerResourceNames;
    private readonly HashSet<string> _stoppedWorkerNames = new(StringComparer.Ordinal);
    private bool _workersQuiesced;
    private bool _sdkShutdownStarted;
    private bool _startupScheduled;
    private readonly object _startupGate = new();
    private bool _cleanupStarted;
    private Exception? _initializationFailure;
    private readonly TaskCompletionSource _beforeStart = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Observes worker exit while backing containers and control-plane ownership still exist.</summary>
    internal Func<DistributedApplication, CancellationToken, Task>? ObserveQuiescenceAsync { get; set; }

    /// <summary>Captures private startup evidence before owned partial-startup teardown.</summary>
    internal Func<Exception, Task>? ObserveInitializationFailureAsync { get; set; }

    /// <summary>Publishes authenticated creation progress before startup and before partial-startup disposal.</summary>
    internal Func<Task>? ObserveOwnershipProgressAsync { get; set; }

    /// <summary>Gets the exact bounded initialization step for private failure evidence.</summary>
    internal string InitializationPhase { get; private set; } = "not-started";

    /// <summary>Initializes the ordinary health-check topology.</summary>
    public PartiesAspireTopologyFixture() : this(completeMtlsProfile: false)
    {
    }

    /// <summary>Initializes a fixture that owns its complete disposable topology.</summary>
    internal PartiesAspireTopologyFixture(
        bool completeMtlsProfile,
        bool isolatedIdentities = false,
        string? oidcAuthority = null,
        Func<CancellationToken, Task<string>>? adminTokenProvider = null,
        IReadOnlyList<string>? extraTenantMembers = null)
        : this(
            (session, cancellationToken) => DistributedApplicationTestingBuilder.CreateAsync<apphost::Projects.Hexalith_Parties_AppHost>(
                session.Arguments(completeMtlsProfile, File.Exists(Path.Combine(session.CertificateDirectory, "ca.crt"))), cancellationToken),
            (application, cancellationToken) => application.StartAsync(cancellationToken),
            prepareCiBootstrap: true,
            completeMtlsProfile: completeMtlsProfile,
            session: PartiesTopologySession.Create(isolatedIdentities),
            oidcAuthority: oidcAuthority,
            adminTokenProvider: adminTokenProvider,
            extraTenantMembers: extraTenantMembers)
    {
    }

    /// <summary>Uses controlled construction/startup seams for infrastructure failure tests.</summary>
    /// <param name="createBuilder">Constructs the application model.</param>
    /// <param name="startApplication">Starts the constructed application.</param>
    /// <param name="prepareCiBootstrap">Whether this fixture must prepare a real secure control plane.</param>
    internal PartiesAspireTopologyFixture(
        Func<PartiesTopologySession, CancellationToken, Task<IDistributedApplicationTestingBuilder>> createBuilder,
        Func<DistributedApplication, CancellationToken, Task> startApplication,
        bool prepareCiBootstrap = false,
        bool completeMtlsProfile = false,
        PartiesTopologySession? session = null,
        bool memoriesReadinessScope = false,
        IReadOnlyDictionary<string, string>? sidecarApiTokens = null,
        string? workerOwnershipMarker = null,
        string? oidcAuthority = null,
        Func<CancellationToken, Task<string>>? adminTokenProvider = null,
        IReadOnlyList<string>? extraTenantMembers = null)
    {
        Session = session ?? PartiesTopologySession.Create();
        WorkerOwnershipMarker = workerOwnershipMarker ?? Guid.NewGuid().ToString("N");
        _createBuilder = createBuilder;
        _startApplication = startApplication;
        _prepareCiBootstrap = prepareCiBootstrap;
        _completeMtlsProfile = completeMtlsProfile;
        _memoriesReadinessScope = memoriesReadinessScope;
        _sidecarApiTokens = sidecarApiTokens;
        _oidcAuthority = oidcAuthority;
        _adminTokenProvider = adminTokenProvider;
        _extraTenantMembers = extraTenantMembers;
    }

    /// <summary>
    /// Gets a value indicating whether the Aspire topology started successfully.
    /// Tests should check this and skip when false.
    /// </summary>
    public bool IsAvailable { get; private set; }

    /// <summary>
    /// Gets the initialization failure reason, if any.
    /// </summary>
    public string? UnavailableReason { get; private set; }

    /// <summary>
    /// Gets the HTTP client for the Parties service.
    /// Available after <see cref="InitializeAsync"/> completes with <see cref="IsAvailable"/> = true.
    /// </summary>
    public HttpClient PartiesClient => _partiesClient ?? throw new InvalidOperationException(
        IsAvailable
            ? "Test infrastructure not initialized. Ensure InitializeAsync has completed."
            : $"Test infrastructure unavailable: {UnavailableReason}");

    /// <summary>
    /// Gets the HTTP client for the EventStore public gateway.
    /// Available after <see cref="InitializeAsync"/> completes with <see cref="IsAvailable"/> = true.
    /// </summary>
    public HttpClient EventStoreClient => _eventStoreClient ?? throw new InvalidOperationException(
        IsAvailable
            ? "Test infrastructure not initialized. Ensure InitializeAsync has completed."
            : $"Test infrastructure unavailable: {UnavailableReason}");

    /// <summary>
    /// Gets the running Aspire distributed application instance.
    /// </summary>
    public DistributedApplication App => _app ?? throw new InvalidOperationException(
        IsAvailable
            ? "Test infrastructure not initialized. Ensure InitializeAsync has completed."
            : $"Test infrastructure unavailable: {UnavailableReason}");

    /// <summary>Gets this fixture's immutable private topology configuration.</summary>
    internal PartiesTopologySession Session { get; }

    /// <summary>Gets partial-startup custody without requiring healthy initialization.</summary>
    internal DistributedApplication? CurrentApplication => _app;

    /// <summary>Gets the controlled in-process host used to inspect production tenant-access effects.</summary>
    internal PartiesTenantBootstrapHost? TenantBootstrapHost { get; private set; }

    /// <summary>Gets the exact identities required by the complete qualification profile.</summary>
    internal static IReadOnlyList<string> CompleteSidecarIds { get; } =
        ["eventstore", "eventstore-admin", "eventstore-admin-ui", "memories", "parties", "sample", "sample-blazor-ui", "tenants"];

    /// <summary>Starts the topology with the current test's cancellation token.</summary>
    public ValueTask InitializeAsync() => InitializeAsync(TestContext.Current.CancellationToken);

    /// <summary>Starts the topology within a bounded lifetime linked to caller cancellation.</summary>
    internal async ValueTask InitializeAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (ObserveOwnershipProgressAsync is not null) { await ObserveOwnershipProgressAsync().ConfigureAwait(false); }
            // Check the finite published-4.2 profile before control-plane or application effects.
            InitializationPhase = "managed-runtime-preflight";
            await PartiesPublished42ManagedRuntime.RequireAsync(cancellationToken).ConfigureAwait(false);

            // 5-minute timeout for full Aspire topology startup including DAPR sidecar
            // initialization and health check stabilization.
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromMinutes(5));

            if (_prepareCiBootstrap)
            {
                InitializationPhase = "owned-control-plane-bootstrap";
                Session.ReleaseControlPlaneListeners();
                await PrepareCiDaprMtlsAsync(cts.Token).ConfigureAwait(false);
                if (ObserveOwnershipProgressAsync is not null) { await ObserveOwnershipProgressAsync().ConfigureAwait(false); }
            }

            InitializationPhase = "create-builder";
            Session.ReleaseApplicationListeners();
            _builder = await _createBuilder(Session, cts.Token).ConfigureAwait(false);
            // The runner owns console cancellation. A competing ConsoleLifetime
            // stops Aspire notifications before the runner's finally can settle
            // pending starts and quiesce workers against live backing services.
            // Explicit fixture StopAsync/DisposeAsync still owns host shutdown.
            _builder.Services.Replace(ServiceDescriptor.Singleton<IHostLifetime, PartiesTopologyLifetime>());
            if (OperatingSystem.IsLinux())
            {
                // The mTLS session launcher already execs daprd in place. Run every ordinary CLI under this
                // fixture's subreaper, so a runtime orphaned before the first observation stays a child of the
                // observed wrapper PID. Without an installed CLI the hosting integration keeps its own refusal.
                _ = _builder.Services.PostConfigure<DaprOptions>(options =>
                {
                    if (Path.GetFileName(options.DaprPath) != "dapr-session"
                        && !PartiesDaprCliSubreaper.IsLauncher(options.DaprPath)
                        && (options.DaprPath ?? PartiesDaprCliSubreaper.ResolveDefaultCli()) is { } cli)
                    {
                        _cliLauncherDirectory ??= Path.Combine(Path.GetTempPath(), $"parties-dapr-cli-{Guid.NewGuid():N}");
                        options.DaprPath = PartiesDaprCliSubreaper.Create(_cliLauncherDirectory, Path.GetFullPath(cli), s_cliTerminationGrace);
                    }
                });
            }
            bool privateCatalogUi = PartiesCatalogParticipantStartup.HasModeledAdminUi(_builder.Resources);

            PartiesMtlsProfile.ConfigureInternalGrpcEndpoints(_builder, Session);
            PartiesMtlsProfile.ConfigureAdminServerSidecarEndpoint(_builder);
            PartiesMtlsProfile.ConfigureAppChannelEndpoint(_builder, "eventstore");
            if (_completeMtlsProfile || _memoriesReadinessScope)
            {
                PartiesMtlsProfile.ConfigureAppChannelEndpoint(_builder, "memories");
            }
            _redis = PartiesTestRedis.Configure(_builder);
            if (_completeMtlsProfile)
            {
                PartiesMtlsProfile.ConfigureOptionalDependencies(_builder);
                IResourceBuilder<ParameterResource> token = _builder.AddParameter("fixture-parties-channel-token", _appChannelToken, secret: true);
                _ = _builder.CreateResourceBuilder<ProjectResource>("parties").WithEventStoreAppChannelToken(token);
                IResourceBuilder<ParameterResource> sampleToken = _builder.AddParameter("fixture-sample-channel-token",
                    Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), secret: true);
                _ = _builder.CreateResourceBuilder<ProjectResource>("sample").WithEventStoreAppChannelToken(sampleToken);
            }

            if (_completeMtlsProfile || privateCatalogUi)
            {
                PartiesMtlsProfile.ConfigureAppChannelEndpoint(_builder, "eventstore-admin-ui");
            }

            // The normal AppHost clears symmetric keys for its OIDC topology. Override
            // the test resources after model construction when Keycloak is disabled, or
            // bind them to an explicit OIDC authority when qualifying live asymmetric OIDC.
            foreach (string resourceName in new[] { "eventstore", "eventstore-admin", "parties", "parties-mcp", "tenants", "sample" })
            {
                if (resourceName == "sample" && !_completeMtlsProfile)
                {
                    continue;
                }
                if (_oidcAuthority is not null)
                {
                    _ = _builder.CreateResourceBuilder<ProjectResource>(resourceName)
                        .WithEnvironment("Authentication__JwtBearer__Authority", _oidcAuthority)
                        .WithEnvironment("Authentication__JwtBearer__SigningKey", string.Empty)
                        .WithEnvironment("Authentication__JwtBearer__Issuer", _oidcAuthority)
                        .WithEnvironment("Authentication__JwtBearer__AllowedAlgorithms__0", "RS256")
                        .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", "false")
                        // Keep internal Dapr workload-to-workload assertions on the dedicated
                        // internal contract so public Authentication:JwtBearer stays strictly
                        // pinned to the live RS256 OIDC authority without symmetric fallback.
                        .WithEnvironment("Authentication__WorkloadJwtBearer__Authority", string.Empty)
                        .WithEnvironment("Authentication__WorkloadJwtBearer__Issuer", JwtIssuer)
                        .WithEnvironment("Authentication__WorkloadJwtBearer__SigningKey", JwtSigningKey)
                        .WithEnvironment("Authentication__WorkloadJwtBearer__AllowedAlgorithms__0", "HS256")
                        .WithEnvironment("Authentication__WorkloadJwtBearer__Audience", Session.AppId(resourceName))
                        .WithEnvironment("Authentication__WorkloadJwtBearer__RequireHttpsMetadata", "false");
                }
                else
                {
                    _ = _builder.CreateResourceBuilder<ProjectResource>(resourceName)
                        .WithEnvironment("Authentication__JwtBearer__Authority", string.Empty)
                        .WithEnvironment("Authentication__JwtBearer__SigningKey", JwtSigningKey)
                        .WithEnvironment("Authentication__JwtBearer__AllowedAlgorithms__0", "HS256")
                        .WithEnvironment("Authentication__JwtBearer__Issuer", JwtIssuer)
                        .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", "false");
                }
            }

            if (_completeMtlsProfile)
            {
                // Sample commands/queries use the same real workload verifier as the domain hosts.
                // Accept only this fixture's gateway, whose workload id is session-suffixed.
                _ = _builder.CreateResourceBuilder<ProjectResource>("sample")
                    .WithEnvironment("Authentication__JwtBearer__Audience", "hexalith-eventstore")
                    .WithEnvironment("Authentication__Workload__AllowedCallers__0", Session.AppId("eventstore"));
            }
            if (_completeMtlsProfile || privateCatalogUi)
            {
                // Exercise the UI-owned bearer acquisition and SDK handlers against this
                // fixture's real protected APIs; development keys remain scoped to test resources.
                foreach (string ui in new[] { "eventstore-admin-ui", "sample-blazor-ui" }
                    .Where(name => _builder.Resources.OfType<ProjectResource>().Any(project => project.Name == name)))
                {
                    var receiver = _builder.CreateResourceBuilder<ProjectResource>(ui)
                        .WithEnvironment("EventStore__Authentication__Audience", "hexalith-eventstore");
                    if (_oidcAuthority is not null)
                    {
                        // Only the fixture's loopback realm needs HTTP discovery.
                        var authority = new Uri(_oidcAuthority);
                        _ = receiver
                            .WithEnvironment("EventStore__Authentication__Authority", _oidcAuthority)
                            .WithEnvironment("EventStore__Authentication__Issuer", _oidcAuthority)
                            .WithEnvironment("EventStore__Authentication__SigningKey", string.Empty)
                            .WithEnvironment("EventStore__Authentication__AllowedAlgorithms__0", "RS256")
                            .WithEnvironment("EventStore__Authentication__RequireHttpsMetadata",
                                authority.IsLoopback && authority.Scheme == Uri.UriSchemeHttp ? "false" : "true");
                        continue;
                    }

                    _ = receiver.WithEnvironment("EventStore__Authentication__Authority", string.Empty)
                        .WithEnvironment("EventStore__Authentication__SigningKey", JwtSigningKey)
                        .WithEnvironment("EventStore__Authentication__AllowedAlgorithms__0", "HS256")
                        .WithEnvironment("EventStore__Authentication__Issuer", JwtIssuer)
                        .WithEnvironment("EventStore__Authentication__Subject", PartiesTenantBootstrapHost.UserId)
                        .WithEnvironment("EventStore__Authentication__Tenants__0", PartiesTenantBootstrapHost.TenantId)
                        .WithEnvironment("EventStore__Counter__TenantId", PartiesTenantBootstrapHost.TenantId)
                        .WithEnvironment("EventStore__Authentication__Domains__0", "counter")
                        .WithEnvironment("EventStore__Authentication__Permissions__0", "admin:read")
                        .WithEnvironment("EventStore__Authentication__Permissions__1", "query:read");
                }
            }

            _ = _builder.CreateResourceBuilder<ProjectResource>("eventstore")
                .WithEnvironment("EventStore__Actors__AggregateActorTypeName", "AggregateActor");
            foreach (ProjectResource project in _builder.Resources.OfType<ProjectResource>())
            {
                _ = _builder.CreateResourceBuilder(project)
                    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
                    .WithEnvironment("DOTNET_ENVIRONMENT", "Development");
                if (PartiesPublished42ManagedRuntime.IsSelected)
                {
                    _ = _builder.CreateResourceBuilder(project).WithEnvironment("DOTNET_ROLL_FORWARD", "LatestMajor");
                }
            }

            foreach (IResource resource in _builder.Resources.Cast<IResource>().Concat(
                _builder.Resources.SelectMany(resource => resource.Annotations.OfType<DaprSidecarAnnotation>())
                    .Select(annotation => (IResource)annotation.Sidecar)))
            {
                if (resource is ProjectResource or ExecutableResource or IDaprSidecarResource)
                {
                    resource.Annotations.Add(new EnvironmentCallbackAnnotation(context =>
                        context.EnvironmentVariables[WorkerOwnershipVariable] = WorkerOwnershipMarker));
                }
            }

            foreach (ContainerResource container in _builder.Resources.OfType<ContainerResource>())
            {
                _ = _builder.CreateResourceBuilder(container).WithContainerRuntimeArgs("--label", "hexalith.parties.test.owner=" + WorkerOwnershipMarker,
                    "--label", "hexalith.parties.test.session=" + Session.Id);
            }

            _builder.Services.AddLogging(logging =>
            {
                logging.SetMinimumLevel(LogLevel.Warning);
                logging.AddFilter(_builder.Environment.ApplicationName, LogLevel.Information);
                logging.AddFilter("Aspire.", LogLevel.Warning);
            });

            _builder.Eventing.Subscribe<BeforeStartEvent>((_, _) =>
            {
                AdmitStartup();
                _beforeStart.TrySetResult();
                if (_app is not null && !_workersQuiesced && _workerObservation is null)
                {
                    _workerObservationCancellation = new CancellationTokenSource();
                    _workerObservation = ObserveOwnedWorkersAsync(_app, _workerObservationCancellation.Token);
                }
                return Task.CompletedTask;
            });
#if HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS
            // The SDK observes the actual selected owner transport. Enroll only after
            // this fixture has supplied its new backend and final endpoint overrides.
            InitializationPhase = "finalize-package-catalog";
            await apphost::Hexalith.Parties.AppHost.PartiesDevelopmentCatalogBootstrap.CompleteOwnedTestModelAsync(
                _builder, _redis ?? throw new InvalidOperationException("The fixture's fresh Redis resource is unavailable."), cts.Token).ConfigureAwait(false);
#endif
            InitializationPhase = "build-application";
            _app = await _builder.BuildAsync(cts.Token).ConfigureAwait(false);
            if (ObserveOwnershipProgressAsync is not null) { await ObserveOwnershipProgressAsync().ConfigureAwait(false); }
            InitializationPhase = "start-application";
            await PartiesCatalogParticipantStartup.StartAsync(_builder, _app, _startApplication, _beforeStart.Task,
                legacyComplete: _completeMtlsProfile && !_memoriesReadinessScope, cts.Token).ConfigureAwait(false);
            if (_completeMtlsProfile && !_memoriesReadinessScope)
            {
                await WaitForAllSidecarsAsync(cts.Token).ConfigureAwait(false);
            }

            if (_memoriesReadinessScope)
            {
                // This explicitly named scope qualifies Memories workflow/persistence only.
                // The ordinary and complete topology paths retain their Parties/Tenants gates.
                InitializationPhase = "target-sidecars";
                await WaitForSidecarsAsync(["eventstore", "memories", "memories-domain-service"], cts.Token).ConfigureAwait(false);
                InitializationPhase = "eventstore-alive";
                _eventStoreClient = _app.CreateHttpClient("eventstore");
                _eventStoreClient.Timeout = TimeSpan.FromSeconds(60);
                await WaitForEndpointAsync(_eventStoreClient, "/alive", [HttpStatusCode.OK], TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(3), cts.Token).ConfigureAwait(false);
                InitializationPhase = "writer-protocol-activation";
                string selectedCommit = await ProjectionDeliveryWriterProtocolTestLease
                    .ReadExactSourceCommitAsync(FindRepositoryRoot(), cts.Token).ConfigureAwait(false);
                await ProjectionDeliveryWriterProtocolTestLease.ActivateAsync(
                    $"{_redis.GetEndpoint("tcp").Host}:{_redis.GetEndpoint("tcp").Port}",
                    await GetRedisPasswordAsync(cts.Token).ConfigureAwait(false), _eventStoreClient, CreateAdministratorToken(),
                    selectedCommit, "disposable-memories-workflow-fixture-backup", cts.Token).ConfigureAwait(false);
                InitializationPhase = "eventstore-resource-health";
                await _app.ResourceNotifications.WaitForResourceHealthyAsync("eventstore", cts.Token).ConfigureAwait(false);
                InitializationPhase = "memories-resource-health";
                await _app.ResourceNotifications.WaitForResourceHealthyAsync("memories", cts.Token).ConfigureAwait(false);
                InitializationPhase = "memories-domain-service-resource-health";
                await _app.ResourceNotifications.WaitForResourceHealthyAsync("memories-domain-service", cts.Token).ConfigureAwait(false);
                using HttpClient domainService = _app.CreateHttpClient("memories-domain-service");
                using HttpClient memories = _app.CreateHttpClient("memories");
                InitializationPhase = "target-ready-endpoints";
                await WaitForEndpointAsync(_eventStoreClient, "/ready", [HttpStatusCode.OK], TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(3), cts.Token).ConfigureAwait(false);
                await WaitForEndpointAsync(memories, "/ready", [HttpStatusCode.OK], TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(3), cts.Token).ConfigureAwait(false);
                await WaitForEndpointAsync(domainService, "/ready", [HttpStatusCode.OK], TimeSpan.FromMinutes(2), TimeSpan.FromSeconds(3), cts.Token).ConfigureAwait(false);
                IsAvailable = true;
                return;
            }

            // Complete and Memories profiles already validated their gateway sidecar.
            // The ordinary profile must also reject an empty command-actor registry.
            if (!_completeMtlsProfile)
            {
                await WaitForSidecarsAsync(["eventstore"], cts.Token).ConfigureAwait(false);
            }

            InitializationPhase = "parties-resource-health";
            // Wait for parties to be healthy. This includes the DAPR health checks
            // (sidecar, state store, pub/sub) becoming healthy after sidecar initialization.
            await _app.ResourceNotifications
                .WaitForResourceHealthyAsync("parties", cts.Token)
                .WaitAsync(TimeSpan.FromMinutes(5), cts.Token)
                .ConfigureAwait(false);
            InitializationPhase = "eventstore-resource-health";
            await _app.ResourceNotifications
                .WaitForResourceHealthyAsync("eventstore", cts.Token)
                .WaitAsync(TimeSpan.FromMinutes(5), cts.Token)
                .ConfigureAwait(false);

            _partiesClient = _app.CreateHttpClient("parties");
            _partiesClient.Timeout = TimeSpan.FromSeconds(60);
            _eventStoreClient = _app.CreateHttpClient("eventstore");
            _eventStoreClient.Timeout = TimeSpan.FromSeconds(60);

            InitializationPhase = "writer-protocol-activation";
            // The disposable topology starts with no v2 writer cutover. Activate through
            // EventStore's operator API; shared developer Redis is never contacted.
            string sourceCommit = await ProjectionDeliveryWriterProtocolTestLease
                .ReadExactSourceCommitAsync(FindRepositoryRoot(), cts.Token)
                .ConfigureAwait(false);
            string adminToken = _adminTokenProvider is not null
                ? await _adminTokenProvider(cts.Token).ConfigureAwait(false)
                : CreateAdministratorToken();
            await ProjectionDeliveryWriterProtocolTestLease.ActivateAsync(
                $"{_redis.GetEndpoint("tcp").Host}:{_redis.GetEndpoint("tcp").Port}",
                await GetRedisPasswordAsync(cts.Token).ConfigureAwait(false),
                _eventStoreClient,
                adminToken,
                sourceCommit,
                "disposable-parties-aspire-fixture-backup",
                cts.Token).ConfigureAwait(false);

            InitializationPhase = "parties-health-endpoint";
            // Wait for the /health endpoint to actually return 200 via HTTP.
            await WaitForEndpointAsync(
                _partiesClient,
                "/health",
                [HttpStatusCode.OK],
                TimeSpan.FromMinutes(3),
                TimeSpan.FromSeconds(3), cts.Token).ConfigureAwait(false);
            InitializationPhase = "eventstore-health-endpoint";
            await WaitForEndpointAsync(
                _eventStoreClient,
                "/health",
                [HttpStatusCode.OK],
                TimeSpan.FromMinutes(3),
                TimeSpan.FromSeconds(3), cts.Token).ConfigureAwait(false);

            if (_completeMtlsProfile)
            {
                InitializationPhase = "tenant-bootstrap";
                TenantBootstrapHost = await PartiesTenantBootstrapHost.StartAsync(_appChannelToken, cts.Token).ConfigureAwait(false);
                using HttpClient localClient = TenantBootstrapHost.CreateClient();
                await PartiesTenantBootstrapHost.SeedAsync(_partiesClient, _appChannelToken, cts.Token).ConfigureAwait(false);
                await PartiesTenantBootstrapHost.SeedAsync(localClient, _appChannelToken, cts.Token).ConfigureAwait(false);
                if (_extraTenantMembers is { Count: > 0 })
                {
                    await PartiesTenantBootstrapHost.SeedMembersAsync(_partiesClient, _appChannelToken, _extraTenantMembers, cts.Token).ConfigureAwait(false);
                    await PartiesTenantBootstrapHost.SeedMembersAsync(localClient, _appChannelToken, _extraTenantMembers, cts.Token).ConfigureAwait(false);
                }
            }
            IsAvailable = true;
        }
        catch (Exception ex)
        {
            BeginCleanup();
            IsAvailable = false;
            _initializationFailure = ex;
            UnavailableReason = $"{InitializationPhase}: {ex.GetType().Name}: {ex.Message}";
            UnavailableReason += await PartiesStartupFailureDiagnostics.DescribeAsync(_app).ConfigureAwait(false);
            Exception? observationFailure = null;
            try
            {
                if (ObserveOwnershipProgressAsync is not null) { await ObserveOwnershipProgressAsync().ConfigureAwait(false); }
                if (ObserveInitializationFailureAsync is not null)
                {
                    await ObserveInitializationFailureAsync(ex).ConfigureAwait(false);
                }
            }
            catch (Exception failure) { observationFailure = failure; UnavailableReason += "; ownership observation: " + failure.Message; }
            if (observationFailure is not null) { _initializationFailure = new AggregateException(ex, observationFailure); }
            // Tear down partial startup immediately; no test can use an unavailable fixture.
            try
            {
                await DisposeApplicationAsync().ConfigureAwait(false);
            }
            catch (Exception cleanupException)
            {
                UnavailableReason += $"; topology cleanup failed: {cleanupException}";
            }
        }
    }

    /// <summary>Rejects tenant-dependent tests using the ordinary unseeded health profile.</summary>
    /// <remarks>Tenant bootstrap qualification uses the explicit complete mTLS profile and its
    /// registered subscription handler; ordinary shared health fixtures remain unseeded.</remarks>
    /// <exception cref="InvalidOperationException">The ordinary profile has no seeded tenant context.</exception>
    public static void RequireSeededTenants() => throw new InvalidOperationException(
        "The ordinary PartiesAspireTopologyFixture health profile does not seed tenants. "
        + "Use the explicit complete mTLS qualification profile and authenticated subscription "
        + "bootstrap when testing tenant access. Health/ready/alive endpoints do not require seeded tenants.");

    public async ValueTask DisposeAsync()
    {
        try { await DisposeApplicationAsync().ConfigureAwait(false); }
        catch (Exception cleanupException) when (_initializationFailure is not null)
        {
            throw new AggregateException("Topology initialization and owned cleanup both failed at " + InitializationPhase + ".",
                _initializationFailure, cleanupException);
        }
        finally { Session.Dispose(); }
    }

    /// <summary>Reads the invocation cap applied to this fixture's actual modeled private gateway.</summary>
    internal async Task<int> GatewayInvocationTimeoutSecondsAsync(CancellationToken cancellationToken)
    {
        ProjectResource gateway = App.Services.GetRequiredService<DistributedApplicationModel>().Resources.OfType<ProjectResource>().Single(resource => resource.Name == "eventstore");
        EnvironmentCallbackContext context = new(_builder!.ExecutionContext, gateway, new Dictionary<string, object>(), cancellationToken);
        foreach (EnvironmentCallbackAnnotation callback in gateway.Annotations.OfType<EnvironmentCallbackAnnotation>())
        {
            await callback.Callback(context).ConfigureAwait(false);
        }
        return int.Parse((string)context.EnvironmentVariables["EventStore__DomainServices__InvocationTimeoutSeconds"], System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Creates an HTTP client for the named project's own Dapr metadata/invocation API.</summary>
    internal HttpClient CreateSidecarClient(string appId)
    {
        ProjectResource project = App.Services.GetRequiredService<DistributedApplicationModel>().Resources.OfType<ProjectResource>().Single(resource => resource.Name == appId);
        DaprSidecarAnnotation sidecar = project.Annotations.OfType<DaprSidecarAnnotation>().Single();
        string cliName = sidecar.Sidecar.Name + "-cli";
        ExecutableResource cli = App.Services.GetRequiredService<DistributedApplicationModel>().Resources.OfType<ExecutableResource>().Single(resource => resource.Name == cliName);
        HttpClient client = App.CreateHttpClient(cliName, "http");
        string? apiToken = ResolveModeledSidecarApiTokenAsync(_builder!.ExecutionContext, cli, TestContext.Current.CancellationToken).GetAwaiter().GetResult();
        if (_sidecarApiTokens?.TryGetValue(appId, out string? expected) == true && apiToken != expected)
        {
            client.Dispose();
            throw new InvalidOperationException("The actual modeled sidecar API token differs from the fixture override.");
        }
        if (!string.IsNullOrEmpty(apiToken)) { client.DefaultRequestHeaders.Add("dapr-api-token", apiToken); }
        return client;
    }

    /// <summary>Resolves only the effective modeled API credential, including secret parameters and later fixture overrides.</summary>
    internal static async Task<string?> ResolveModeledSidecarApiTokenAsync(DistributedApplicationExecutionContext executionContext,
        IResource sidecar, CancellationToken cancellationToken)
    {
        EnvironmentCallbackContext context = new(executionContext, sidecar, new Dictionary<string, object>(), cancellationToken);
        foreach (EnvironmentCallbackAnnotation callback in sidecar.Annotations.OfType<EnvironmentCallbackAnnotation>())
        {
            await callback.Callback(context).ConfigureAwait(false);
        }
        if (!context.EnvironmentVariables.TryGetValue("DAPR_API_TOKEN", out object? value)) { return null; }
        return value switch
        {
            string text => text,
            IValueProvider provider => await provider.GetValueAsync(cancellationToken).ConfigureAwait(false),
            _ => throw new InvalidOperationException("The modeled sidecar API token has an unsupported value provider."),
        };
    }

    /// <summary>Reads one exact private Redis key, never using scans or shared developer state.</summary>
    internal async Task<string?> ReadRedisDataAsync(string key, CancellationToken cancellationToken)
    {
        if (_redis is null) { throw new InvalidOperationException("The session has no owned Redis."); }
        using IConnectionMultiplexer redis = await ConnectionMultiplexer.ConnectAsync(new ConfigurationOptions
        {
            EndPoints = { $"{_redis.GetEndpoint("tcp").Host}:{_redis.GetEndpoint("tcp").Port}" },
            Password = await GetRedisPasswordAsync(cancellationToken).ConfigureAwait(false),
            ConnectTimeout = 5000, SyncTimeout = 5000, AbortOnConnectFail = true, AllowAdmin = false,
        }).WaitAsync(cancellationToken).ConfigureAwait(false);
        RedisValue value = await redis.GetDatabase().HashGetAsync(key, "data").WaitAsync(cancellationToken).ConfigureAwait(false);
        return value.IsNull ? null : value.ToString();
    }

    private async Task<string> GetRedisPasswordAsync(CancellationToken cancellationToken)
    {
        IResourceBuilder<ContainerResource> redis = _redis ?? throw new InvalidOperationException("The session has no owned Redis.");
        ParameterResource password = redis.ApplicationBuilder.Resources.OfType<ParameterResource>()
            .Single(parameter => parameter.Name == PartiesTestRedis.PasswordParameterName);
        return await password.GetValueAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The session has no owned Redis password.");
    }

    /// <summary>Reads actor-owned metadata and every exact event key independently of command status.</summary>
    internal async Task<(AggregateMetadata Metadata, EventEnvelope[] Events)> ReadStoredStreamAsync(AggregateIdentity identity, CancellationToken cancellationToken)
    {
        string prefix = $"{Session.AppId("eventstore")}||AggregateActor||{identity.ActorId}||";
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        string metadataJson = await ReadRedisDataAsync(prefix + identity.MetadataKey, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The exact aggregate metadata key has no persisted bytes.");
        AggregateMetadata metadata = JsonSerializer.Deserialize<AggregateMetadata>(metadataJson, options)
            ?? throw new InvalidOperationException("The aggregate metadata could not be deserialized.");
        if (metadata.CurrentSequence < 1 || metadata.CurrentSequence > 100 || metadata.RetainedFloor != 1)
        {
            throw new InvalidOperationException("A fresh synthetic create must have a bounded, complete persisted stream.");
        }
        var events = new List<EventEnvelope>();
        for (long sequence = 1; sequence <= metadata.CurrentSequence; sequence++)
        {
            string json = await ReadRedisDataAsync(prefix + identity.EventStreamKeyPrefix + sequence, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("An exact aggregate event key has no persisted bytes.");
            events.Add(JsonSerializer.Deserialize<EventEnvelope>(json, options)
                ?? throw new InvalidOperationException("A persisted event envelope could not be deserialized."));
        }
        return (metadata, events.ToArray());
    }

    /// <summary>Requires Dapr to have ingested the gateway actor configuration before commands run.</summary>
    /// <param name="metadata">Metadata returned by the gateway's own Dapr sidecar.</param>
    internal static void RequireGatewayActorRegistration(JsonElement metadata)
    {
        if (metadata.TryGetProperty("actors", out JsonElement actors) && actors.ValueKind == JsonValueKind.Array
            && actors.EnumerateArray().Any(actor => actor.ValueKind == JsonValueKind.Object
                && actor.TryGetProperty("type", out JsonElement type) && type.ValueKind == JsonValueKind.String
                && type.GetString() == "AggregateActor"))
        {
            return;
        }
        throw new InvalidOperationException("Gateway sidecar has not registered required actor type 'AggregateActor'.");
    }

    private async Task WaitForAllSidecarsAsync(CancellationToken cancellationToken)
    {
        string[] actual = App.Services.GetRequiredService<DistributedApplicationModel>().Resources.OfType<ProjectResource>()
            .SelectMany(project => project.Annotations.OfType<DaprSidecarAnnotation>())
            .Select(sidecar => sidecar.Sidecar.Annotations.OfType<DaprSidecarOptionsAnnotation>().Single().Options.AppId!)
            .Order(StringComparer.Ordinal).ToArray();
        if (!actual.SequenceEqual(CompleteSidecarIds.Select(Session.AppId).Order(StringComparer.Ordinal)))
        {
            throw new InvalidOperationException("The complete mTLS model does not contain the exact eight expected sidecars.");
        }
        await WaitForSidecarsAsync(CompleteSidecarIds, cancellationToken).ConfigureAwait(false);
    }

    private async Task WaitForSidecarsAsync(IReadOnlyList<string> appIds, CancellationToken cancellationToken)
    {
        foreach (string appId in appIds)
        {
            InitializationPhase = $"sidecar-{appId}";
            using HttpClient client = CreateSidecarClient(appId);
            // Cold external hosts build on first launch. Give each sidecar the remaining
            // shared startup budget; the caller's five-minute deadline still bounds the whole topology.
            await WaitForEndpointAsync(client, "/v1.0/healthz", [HttpStatusCode.NoContent],
                TimeSpan.FromMinutes(5), TimeSpan.FromMilliseconds(250), cancellationToken).ConfigureAwait(false);
            using JsonDocument metadata = await client.GetFromJsonAsync<JsonDocument>("/v1.0/metadata", cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException($"Sidecar '{appId}' returned no metadata.");
            if (metadata.RootElement.GetProperty("id").GetString() != Session.AppId(appId))
            {
                throw new InvalidOperationException($"Sidecar '{appId}' returned another application's metadata.");
            }
            if (appId == "eventstore")
            {
                RequireGatewayActorRegistration(metadata.RootElement);
            }
        }
    }

    private async Task DisposeApplicationAsync()
    {
        BeginCleanup();
        _partiesClient?.Dispose();
        _eventStoreClient?.Dispose();
        // Both attempts to drain the live resource model share the same deadline.
        using var quiescence = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        async Task PrepareSdkShutdownAsync(DistributedApplication app)
        {
            if (_sdkShutdownStarted)
            {
                // StopAsync can already have disposed the model. Refresh process ownership
                // independently of the time Aspire spent stopping its host.
                await ConfirmExitAfterSdkShutdownAsync().ConfigureAwait(false);
                return;
            }
            if (!_workersQuiesced) { await QuiesceOwnedWorkersAsync(app, quiescence.Token).ConfigureAwait(false); }
            await ConfirmOwnedWorkersStoppedAsync(quiescence.Token).ConfigureAwait(false);
            _sdkShutdownStarted = true;
        }

        async Task ConfirmExitAfterSdkShutdownAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await ConfirmOwnedWorkersStoppedAsync(timeout.Token).ConfigureAwait(false);
        }

        await PartiesTopologyCleanup.RunAsync(
            async () =>
            {
                if (_app is not null && !_sdkShutdownStarted)
                {
                    await PrepareSdkShutdownAsync(_app).ConfigureAwait(false);
                    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                    await _app.StopAsync(timeout.Token).ConfigureAwait(false);
                }
            },
            async () =>
            {
                if (_app is not null)
                {
                    await PrepareSdkShutdownAsync(_app).ConfigureAwait(false);
                    await _app.DisposeAsync().ConfigureAwait(false);
                    _app = null;
                    _stoppedWorkerNames.Clear();
                }
            },
            async () =>
            {
                if (_builder is not null)
                {
                    if (_app is not null)
                    {
                        // Application disposal failed. Keep the builder and its resources for retry.
                        return;
                    }
                    try
                    {
#if HEXALITH_EVENTSTORE_QUERY_SELECTOR_BINDINGS
                        // A Build fault leaves no application DI to dispose the catalog subscriber, and a
                        // built application's DI can finish disposing it only after this cleanup returns.
                        // Release the owned composition now; a later DI disposal is a no-op.
                        await apphost::Hexalith.Parties.AppHost.PartiesDevelopmentCatalogBootstrap
                            .ReleaseUnstartedOwnedTestModelAsync(_builder).ConfigureAwait(false);
#endif
                    }
                    finally
                    {
                        await _builder.DisposeAsync().ConfigureAwait(false);
                        _builder = null;
                    }
                }
            },
            async () =>
            {
                if (_app is not null) { return; }
                // SDK disposal can outlive the original worker drain budget.
                await ConfirmExitAfterSdkShutdownAsync().ConfigureAwait(false);
                await CleanupCiDaprMtlsAsync().ConfigureAwait(false);
                if (_workerObservationCancellation is not null)
                {
                    await _workerObservationCancellation.CancelAsync().ConfigureAwait(false);
                    if (_workerObservation is not null) { await _workerObservation.ConfigureAwait(false); }
                    _workerObservationCancellation.Dispose();
                    _workerObservationCancellation = null;
                    _workerObservation = null;
                }
                // Every launched worker has exited. The private launcher is best-effort litter, never a cleanup failure.
                if (_cliLauncherDirectory is { } launcherDirectory)
                {
                    try { Directory.Delete(launcherDirectory, recursive: true); }
                    catch (DirectoryNotFoundException) { }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
                _ownedWorkers.Clear();
                _workerResourceNames = null;
            },
            async () =>
            {
                if (TenantBootstrapHost is not null)
                {
                    await TenantBootstrapHost.DisposeAsync().ConfigureAwait(false);
                    TenantBootstrapHost = null;
                }
            }).ConfigureAwait(false);
    }

    /// <summary>Enrolls a directly launched consumer/bootstrap lifetime through the existing birth and marker checks.</summary>
    internal void CaptureOwnedWorker(int processId)
    {
        _workersQuiesced = false;
        if (ReadWorkerStartIdentity(processId) is long started) { CaptureOwnedProcessTree(processId, started); }
    }

    // This is deliberately a teardown refresh, not work for the ten-millisecond model observer.
    private void RefreshMarkedWorkers(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsLinux()) { return; }
        foreach (string directory in Directory.EnumerateDirectories("/proc"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!int.TryParse(Path.GetFileName(directory), out int pid) || pid == Environment.ProcessId) { continue; }
            if (ReadLinuxWorkerIdentity(pid) is { } identity && IsOwnedLifetime(pid, identity.Started))
            { CaptureOwnedProcessTree(pid, identity.Started); }
        }
    }

    internal void CaptureOwnedWorkers(DistributedApplication application)
    {
        DistributedApplicationModel model = application.Services.GetRequiredService<DistributedApplicationModel>();
        // The first observation runs synchronously in BeforeStartEvent, before workers
        // launch. Keep declared names and planned Dapr CLI names while Aspire adds its
        // generated resources; enumerating that live collection on later ticks races startup.
        string[] names = _workerResourceNames ??= model.Resources.Select(resource => resource.Name)
            .Concat(model.Resources.SelectMany(resource => resource.Annotations.OfType<DaprSidecarAnnotation>())
                .Select(sidecar => sidecar.Sidecar.Name + "-cli"))
            .Distinct(StringComparer.Ordinal).ToArray();
        foreach (string name in names)
        {
            if (!application.ResourceNotifications.TryGetCurrentState(name, out ResourceEvent? state)) { continue; }
            object? value = state.Snapshot.Properties.FirstOrDefault(property => property.Name == "executable.pid")?.Value;
            if (value is null || !int.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out int id)) { continue; }
            if (OperatingSystem.IsLinux() && (state.Snapshot.State?.Text == KnownResourceStates.Exited || state.Snapshot.State?.Text == KnownResourceStates.Finished
                || state.Snapshot.State?.Text == KnownResourceStates.FailedToStart || state.Snapshot.State?.Text == KnownResourceStates.NotStarted)) { continue; }
            if (ReadWorkerStartIdentity(id) is long started) { CaptureOwnedProcessTree(id, started); }
        }
        foreach ((int id, long started) in _ownedWorkers.ToArray()) { CaptureOwnedProcessTree(id, started); }
    }

    /// <summary>Retains runtime identities observed while a CLI wrapper is still alive.</summary>
    private async Task ObserveOwnedWorkersAsync(DistributedApplication application, CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(10));
        try
        {
            do { CaptureOwnedWorkers(application); }
            while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    /// <summary>Captures only descendants of the exact previously observed OS lifetime.</summary>
    private void CaptureOwnedProcessTree(int id, long started)
    {
        bool linux = OperatingSystem.IsLinux();
        // Other platforms retain the existing root exit/SDK-stop observation;
        // only Linux establishes inherited custody and follows descendants.
        if (linux ? !IsOwnedLifetime(id, started) : !IsWorkerRunning(id, started)) { return; }
        _ownedWorkers.AddOrUpdate(id, started, (_, previous) =>
        {
            if (previous == started) { return previous; }
            return (linux ? IsOwnedLifetime(id, started) : IsWorkerRunning(id, started)) ? started : previous;
        });
        if (!linux) { return; }
        try
        {
            foreach (string task in Directory.EnumerateDirectories($"/proc/{id}/task"))
            {
                foreach (string child in File.ReadAllText(Path.Combine(task, "children")).Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    int childId = int.Parse(child, System.Globalization.CultureInfo.InvariantCulture);
                    if (ReadLinuxWorkerIdentity(childId) is { } childIdentity && childIdentity.Parent == id
                        && childIdentity.Started >= started && IsOwnedLifetime(id, started)
                        && IsOwnedLifetime(childId, childIdentity.Started, id))
                    {
                        CaptureOwnedProcessTree(childId, childIdentity.Started);
                    }
                }
            }
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }

    private void TerminateOwnedWorkers()
    {
        if (!OperatingSystem.IsLinux()) { return; }
        foreach ((int id, long started) in _ownedWorkers.ToArray())
        {
            if (!IsOwnedLifetime(id, started)) { continue; }
            try
            {
                using Process process = Process.GetProcessById(id);
                // Do not name-match or sweep a process group after its leader exits.
                // Every target was observed before loss and still has its captured identity.
                if (IsOwnedLifetime(id, started)) { process.Kill(); }
            }
            catch (ArgumentException) { }
            catch (InvalidOperationException) when (!IsWorkerRunning(id, started)) { }
            catch (System.ComponentModel.Win32Exception) when (!IsWorkerRunning(id, started)) { }
        }
    }

    // A snapshot/children PID is only a hint. Require the fixture's launch marker,
    // coherent kernel lifetime and (during descendant discovery) the same parent.
    private bool IsOwnedLifetime(int id, long started, int? expectedParent = null)
    {
        if (!OperatingSystem.IsLinux()) { return false; }
        try
        {
            if (ReadLinuxWorkerIdentity(id) is not { } before || before.Started != started
                || (expectedParent is int expected && before.Parent != expected)) { return false; }
            string marker = WorkerOwnershipVariable + "=" + WorkerOwnershipMarker;
            bool owned = File.ReadAllText($"/proc/{id}/environ").Split('\0').Contains(marker, StringComparer.Ordinal);
            return owned && ReadLinuxWorkerIdentity(id) == before;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    private static (long Started, int Parent)? ReadLinuxWorkerIdentity(int id)
    {
        try
        {
            string stat = File.ReadAllText($"/proc/{id}/stat");
            string[] fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return fields[0] is "Z" or "X" ? null
                : (long.Parse(fields[19], System.Globalization.CultureInfo.InvariantCulture),
                   int.Parse(fields[1], System.Globalization.CultureInfo.InvariantCulture));
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    /// <summary>Atomically admits an SDK start before cleanup can grant an unstarted-model proof.</summary>
    internal void AdmitStartup()
    {
        lock (_startupGate)
        {
            if (_cleanupStarted)
            {
                throw new InvalidOperationException("Owned topology startup was refused because cleanup already began; no late startup was admitted.");
            }
            _startupScheduled = true;
        }
    }

    private void BeginCleanup()
    {
        lock (_startupGate) { _cleanupStarted = true; }
    }

    private Task QuiesceOwnedWorkersAsync(DistributedApplication application, CancellationToken cancellationToken)
    {
        // A constructed model whose SDK StartAsync was never entered has no queued
        // launches. Preserve its existing disposal path without waiting for snapshots.
        if (!_startupScheduled) { _workersQuiesced = true; return Task.CompletedTask; }
        return QuiesceStartedWorkersAsync(application, cancellationToken);
    }

    /// <summary>Drains a started model, retaining completed stops across cleanup retries.</summary>
    /// <param name="application">The application whose workers remain owned.</param>
    /// <param name="cancellationToken">The cumulative cleanup-attempt deadline.</param>
    internal async Task QuiesceStartedWorkersAsync(DistributedApplication application, CancellationToken cancellationToken)
    {
        _workersQuiesced = false;
        RefreshMarkedWorkers(cancellationToken);
        if (_workerObservation is { IsFaulted: true }) { await _workerObservation.ConfigureAwait(false); }
        ResourceCommandService commands = application.Services.GetRequiredService<ResourceCommandService>();
        DistributedApplicationModel model = application.Services.GetRequiredService<DistributedApplicationModel>();
        string[] hosts = model.Resources.OfType<ProjectResource>().Select(resource => resource.Name).ToArray();
        HashSet<string> sidecarNames = model.Resources.SelectMany(resource => resource.Annotations.OfType<DaprSidecarAnnotation>())
            .Select(sidecar => sidecar.Sidecar.Name + "-cli").ToHashSet(StringComparer.Ordinal);
        string? daprPath = application.Services.GetService<IOptions<DaprOptions>>()?.Value.DaprPath;
        bool directRuntimeLauncher = Path.GetFileName(daprPath) == "dapr-session";
        // An ordinary CLI under the fixture's subreaper keeps every orphan as a child of the observed wrapper PID.
        string? subreaperLauncher = PartiesDaprCliSubreaper.IsLauncher(daprPath) ? daprPath : null;
        string[] executables = model.Resources.OfType<ExecutableResource>().Select(resource => resource.Name)
            .Concat(sidecarNames)
            .Distinct(StringComparer.Ordinal).ToArray();
        // An SDK stop can leave an exited worker Unknown with stop disabled. Keep
        // its completed stop across observer failures until this app is disposed.
        HashSet<string> stoppedNames = _stoppedWorkerNames;
        using var observations = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Keep dependencies available until every scheduled worker has a stable
            // stopped state or an enabled stop command. Absent/Waiting/Starting and
            // disabled-stop snapshots cannot authorize infrastructure removal.
            await WaitForPendingStartsAsync(application.ResourceNotifications,
                hosts.Concat(executables).Where(name => !stoppedNames.Contains(name)), cancellationToken).ConfigureAwait(false);
            CaptureOwnedWorkers(application);
            if (!directRuntimeLauncher)
            {
                foreach (string name in sidecarNames.Where(name => !_stoppedWorkerNames.Contains(name)))
                {
                    if (application.ResourceNotifications.TryGetCurrentState(name, out ResourceEvent? sidecarState))
                    {
                        try { EnsureCliWrapperOwnership(sidecarState.Snapshot, subreaperLauncher); }
                        catch (InvalidOperationException)
                        {
                            TerminateOwnedWorkers();
                            await ConfirmOwnedWorkersStoppedAsync(cancellationToken).ConfigureAwait(false);
                            throw;
                        }
                    }
                }
            }
            // Hosts drain while their sidecars and backing services remain available.
            // Re-observe partial startup: a worker can become stoppable during this pass.
            await StopGroupAsync(hosts).ConfigureAwait(false);
            await StopGroupAsync(executables).ConfigureAwait(false);
            CaptureOwnedWorkers(application);
            TerminateOwnedWorkers();
            if (!_ownedWorkers.Any(worker => IsWorkerRunning(worker.Key, worker.Value))) { break; }
            await observations.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
        }
        while (true);

        async Task StopGroupAsync(string[] names)
        {
            Task<string?>[] stops = names.Where(name => !stoppedNames.Contains(name)).Select(StopAsync).ToArray();
            try
            {
                await Task.WhenAll(stops).ConfigureAwait(false);
            }
            finally
            {
                // WhenAll settles every sibling before throwing. Preserve successful
                // stop proofs even if another worker fails, with no concurrent writes.
                foreach (Task<string?> stop in stops)
                {
                    if (stop.IsCompletedSuccessfully && await stop.ConfigureAwait(false) is string name) { stoppedNames.Add(name); }
                }
            }
        }

        async Task<string?> StopAsync(string name)
        {
            if (!application.ResourceNotifications.TryGetCurrentState(name, out ResourceEvent? state)
                || !state.Snapshot.Commands.Any(command => command.Name == KnownResourceCommands.StopCommand
                    && command.State == ResourceCommandState.Enabled)) { return null; }
            if (sidecarNames.Contains(name) && !directRuntimeLauncher)
            {
                try { EnsureCliWrapperOwnership(state.Snapshot, subreaperLauncher); }
                catch (InvalidOperationException)
                {
                    TerminateOwnedWorkers();
                    await ConfirmOwnedWorkersStoppedAsync(cancellationToken).ConfigureAwait(false);
                    throw;
                }
            }
            object? pid = state.Snapshot.Properties.FirstOrDefault(property => property.Name == "executable.pid")?.Value;
            int.TryParse(Convert.ToString(pid, System.Globalization.CultureInfo.InvariantCulture), out int processId);
            long? started = _ownedWorkers.TryGetValue(processId, out long captured) ? captured : null;
            ExecuteCommandResult stopped = await commands.ExecuteCommandAsync(state.ResourceId, KnownResourceCommands.StopCommand, cancellationToken)
                .ConfigureAwait(false);
            // DCP can report an unsuccessful stop after an already exited executable's
            // status becomes Unknown. Only the exact observed OS exit resolves that race.
            if (!stopped.Success && (started is null || IsWorkerRunning(processId, started.Value)))
            {
                throw new InvalidOperationException("An owned worker stop command failed; topology ownership was retained.");
            }
            return name;
        }
        // Re-check any resource that changed lifecycle state during the stop passes.
        await WaitForPendingStartsAsync(application.ResourceNotifications,
            hosts.Concat(executables).Where(name => !stoppedNames.Contains(name)), cancellationToken).ConfigureAwait(false);
        CaptureOwnedWorkers(application);
        await ConfirmOwnedWorkersStoppedAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        if (ObserveQuiescenceAsync is not null) { await ObserveQuiescenceAsync(application, cancellationToken).ConfigureAwait(false); }
        if (_workerObservationCancellation is not null)
        {
            await _workerObservationCancellation.CancelAsync().ConfigureAwait(false);
            if (_workerObservation is not null) { await _workerObservation.ConfigureAwait(false); }
        }
        _workersQuiesced = true;
    }

    /// <summary>On Linux, fails closed when the ordinary CLI disappears before SDK-owned stop can prove custody.</summary>
    /// <param name="snapshot">The current ordinary CLI snapshot.</param>
    /// <param name="subreaperLauncher">The configured subreaper launcher, when the ordinary CLI runs under it.</param>
    internal void EnsureCliWrapperOwnership(CustomResourceSnapshot snapshot, string? subreaperLauncher = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        // Preserve SDK stop and root-exit observations elsewhere. This guard
        // and fallback containment qualify only Linux process ownership.
        if (!OperatingSystem.IsLinux()) { return; }
        if (snapshot.State?.Text == KnownResourceStates.NotStarted || snapshot.State?.Text == KnownResourceStates.FailedToStart) { return; }
        object? value = snapshot.Properties.FirstOrDefault(property => property.Name == "executable.pid")?.Value;
        if (value is null || !int.TryParse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture), out int pid)
            || !_ownedWorkers.TryGetValue(pid, out long started) || !IsOwnedLifetime(pid, started)
            || snapshot.State?.Text == KnownResourceStates.Exited || snapshot.State?.Text == KnownResourceStates.Finished)
        {
            throw new InvalidOperationException("An ordinary Dapr CLI wrapper exited before runtime custody could be proved; backing resources were retained. Polling does not qualify unobserved descendants.");
        }
        // Orphans are adopted by the observed PID only when it is the subreaper itself; any other wrapper keeps the
        // unqualified launch-to-first-observation race, so refuse it rather than infer containment.
        if (subreaperLauncher is not null && (!PartiesDaprCliSubreaper.IsRunning(pid, subreaperLauncher) || !IsOwnedLifetime(pid, started)))
        {
            throw new InvalidOperationException("The observed Dapr CLI wrapper is not this fixture's subreaper launcher; backing resources were retained.");
        }
    }

    /// <summary>Fences scheduled launches before their dependencies can be drained.</summary>
    /// <param name="notifications">The SDK's current owned-resource snapshots.</param>
    /// <param name="names">Workers not already stopped by this cleanup attempt.</param>
    /// <param name="cancellationToken">The cumulative cleanup-attempt deadline.</param>
    internal static async Task WaitForPendingStartsAsync(ResourceNotificationService notifications,
        IEnumerable<string> names, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string[] workers = names.Distinct(StringComparer.Ordinal).ToArray();
        using var observations = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        while (workers.Any(name => !notifications.TryGetCurrentState(name, out ResourceEvent? state)
            || !IsStoppedOrStoppable(state.Snapshot)))
        {
            await observations.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
        }

        static bool IsStoppedOrStoppable(CustomResourceSnapshot snapshot)
        {
            string? state = snapshot.State?.Text;
            return state == KnownResourceStates.NotStarted || state == KnownResourceStates.Finished
                || state == KnownResourceStates.Exited || state == KnownResourceStates.FailedToStart
                || snapshot.Commands.Any(command => command.Name == KnownResourceCommands.StopCommand
                    && command.State == ResourceCommandState.Enabled
                    && state != KnownResourceStates.Starting && state != KnownResourceStates.Waiting && state != KnownResourceStates.Building);
        }
    }

    /// <summary>Refreshes exact-marker orphan custody before either SDK or final control-plane removal.</summary>
    internal async Task ConfirmOwnedWorkersStoppedAsync(CancellationToken cancellationToken)
    {
        using var observations = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        try
        {
            // A fresh Process instance can share .NET's cached non-child wait state.
            // Compare kernel identities on Linux; a reused PID cannot match its start.
            do
            {
                RefreshMarkedWorkers(cancellationToken);
                while (_ownedWorkers.Any(worker => IsWorkerRunning(worker.Key, worker.Value)))
                {
                    await observations.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false);
                }
                // A parent may exit after the first refresh. Discover its marker-bound orphans before granting removal.
                RefreshMarkedWorkers(cancellationToken);
            }
            while (_ownedWorkers.Any(worker => IsWorkerRunning(worker.Key, worker.Value)));
        }
        catch (Exception failure)
        {
            // A failed fresh process check revokes the earlier quiescence proof at every disposal gate.
            // Never grant quiescence here: pending-start/resource guards belong to QuiesceStartedWorkersAsync.
            _workersQuiesced = false;
            if (failure is OperationCanceledException && cancellationToken.IsCancellationRequested)
            { throw new InvalidOperationException("Owned topology workers have not exited; control-plane ownership was retained.", failure); }
            throw;
        }
    }

    /// <summary>Checks an exact OS process lifetime rather than a cached exit observation.</summary>
    /// <param name="processId">The PID observed in this topology's live resource snapshot.</param>
    /// <param name="started">The OS start identity captured before shutdown.</param>
    /// <returns>Whether that exact owned process is still running.</returns>
    internal static bool IsWorkerRunning(int processId, long started) => ReadWorkerStartIdentity(processId) == started;

    /// <summary>Reads a live process's immutable start identity, or null after exit.</summary>
    /// <param name="processId">The PID in an owned resource snapshot.</param>
    /// <returns>Kernel start-clock ticks on Linux; process start-time ticks elsewhere.</returns>
    internal static long? ReadWorkerStartIdentity(int processId) => ReadWorkerStartIdentity(processId, File.ReadAllText);

    /// <summary>Reads a process lifetime with a controlled stat reader for exit-race regression tests.</summary>
    /// <param name="processId">The PID in an owned resource snapshot.</param>
    /// <param name="readStat">Reads the Linux process stat file.</param>
    /// <returns>The unchanged start identity, or null only after process exit.</returns>
    internal static long? ReadWorkerStartIdentity(int processId, Func<string, string> readStat)
    {
        ArgumentNullException.ThrowIfNull(readStat);
        if (processId <= 0) { return null; }
        try
        {
            if (OperatingSystem.IsLinux())
            {
                string stat = readStat($"/proc/{processId}/stat");
                // comm is parenthesized and may itself contain spaces or parentheses.
                string[] fields = stat[(stat.LastIndexOf(')') + 2)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                return fields[0] is "Z" or "X" ? null
                    : long.Parse(fields[19], System.Globalization.CultureInfo.InvariantCulture);
            }
            using Process current = Process.GetProcessById(processId);
            return current.HasExited ? null : current.StartTime.ToUniversalTime().Ticks;
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
        catch (IOException) when (OperatingSystem.IsLinux() && HasWorkerExited(processId)) { return null; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (System.ComponentModel.Win32Exception exception) when (exception.NativeErrorCode == 3) { return null; }
    }

    private static bool HasWorkerExited(int processId)
    {
        try
        {
            // Process.HasExited can retain a cached wait state for a reused PID.
            // A second kernel observation must prove this PID is gone or a zombie.
            string stat = File.ReadAllText($"/proc/{processId}/stat");
            return stat[stat.LastIndexOf(')') + 2] is 'Z' or 'X';
        }
        catch (FileNotFoundException) { return true; }
        catch (DirectoryNotFoundException) { return true; }
    }

    /// <summary>Issues the fixture operator identity, optionally granting one exact owned tenant.</summary>
    /// <param name="tenant">An optional exact tenant grant; omitted for the existing unscoped operator controls.</param>
    internal static string CreateAdministratorToken(string? tenant = null)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity([new(PartiesClaimTypes.Subject, "parties-fixture-operator"),
                new("global_admin", "true", ClaimValueTypes.Boolean),
                new(ClaimTypes.Role, "GlobalAdministrator"), new("eventstore:surface", "ui"),
                .. tenant is null ? Array.Empty<Claim>() : [new Claim(PartiesClaimTypes.EventStoreTenant, tenant)]]),
            NotBefore = DateTime.UtcNow.AddMinutes(-1),
            Expires = DateTime.UtcNow.AddMinutes(30),
            IssuedAt = DateTime.UtcNow,
            Issuer = JwtIssuer,
            Audience = "hexalith-eventstore",
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSigningKey)),
                SecurityAlgorithms.HmacSha256Signature),
        };

        var handler = new JwtSecurityTokenHandler();
        return handler.WriteToken(handler.CreateToken(descriptor));
    }

    private async Task PrepareCiDaprMtlsAsync(CancellationToken cancellationToken)
    {
        if (!_completeMtlsProfile && !_memoriesReadinessScope && (!OperatingSystem.IsLinux()
                || !string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        string script = Path.Combine(FindRepositoryRoot(), "scripts", "aspire-start-mtls.sh");

        string certificateDirectory = Session.CertificateDirectory;
        _ciMtlsCertificateDirectory = certificateDirectory;
        _ciMtlsBootstrapScript = script;
        await RunCiDaprBootstrapScriptAsync(script, certificateDirectory, "--prepare-only", cancellationToken)
            .ConfigureAwait(false);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? repository = null;
        string? configuredRoot = Environment.GetEnvironmentVariable("PARTIES_TEST_REPOSITORY_ROOT");
        if (configuredRoot is not null)
        {
            if (!Path.IsPathFullyQualified(configuredRoot)
                || !File.Exists(Path.Combine(configuredRoot, "scripts", "aspire-start-mtls.sh")))
            {
                throw new FileNotFoundException("PARTIES_TEST_REPOSITORY_ROOT must identify an absolute Parties repository containing scripts/aspire-start-mtls.sh.");
            }

            repository = new(configuredRoot);
        }
        else
        {
            foreach (string startingDirectory in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                repository = new(startingDirectory);
                while (repository is not null
                    && !File.Exists(Path.Combine(repository.FullName, "scripts", "aspire-start-mtls.sh")))
                {
                    repository = repository.Parent;
                }

                if (repository is not null) { break; }
            }
        }

        return repository?.FullName
            ?? throw new FileNotFoundException("The CI Dapr mTLS bootstrap script was not found above the test output directory.");
    }

    private async Task CleanupCiDaprMtlsAsync()
    {
        if (_ciMtlsCertificateDirectory is not { } certificateDirectory
            || _ciMtlsBootstrapScript is not { } script)
        {
            return;
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await RunCiDaprBootstrapScriptAsync(script, certificateDirectory, "--cleanup-only", timeout.Token)
            .ConfigureAwait(false);
        if (Directory.Exists(Session.Root))
        {
            Directory.Delete(Session.Root, recursive: true);
        }

        // Retain ownership evidence when cleanup fails so disposal can retry safely.
        _ciMtlsCertificateDirectory = null;
        _ciMtlsBootstrapScript = null;
    }

    private async Task RunCiDaprBootstrapScriptAsync(
        string script,
        string certificateDirectory,
        string option,
        CancellationToken cancellationToken)
    {
        ProcessStartInfo start = new("bash")
        {
            WorkingDirectory = Path.GetDirectoryName(Path.GetDirectoryName(script)!)!,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
        };
        start.ArgumentList.Add(script);
        start.ArgumentList.Add(option);
        Session.ConfigureBootstrapEnvironment(start.Environment);
        start.Environment["DAPR_MTLS_OWNERSHIP_MARKER"] = WorkerOwnershipMarker;
        start.Environment[WorkerOwnershipVariable] = WorkerOwnershipMarker;

        using Process process = Process.Start(start)
            ?? throw new InvalidOperationException("The CI Dapr mTLS bootstrap could not start.");
        CaptureOwnedWorker(process.Id);
        using var outputCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task<string> output = process.StandardOutput.ReadToEndAsync(outputCancellation.Token);
        Task<string> error = process.StandardError.ReadToEndAsync(outputCancellation.Token);
        var failures = new List<Exception>();
        try { await process.WaitForExitAsync(cancellationToken).ConfigureAwait(false); }
        catch (Exception failure) { failures.Add(failure); }
        try { if (!process.HasExited) { process.Kill(entireProcessTree: true); } }
        catch (Exception failure) { failures.Add(failure); }
        try
        {
            using var reap = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await process.WaitForExitAsync(reap.Token).ConfigureAwait(false);
        }
        catch (Exception failure) { failures.Add(failure); }
        try
        {
            _ = await PartyMemoryRunnerInterruptionProcess.DrainAsync(process, output, error, outputCancellation, TimeSpan.FromSeconds(3)).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested && failures.FirstOrDefault() is OperationCanceledException)
        { /* Both canceled readers are settled; preserve the original startup cancellation. */ }
        catch (Exception failure) { failures.Add(failure); }
        if (failures.Count == 1) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failures[0]).Throw(); }
        if (failures.Count > 1) { throw new AggregateException("Owned mTLS bootstrap execution, reaping or output cleanup failed.", failures); }
        string stdout = await output.ConfigureAwait(false);
        string stderr = await error.ConfigureAwait(false);
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"The CI Dapr mTLS bootstrap {option} exited {process.ExitCode}: {stderr}{stdout}");
        }
    }

    /// <summary>Polls readiness while honoring cancellation of an in-flight HTTP request.</summary>
    internal static async Task WaitForEndpointAsync(
        HttpClient client,
        string url,
        IReadOnlyCollection<HttpStatusCode> expectedStatusCodes,
        TimeSpan timeout,
        TimeSpan pollInterval,
        CancellationToken cancellationToken)
    {
        DateTimeOffset deadline = DateTimeOffset.UtcNow.Add(timeout);
        Exception? lastException = null;
        HttpStatusCode? lastStatusCode = null;

        while (DateTimeOffset.UtcNow < deadline)
        {
            try
            {
                using HttpResponseMessage response = await client
                    .GetAsync(url, cancellationToken)
                    .ConfigureAwait(false);

                lastStatusCode = response.StatusCode;
                if (expectedStatusCodes.Contains(response.StatusCode))
                {
                    return;
                }
            }
            catch (HttpRequestException ex)
            {
                lastException = ex;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                lastException = ex;
            }

            await Task.Delay(pollInterval, cancellationToken).ConfigureAwait(false);
        }

        throw new TimeoutException(
            $"Endpoint did not become ready within {timeout}. Url: {url}. "
            + $"Last status: {lastStatusCode?.ToString() ?? "n/a"}. "
            + $"Last error: {lastException?.Message ?? "n/a"}");
    }
}
