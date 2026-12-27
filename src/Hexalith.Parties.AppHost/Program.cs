using CommunityToolkit.Aspire.Hosting.Dapr;

using Hexalith.EventStore.Aspire;
using Hexalith.Parties.AppHost;

using Microsoft.Extensions.Configuration;

IDistributedApplicationBuilder builder = DistributedApplication.CreateBuilder(args);
string? publishOidcClientSecret = builder.Configuration["PartiesUi:OidcClientSecret"];
if (builder.ExecutionContext.IsPublishMode && string.IsNullOrWhiteSpace(publishOidcClientSecret))
{
    throw new InvalidOperationException(
        "Publishing requires a non-whitespace PartiesUi:OidcClientSecret. "
        + "Supply it through configuration, for example the PartiesUi__OidcClientSecret environment variable.");
}

DaprMtlsBootstrap? daprMtls = DaprMtlsBootstrap.Load(builder.Configuration);
daprMtls?.ConfigureRuntimeLauncher(builder);

string eventStoreAccessControlConfigPath = ResolveDaprConfigPath("accesscontrol.yaml");
string adminServerAccessControlConfigPath = ResolveDaprConfigPath("accesscontrol.eventstore-admin.yaml");
#if HEXALITH_EVENTSTORE_CATALOG_HOSTS
if (builder.ExecutionContext.IsRunMode && builder.Configuration.GetValue<bool>("Parties:Testing:UsePackagedGateway"))
{
    adminServerAccessControlConfigPath = ResolveDaprConfigPath("accesscontrol.eventstore-admin.catalog.yaml");
}
#endif
string sampleAccessControlConfigPath = ResolveDaprConfigPath("accesscontrol.sample.yaml");
string tenantsAccessControlConfigPath = ResolveDaprConfigPath("accesscontrol.tenants.yaml");
string partiesAccessControlConfigPath = ResolveDaprConfigPath("accesscontrol.parties.yaml");
string memoriesAccessControlConfigPath = ResolveDaprConfigPath("accesscontrol.memories.yaml");
string mtlsOnlyConfigPath = ResolveDaprConfigPath("mtls.yaml");
string resiliencyConfigPath = ResolveDaprConfigPath("resiliency.yaml");
if (daprMtls is not null)
{
    eventStoreAccessControlConfigPath = daprMtls.CreateConfiguration(eventStoreAccessControlConfigPath);
    adminServerAccessControlConfigPath = daprMtls.CreateConfiguration(adminServerAccessControlConfigPath);
    sampleAccessControlConfigPath = daprMtls.CreateConfiguration(sampleAccessControlConfigPath);
    tenantsAccessControlConfigPath = daprMtls.CreateConfiguration(tenantsAccessControlConfigPath);
    partiesAccessControlConfigPath = daprMtls.CreateConfiguration(partiesAccessControlConfigPath);
    memoriesAccessControlConfigPath = daprMtls.CreateConfiguration(memoriesAccessControlConfigPath);
    mtlsOnlyConfigPath = daprMtls.CreateConfiguration(mtlsOnlyConfigPath);
}

const string PublishModeJwtIssuer = "https://auth.tache.ai/realms/tache";
const string PublishModeJwtAuthority = PublishModeJwtIssuer;

DirectoryInfo repositoryRoot = FindRepositoryRoot();
string eventStoreProjectPath = ReferenceProjectResolver.ResolveGateway(
    repositoryRoot,
    builder.Configuration.GetValue<bool>("Parties:Testing:UsePackagedGateway"),
    builder.ExecutionContext.IsPublishMode);
string adminServerProjectPath = ReferenceProjectResolver.ResolveRequired(
    repositoryRoot,
    "Hexalith.EventStore",
    Path.Combine("src", "Hexalith.EventStore.Admin.Server.Host", "Hexalith.EventStore.Admin.Server.Host.csproj"));
string adminUiProjectPath = ReferenceProjectResolver.ResolveRequired(
    repositoryRoot,
    "Hexalith.EventStore",
    Path.Combine("src", "Hexalith.EventStore.Admin.UI", "Hexalith.EventStore.Admin.UI.csproj"));
#if HEXALITH_EVENTSTORE_CATALOG_HOSTS
if (builder.ExecutionContext.IsRunMode && builder.Configuration.GetValue<bool>("Parties:Testing:UsePackagedGateway"))
{
    adminUiProjectPath = Path.Combine(repositoryRoot.FullName, "tests", "Hexalith.Parties.EventStoreAdminUI.TestHost", "Hexalith.Parties.EventStoreAdminUI.TestHost.csproj");
    if (!File.Exists(adminUiProjectPath)) { throw new FileNotFoundException("The private Admin UI composition host is missing.", adminUiProjectPath); }
}
#endif
string tenantsProjectPath = ReferenceProjectResolver.ResolveRequired(
    repositoryRoot,
    "Hexalith.Tenants",
    Path.Combine("src", "Hexalith.Tenants", "Hexalith.Tenants.csproj"));

// Registration dictionary key uses the Kubernetes-valid sanitized wildcard form `wildcard_party_v1`
// (story 9.3 AC1 / ADR 9.3-1). ConfigMap data keys must match ^[A-Za-z0-9_.-]+$ and Pod container
// env names must match ^[A-Za-z_][A-Za-z0-9_]*$ — both reject '*' and '|'. The sanitized form
// (alphanumeric + underscore only) binds correctly via .NET configuration's __-separator strategy
// AND survives aspirate emission into a ConfigMap and consumer Pod env vars. The EventStore
// DomainServiceResolver was extended in parallel to recognize the "wildcard_<domain>_<version>"
// shape in addition to the legacy "*|domain|version" pipe form (see
// references/Hexalith.EventStore/src/Hexalith.EventStore.Server/DomainServices/DomainServiceResolver.cs).
// The dictionary VALUE's TenantId field stays "*" — that is a value, not a key, and is valid in
// env-var values.
IResourceBuilder<ProjectResource> eventStore = builder.AddProject("eventstore", eventStoreProjectPath)
    .WithEnvironment("Authentication__DaprInternal__AllowedCallers__0", daprMtls?.AppId("tenants") ?? "tenants")
    .WithEnvironment("EventStore__DomainServices__Registrations__wildcard_party_v1__AppId", daprMtls?.AppId("parties") ?? "parties")
    .WithEnvironment("EventStore__DomainServices__Registrations__wildcard_party_v1__MethodName", "process")
    .WithEnvironment("EventStore__DomainServices__Registrations__wildcard_party_v1__TenantId", "*")
    .WithEnvironment("EventStore__DomainServices__Registrations__wildcard_party_v1__Domain", "party")
    .WithEnvironment("EventStore__DomainServices__Registrations__wildcard_party_v1__Version", "v1");

// Story 1.7 (AR-D6) — enable the EventStore projection-changes SignalR hub UNCONDITIONALLY (previously set
// only inside the EventStore-sample block) so parties-ui's live-freshness subscription has a hub whenever
// the topology runs. The hub path is /hubs/projection-changes (ProjectionChangedHub.HubPath); server-side
// enablement is the EventStore host's EventStore:SignalR:Enabled (AddEventStoreSignalR).
_ = eventStore.WithEnvironment("EventStore__SignalR__Enabled", "true");
IResourceBuilder<ProjectResource> adminServer = builder.AddProject("eventstore-admin", adminServerProjectPath);
IResourceBuilder<ProjectResource> adminUI = builder.AddProject("eventstore-admin-ui", adminUiProjectPath)
    .WithExplicitStart();

// Persistence is the DAPR state store / pub-sub layer. Redis is provided by `dapr init` at
// 127.0.0.1:6379 and wired into the statestore/pubsub component metadata by AddHexalithEventStore —
// it is not managed by Aspire. Runtime deployment backing stores are owned by the external
// deployment orchestrator, not by this AppHost.
HexalithEventStoreResources eventStoreResources = builder.AddHexalithEventStore(
    eventStore,
    adminServer,
    adminUI,
    eventStoreAccessControlConfigPath,
    adminServerAccessControlConfigPath,
    resiliencyConfigPath,
    eventStoreDaprHttpPort: builder.Configuration.GetValue("Dapr:EventStoreHttpPort", 3501));
daprMtls?.ConfigureProjectSidecar(eventStore);
daprMtls?.ConfigureProjectSidecar(adminServer);
daprMtls?.ConfigureProjectSidecar(adminUI, mtlsOnlyConfigPath);

IResourceBuilder<ProjectResource> parties = builder.AddProject<Projects.Hexalith_Parties>("parties")
    .WithEnvironment("EventStore__DomainService__AppId", daprMtls?.AppId("parties") ?? "parties")
    .WithDaprSidecar(sidecar =>
    {
        _ = sidecar.WithOptions(new DaprSidecarOptions
        {
            AppId = "parties",
            Config = partiesAccessControlConfigPath,
        })
        .WithReference(eventStoreResources.StateStore)
        .WithReference(eventStoreResources.PubSub);
        daprMtls?.ConfigureSidecar(sidecar);
    })
    .WaitFor(eventStoreResources.StateStore)
    .WaitFor(eventStoreResources.PubSub);

IResourceBuilder<ProjectResource> partiesMcp = builder.AddProject<Projects.Hexalith_Parties_Mcp>("parties-mcp")
    .WithExplicitStart()
    .WithReference(eventStore)
    .WaitFor(eventStore)
    .WithReference(parties)
    .WaitFor(parties);

_ = partiesMcp.WithEnvironment("Parties__Mcp__EventStoreGatewayBaseUrl", ReferenceExpression.Create($"{eventStore.GetEndpoint("http")}"));

IResourceBuilder<ProjectResource> tenants = builder.AddProject("tenants", tenantsProjectPath)
    .WithEnvironment("EventStore__DomainService__AppId", daprMtls?.AppId("tenants") ?? "tenants")
    .WithDaprSidecar(sidecar =>
    {
        _ = sidecar.WithOptions(new DaprSidecarOptions
        {
            AppId = "tenants",
            Config = tenantsAccessControlConfigPath,
        })
        .WithReference(eventStoreResources.StateStore)
        .WithReference(eventStoreResources.PubSub);
        daprMtls?.ConfigureSidecar(sidecar);
    })
    .WaitFor(eventStoreResources.StateStore)
    .WaitFor(eventStoreResources.PubSub);

// Only the concurrent qualification profile remaps the hosts' inherited routing identities.
if (daprMtls is not null && daprMtls.AppId("eventstore") != "eventstore")
{
    foreach (string registration in new[] { "*|counter|v1", "*|greeting|v1", "system|tenants|v1", "system|global-administrators|v1" })
    {
        string target = registration.StartsWith("*|", StringComparison.Ordinal) ? "sample" : "tenants";
        _ = eventStore.WithEnvironment($"EventStore__DomainServices__Registrations__{registration}__AppId", daprMtls.AppId(target));
    }
    foreach (string registration in new[] { "system|tenants|v1", "system|global-administrators|v1" })
    {
        _ = tenants.WithEnvironment($"EventStore__DomainServices__Registrations__{registration}__AppId", daprMtls.AppId("tenants"));
    }
    _ = adminUI.WithEnvironment("EventStore__AdminServer__AppId", daprMtls.AppId("eventstore-admin"));
    _ = adminServer.WithEnvironment("AdminServer__EventStoreAppId", daprMtls.AppId("eventstore"))
        .WithEnvironment("AdminServer__TenantServiceAppId", daprMtls.AppId("tenants"));
    _ = eventStore.WithEnvironment("Authentication__WorkloadIssuer__Workload", daprMtls.AppId("eventstore"));
    _ = parties.WithEnvironment("Authentication__WorkloadIssuer__Workload", daprMtls.AppId("parties"))
        .WithEnvironment("Authentication__Workload__AllowedCallers__0", daprMtls.AppId("eventstore"));
    _ = tenants.WithEnvironment("Authentication__WorkloadIssuer__Workload", daprMtls.AppId("tenants"))
        .WithEnvironment("Authentication__Workload__AllowedCallers__0", daprMtls.AppId("eventstore"));
}

string? bootstrapGlobalAdminUserId = builder.Configuration["Tenants:BootstrapGlobalAdminUserId"];
if (!string.IsNullOrWhiteSpace(bootstrapGlobalAdminUserId))
{
    _ = tenants.WithEnvironment("Tenants__BootstrapGlobalAdminUserId", bootstrapGlobalAdminUserId);
}

_ = parties
    .WithReference(eventStore)
    .WaitFor(eventStore)
    .WithReference(tenants)
    .WaitFor(tenants)
    .WithEnvironment("Tenants__Enabled", "true")
    .WithEnvironment("Tenants__ServiceName", daprMtls?.AppId("tenants") ?? "tenants")
    .WithEnvironment("Tenants__CommandApiAppId", daprMtls?.AppId("eventstore") ?? "eventstore")
    .WithEnvironment("Tenants__PubSubName", "pubsub")
    .WithEnvironment("Tenants__TopicName", "system.tenants.events");
#if HEXALITH_EVENTSTORE_CATALOG_HOSTS
if (builder.ExecutionContext.IsRunMode && builder.Configuration.GetValue<bool>("Parties:Testing:UsePackagedGateway"))
{
    // Probe the actual receiver's readiness through its owned endpoint; business calls retain Dapr catalog admission.
    _ = parties.WithEnvironment("Tenants__ReadinessBaseAddress", tenants.GetEndpoint("http"));
}
#endif


// Tenants takes a direct WithReference(eventStore) here intentionally, diverging
// from the canonical Hexalith.EventStore.AppHost sample where Tenants is a peer
// with no eventstore reference. Under the EventStore-fronted topology, Tenants
// commands flow through EventStore (Tenants__CommandApiAppId=eventstore on the
// caller side), so Tenants needs eventstore visibility to coordinate startup.
// The Hexalith.Tenants.Aspire helper was removed in this story; if a future
// story (12.2 or beyond) reintroduces a wrapping helper, this block becomes the
// inlined equivalent of what AddHexalithTenants would have produced.
_ = tenants
    .WithReference(eventStore)
    .WaitFor(eventStore);

// parties-ui: Blazor Server BFF over HTTP/SignalR — NO DAPR sidecar (like parties-mcp).
// Auto-starts (no WithExplicitStart) so AC2 — "healthy once eventstore/
// tenants are healthy" — is observable on `aspire run`. OIDC/Keycloak wiring is Story 1.2;
// ServiceDefaults health-check endpoints are Story 1.10.
IResourceBuilder<ProjectResource> partiesUi = builder.AddProject<Projects.Hexalith_Parties_UI>("parties-ui")
    .WithReference(eventStore)
    .WaitFor(eventStore)
    .WithReference(tenants)
    .WaitFor(tenants)
    // Story 1.7 (AR-D6) — inject the EventStore projection-changes hub URL so the host-side live-freshness
    // subscription connects server-side (the browser still talks only to the UI host). Mirrors the
    // parties-mcp EventStoreGatewayBaseUrl pattern + the sample-blazor-ui hub-URL composition.
    .WithEnvironment(
        "EventStore__SignalR__HubUrl",
        ReferenceExpression.Create($"{eventStore.GetEndpoint("http")}/hubs/projection-changes"));

// Memories.Server is an optional reference submodule. It is composed as a first-class DAPR resource
// in publish mode (FR31a single-source-of-truth service graph) and on demand in run mode when
// `EnableMemoriesSearch=true`; the default one-command local Parties run does not require the
// Hexalith.Memories submodule to be initialized. The project is resolved by path (not a compile-time
// Projects.* reference) so the AppHost csproj carries no hard Memories dependency.
if (builder.ExecutionContext.IsPublishMode
    || string.Equals(builder.Configuration["EnableMemoriesSearch"], "true", StringComparison.OrdinalIgnoreCase)
    || string.Equals(builder.Configuration["EnableMemoriesDomainService"], "true", StringComparison.OrdinalIgnoreCase))
{
    string memoriesProjectPath = ResolveOptionalReferenceProjectPath(
        "Hexalith.Memories",
        Path.Combine("src", "Hexalith.Memories.Server", "Hexalith.Memories.Server.csproj"),
        "EnableMemoriesSearch");

    // Memories.Server is optional for the default one-command local Parties run, but publish
    // mode always composes it as a first-class topology participant. Resolve the HTTP
    // endpoint from that resource for both local execution and published connectivity.
    IResourceBuilder<ParameterResource>? memoriesAppToken = builder.ExecutionContext.IsPublishMode
        ? builder.AddParameter("memories-app-api-token", secret: true) : null;
    IResourceBuilder<ParameterResource>? memoriesDaprToken = builder.ExecutionContext.IsPublishMode
        ? builder.AddParameter("memories-dapr-api-token", secret: true) : null;
    IResourceBuilder<ProjectResource> memories = builder.AddProject("memories", memoriesProjectPath)
        .WithDaprSidecar(sidecar =>
        {
            _ = sidecar.WithOptions(new DaprSidecarOptions
            {
                AppId = "memories",
                Config = memoriesAccessControlConfigPath,
            })
            .WithReference(eventStoreResources.StateStore)
            .WithReference(eventStoreResources.PubSub);
            daprMtls?.ConfigureSidecar(sidecar);
            if (memoriesAppToken is not null && memoriesDaprToken is not null)
            {
                sidecar.Resource.Annotations.Add(new EnvironmentCallbackAnnotation(context =>
                {
                    context.EnvironmentVariables["APP_API_TOKEN"] = memoriesAppToken.Resource;
                    context.EnvironmentVariables["DAPR_API_TOKEN"] = memoriesDaprToken.Resource;
                }));
            }
        })
        .WaitFor(eventStoreResources.StateStore)
        .WaitFor(eventStoreResources.PubSub);

    if (string.Equals(builder.Configuration["EnableMemoriesDomainService"], "true", StringComparison.OrdinalIgnoreCase))
    {
        string domainProjectPath = ResolveOptionalReferenceProjectPath("Hexalith.Memories",
            Path.Combine("src", "Hexalith.Memories.DomainService", "Hexalith.Memories.DomainService.csproj"), "EnableMemoriesDomainService");
        string domainConfig = ResolveDaprConfigPath("accesscontrol.memories-domain-service.yaml");
        if (daprMtls is not null) { domainConfig = daprMtls.CreateConfiguration(domainConfig); }
        IResourceBuilder<ProjectResource> domainService = builder.AddProject("memories-domain-service", domainProjectPath)
            .WithEnvironment("EventStore__DomainService__AppId", daprMtls?.AppId("memories-domain-service") ?? "memories-domain-service")
            .WithEnvironment("Authentication__Workload__Audience", daprMtls?.AppId("memories-domain-service") ?? "memories-domain-service")
            .WithEnvironment("Authentication__Workload__AllowedCallers__0", daprMtls?.AppId("eventstore") ?? "eventstore")
            .WithDaprSidecar(sidecar =>
            {
                _ = sidecar.WithOptions(new DaprSidecarOptions { AppId = "memories-domain-service", Config = domainConfig })
                    .WithReference(eventStoreResources.StateStore).WithReference(eventStoreResources.PubSub);
                daprMtls?.ConfigureSidecar(sidecar);
            }).WaitFor(eventStoreResources.StateStore).WaitFor(eventStoreResources.PubSub);
        if (builder.ExecutionContext.IsPublishMode)
        {
            _ = domainService.WithEventStoreAppChannelToken(builder.AddParameter("memories-domain-service-app-token", secret: true));
        }
        foreach (string domain in new[] { "memories-tenants", "memories-cases", "memories-memory-units" })
        {
            string registration = "EventStore__DomainServices__Registrations__wildcard_" + domain + "_v1__";
            _ = eventStore.WithEnvironment(registration + "AppId", daprMtls?.AppId("memories-domain-service") ?? "memories-domain-service")
                .WithEnvironment(registration + "MethodName", "process").WithEnvironment(registration + "TenantId", "*")
                .WithEnvironment(registration + "Domain", domain).WithEnvironment(registration + "Version", "v1");
        }
    }

    if (builder.ExecutionContext.IsPublishMode)
    {
        string memoriesAuthority = builder.Configuration["Memories:Authentication:Authority"] ?? PublishModeJwtAuthority;
        string memoriesIssuer = builder.Configuration["Memories:Authentication:Issuer"] ?? memoriesAuthority;
        foreach (string address in new[] { memoriesAuthority, memoriesIssuer })
        {
            if (!Uri.TryCreate(address, UriKind.Absolute, out Uri? uri) || uri.Scheme != Uri.UriSchemeHttps
                || !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
            {
                throw new InvalidOperationException("Memories production OIDC authority and issuer must be absolute HTTPS URLs without credentials or fragments.");
            }
        }
        string memoriesAudience = builder.Configuration["Memories:Authentication:Audience"] ?? "hexalith-memories";
        string memoriesTenantClaim = builder.Configuration["Memories:Authentication:TenantClaimName"] ?? "tenant_id";
        ArgumentException.ThrowIfNullOrWhiteSpace(memoriesAudience);
        ArgumentException.ThrowIfNullOrWhiteSpace(memoriesTenantClaim);
        _ = WithJwtAuthentication(memories, null, memoriesAuthority, memoriesIssuer)
            .WithEnvironment("Authentication__JwtBearer__Audience", memoriesAudience)
            .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", "true")
            .WithEnvironment("Authentication__JwtBearer__SigningKey", "")
            .WithEnvironment("Authentication__JwtBearer__ValidAlgorithms__0", "RS256")
            .WithEnvironment("Authentication__JwtBearer__ValidAlgorithms__1", "ES256")
            .WithEnvironment("Authentication__JwtBearer__TenantClaimName", memoriesTenantClaim)
            .WithEnvironment("APP_API_TOKEN", memoriesAppToken!)
            .WithEnvironment("DAPR_API_TOKEN", memoriesDaprToken!)
            .WithEnvironment("ConnectionStrings__redis", "redis:6379")
            .WithEnvironment("ConnectionStrings__falkordb", "falkordb:6379");
    }
    _ = parties
        .WithReference(memories)
        .WaitFor(memories)
        .WithEnvironment("Parties__MemoriesSearch__Enabled", "true")
        .WithEnvironment("Parties__MemoriesSearch__Endpoint", memories.GetEndpoint("http"))
        .WithEnvironment("Parties__MemoriesSearch__RequireApiToken", "false")
        .WithEnvironment("Parties__MemoriesSearch__TenantId", "tenant-a")
        .WithEnvironment("Parties__MemoriesSearch__CaseId", "parties");
}

if (builder.ExecutionContext.IsPublishMode
    || string.Equals(builder.Configuration["EnableEventStoreSampleUi"], "true", StringComparison.OrdinalIgnoreCase))
{
    string sampleProjectPath = ReferenceProjectResolver.ResolveSample(
        repositoryRoot,
        builder.Configuration.GetValue<bool>("Parties:Testing:UsePackagedGateway"),
        builder.ExecutionContext.IsPublishMode);
    string sampleBlazorUiProjectPath = ResolveOptionalReferenceProjectPath(
        "Hexalith.EventStore",
        Path.Combine("samples", "Hexalith.EventStore.Sample.BlazorUI", "Hexalith.EventStore.Sample.BlazorUI.csproj"),
        "EnableEventStoreSampleUi");

    // EventStore__SignalR__Enabled is now set unconditionally near the eventstore definition (Story 1.7).

    IResourceBuilder<ProjectResource> sample = builder.AddProject("sample", sampleProjectPath)
        .WithEnvironment("EventStore__DomainService__AppId", daprMtls?.AppId("sample") ?? "sample")
        .WithDaprSidecar(sidecar =>
        {
            _ = sidecar.WithOptions(new DaprSidecarOptions
            {
                AppId = "sample",
                Config = sampleAccessControlConfigPath,
            });
            daprMtls?.ConfigureSidecar(sidecar);
        });

    _ = builder.AddProject("sample-blazor-ui", sampleBlazorUiProjectPath)
        .WithReference(eventStore)
        .WaitFor(eventStore)
        .WithReference(sample)
        .WaitFor(sample)
        .WithDaprSidecar(sidecar =>
        {
            _ = sidecar.WithOptions(new DaprSidecarOptions
            {
                AppId = "sample-blazor-ui",
                Config = daprMtls is null
                    ? builder.Configuration.GetValue<bool>("Parties:Testing:UsePackagedGateway")
                        ? ResolveDaprConfigPath("accesscontrol.client-only.yaml") : null
                    : mtlsOnlyConfigPath,
            });
            daprMtls?.ConfigureSidecar(sidecar);
        })
        .WithEnvironment("EventStore__EventStoreUrl", ReferenceExpression.Create($"{eventStore.GetEndpoint("http")}"))
        .WithEnvironment("EventStore__SignalR__HubUrl", ReferenceExpression.Create($"{eventStore.GetEndpoint("http")}/hubs/projection-changes"))
        .WithEnvironment("EventStore__Authentication__Authority", PublishModeJwtAuthority)
        .WithEnvironment("EventStore__Authentication__ClientId", "hexalith-eventstore")
        .WithEnvironment("EventStore__Authentication__ClientCredentialsClientId", "hexalith-eventstore-ui")
        .WithEnvironment("EventStore__GatewayAppId", daprMtls?.AppId("eventstore") ?? "eventstore")
        .WithEnvironment("EventStore__Authentication__Subject", "sample-blazor-ui")
        .WithEnvironment("EventStore__Authentication__Issuer", PublishModeJwtIssuer)
        .WithEnvironment("EventStore__Authentication__Audience", "hexalith-eventstore")
        .WithEnvironment("EventStore__Authentication__SigningKey", "")
        .WithEnvironment("EventStore__Authentication__Tenants__0", "tenant-a")
        .WithEnvironment("EventStore__Authentication__Domains__0", "counter")
        .WithEnvironment("EventStore__Authentication__Permissions__0", "command:submit")
        .WithEnvironment("EventStore__Authentication__Permissions__1", "query:read");
}

HexalithEventStoreSecurityResources? security = builder.ExecutionContext.IsRunMode
    ? builder.AddHexalithEventStoreSecurity()
    : null;
ReferenceExpression? realmUrl = security?.RealmUrl;

if (security is not null)
{
    _ = eventStore.WithSecurityDependency(security);
    _ = adminServer.WithSecurityDependency(security);
    _ = parties.WithSecurityDependency(security);
    _ = partiesMcp.WithSecurityDependency(security);
    _ = tenants.WithSecurityDependency(security);
    _ = adminUI.WithSecurityDependency(security);
    _ = partiesUi.WithSecurityDependency(security);
}

string? publishModeAuthority = builder.ExecutionContext.IsPublishMode
    ? PublishModeJwtAuthority
    : null;
string requireHttpsMetadata = builder.ExecutionContext.IsPublishMode ? "true" : "false";

if (realmUrl is not null || publishModeAuthority is not null)
{
    _ = eventStore.WithEnvironment("Authentication__JwtBearer__AllowedAlgorithms__0", "RS256");
    _ = adminServer.WithEnvironment("Authentication__JwtBearer__AllowedAlgorithms__0", "RS256");
    _ = parties.WithEnvironment("Authentication__JwtBearer__AllowedAlgorithms__0", "RS256");
    _ = tenants.WithEnvironment("Authentication__JwtBearer__AllowedAlgorithms__0", "RS256");
}

_ = WithJwtAuthentication(eventStore, realmUrl, publishModeAuthority, builder.ExecutionContext.IsPublishMode ? PublishModeJwtIssuer : null)
    .WithEnvironment("Authentication__JwtBearer__Audience", "hexalith-eventstore")
    .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", requireHttpsMetadata)
    .WithEnvironment("Authentication__JwtBearer__SigningKey", "");

_ = WithJwtAuthentication(adminServer, realmUrl, publishModeAuthority, builder.ExecutionContext.IsPublishMode ? PublishModeJwtIssuer : null)
    .WithEnvironment("Authentication__JwtBearer__Audience", "hexalith-eventstore")
    .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", requireHttpsMetadata)
    .WithEnvironment("Authentication__JwtBearer__SigningKey", "");

// Multi-audience tolerance: Parties accepts its own audience plus the
// EventStore audience, so tokens minted for cross-service DAPR invocations
// (eventstore -> parties /process) validate without per-call token exchange.
_ = WithJwtAuthentication(parties, realmUrl, publishModeAuthority, builder.ExecutionContext.IsPublishMode ? PublishModeJwtIssuer : null)
    .WithEnvironment("Authentication__JwtBearer__Audience", "hexalith-parties")
    .WithEnvironment("Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__0", "hexalith-parties")
    .WithEnvironment("Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__1", "hexalith-eventstore")
    .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", requireHttpsMetadata)
    .WithEnvironment("Authentication__JwtBearer__SigningKey", "");

_ = WithJwtAuthentication(partiesMcp, realmUrl, publishModeAuthority, builder.ExecutionContext.IsPublishMode ? PublishModeJwtIssuer : null)
    .WithEnvironment("Authentication__JwtBearer__Audience", "hexalith-parties-mcp")
    .WithEnvironment("Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__0", "hexalith-parties-mcp")
    .WithEnvironment("Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__1", "hexalith-eventstore")
    .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", requireHttpsMetadata)
    .WithEnvironment("Authentication__JwtBearer__SigningKey", "");

// Multi-audience tolerance: Tenants validates its own audience and accepts
// EventStore-issued tokens for command-gateway invocations.
_ = WithJwtAuthentication(tenants, realmUrl, publishModeAuthority, builder.ExecutionContext.IsPublishMode ? PublishModeJwtIssuer : null)
    .WithEnvironment("Authentication__JwtBearer__Audience", "hexalith-tenants")
    .WithEnvironment("Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__0", "hexalith-tenants")
    .WithEnvironment("Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__1", "hexalith-eventstore")
    .WithEnvironment("Authentication__JwtBearer__RequireHttpsMetadata", requireHttpsMetadata)
    .WithEnvironment("Authentication__JwtBearer__SigningKey", "");

_ = adminUI
    .WithEnvironment("EventStore__AdminServer__BaseUrl", ReferenceExpression.Create($"{adminServer.GetEndpoint("http")}"))
    .WithEnvironment("EventStore__AdminServer__SwaggerUrl", ReferenceExpression.Create($"{adminServer.GetEndpoint("http")}/swagger/index.html"))
    .WithEnvironment("EventStore__SignalR__HubUrl", ReferenceExpression.Create($"{eventStore.GetEndpoint("http")}/hubs/projection-changes"));
if (realmUrl is not null)
{
    _ = adminUI
        .WithEnvironment("EventStore__Authentication__Authority", realmUrl)
        .WithEnvironment("EventStore__Authentication__ClientId", "hexalith-eventstore");
}
else if (builder.ExecutionContext.IsPublishMode)
{
    _ = adminUI
        .WithEnvironment("EventStore__Authentication__Authority", PublishModeJwtAuthority)
        .WithEnvironment("EventStore__Authentication__Issuer", PublishModeJwtIssuer)
        .WithEnvironment("EventStore__Authentication__Audience", "hexalith-eventstore")
        .WithEnvironment("EventStore__Authentication__ClientId", "hexalith-eventstore")
        .WithEnvironment("EventStore__Authentication__ClientCredentialsClientId", "hexalith-eventstore-ui");
}
else
{
    // Keycloak disabled: explicitly clear OIDC env vars on adminUI to prevent
    // stale Authority/ClientId values from a previous launch leaking into the UI.
    _ = adminUI
        .WithEnvironment("EventStore__Authentication__Authority", "")
        .WithEnvironment("EventStore__Authentication__ClientId", "");
}

// parties-ui is an OIDC relying party (Story 1.2 / AR-D5): authorization-code sign-in into a
// server-side cookie session — NOT a JWT bearer resource server, so it uses
// Authentication__OpenIdConnect__* and is deliberately NOT routed through WithJwtAuthentication.
// Mirrors the adminUI realm/publish conditional above; parties-ui references and waits for the
// local security resource when AddHexalithEventStoreSecurity returns one.
if (realmUrl is not null)
{
    // Run mode: interactive sign-in against the local dev Keycloak. The dev-only client secret
    // matches the Hexalith.Tenants.UI precedent — a throwaway local-realm secret, NOT under deploy/
    // and NOT a production credential.
    _ = partiesUi
        .WithEnvironment("Authentication__OpenIdConnect__Authority", realmUrl)
        .WithEnvironment("Authentication__OpenIdConnect__ClientId", "hexalith-parties-ui")
        .WithEnvironment("Authentication__OpenIdConnect__ClientSecret", "parties-ui-dev-secret")
        .WithEnvironment("Authentication__OpenIdConnect__Audience", "hexalith-eventstore");
}
else if (builder.ExecutionContext.IsPublishMode)
{
    // Publish: tache realm. The client secret MUST come from configuration / a secret store, never
    // a committed literal — source it from builder.Configuration (env / user-secrets).
    _ = partiesUi
        .WithEnvironment("Authentication__OpenIdConnect__Authority", PublishModeJwtAuthority)
        .WithEnvironment("Authentication__OpenIdConnect__ClientId", "hexalith-parties-ui")
        .WithEnvironment("Authentication__OpenIdConnect__ClientSecret", publishOidcClientSecret)
        .WithEnvironment("Authentication__OpenIdConnect__Audience", "hexalith-eventstore");
}

// PUBLISH_TARGET registers an Aspire-native publish environment (`dotnet aspire publish`).
// Runtime deployment orchestration is external to this repository; the `k8s` branch below
// only affects Aspire's own publish pipeline if a future story opts in.
string? publishTarget = builder.Configuration["PUBLISH_TARGET"];
if (string.IsNullOrWhiteSpace(publishTarget))
{
    // Default: no publish environment registered; AppHost runs in dev mode only.
}
else if (string.Equals(publishTarget, "docker", StringComparison.OrdinalIgnoreCase))
{
    _ = builder.AddDockerComposeEnvironment("docker");
}
else if (string.Equals(publishTarget, "k8s", StringComparison.OrdinalIgnoreCase))
{
    _ = builder.AddKubernetesEnvironment("k8s");
}
else if (string.Equals(publishTarget, "aca", StringComparison.OrdinalIgnoreCase))
{
    _ = builder.AddAzureContainerAppEnvironment("aca");
}
else
{
    throw new InvalidOperationException(
        $"Unknown PUBLISH_TARGET '{publishTarget}'. Supported values: docker, k8s, aca, or unset for dev mode.");
}

// Publish every workload with production configuration, including optional projects.
// Local runs continue to use their launch profiles and environment overrides.
if (builder.ExecutionContext.IsPublishMode)
{
    foreach (ProjectResource project in builder.Resources.OfType<ProjectResource>())
    {
        _ = builder.CreateResourceBuilder(project)
            .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Production")
            .WithEnvironment("DOTNET_ENVIRONMENT", "Production");
    }
}

#if HEXALITH_EVENTSTORE_CATALOG_API
PartiesDevelopmentCatalogBootstrap.Register(builder, repositoryRoot);
#endif

builder.Build().Run();

static string ResolveDaprConfigPath(string fileName)
{
    string cwdPath = Path.Combine(Directory.GetCurrentDirectory(), "DaprComponents", fileName);
    if (File.Exists(cwdPath))
    {
        return cwdPath;
    }

    string baseDirPath = Path.Combine(AppContext.BaseDirectory, "DaprComponents", fileName);
    if (File.Exists(baseDirPath))
    {
        return baseDirPath;
    }

    string sourceTreePath = Path.GetFullPath(
        Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "DaprComponents", fileName));
    if (File.Exists(sourceTreePath))
    {
        return sourceTreePath;
    }

    throw new FileNotFoundException(
        $"DAPR configuration not found. Probed: '{cwdPath}', '{baseDirPath}', '{sourceTreePath}'. "
        + $"Ensure {fileName} exists in the DaprComponents directory of the running AppHost.",
        cwdPath);
}

// Resolves an optional reference submodule project by path so the AppHost carries no compile-time
// ProjectReference to it. Used for Memories.Server, which is only needed when rich search is enabled.
static string ResolveOptionalReferenceProjectPath(string repositoryName, string projectRelativePath, string enablingSettingName)
{
    DirectoryInfo repositoryRoot = FindRepositoryRoot();
    string? projectPath = ReferenceProjectResolver.Find(repositoryRoot, repositoryName, projectRelativePath);
    if (projectPath is not null)
    {
        return projectPath;
    }

    throw new FileNotFoundException(
        $"Optional project '{projectRelativePath}' from {repositoryName} was not found before enabling '{enablingSettingName}' or publishing the Kubernetes topology. "
        + ReferenceProjectResolver.InitializationGuidance(repositoryRoot, repositoryName),
        projectRelativePath);
}

static DirectoryInfo FindRepositoryRoot()
{
    string? configuredRoot = Environment.GetEnvironmentVariable("PARTIES_TEST_REPOSITORY_ROOT");
    if (configuredRoot is not null)
    {
        if (!Path.IsPathFullyQualified(configuredRoot)
            || !File.Exists(Path.Combine(configuredRoot, "Hexalith.Parties.slnx")))
        {
            throw new DirectoryNotFoundException("PARTIES_TEST_REPOSITORY_ROOT must identify an absolute Parties repository containing Hexalith.Parties.slnx.");
        }

        return new DirectoryInfo(configuredRoot);
    }

    foreach (string startingDirectory in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
    {
        DirectoryInfo? directory = new(startingDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Hexalith.Parties.slnx")))
        {
            directory = directory.Parent;
        }

        if (directory is not null) { return directory; }
    }

    throw new DirectoryNotFoundException("Could not locate the Hexalith.Parties repository root.");
}

// PUBLISH-MODE-JWT-HELPER - single-place contract for JWT authority/issuer wiring.
static IResourceBuilder<ProjectResource> WithJwtAuthentication(
    IResourceBuilder<ProjectResource> service,
    ReferenceExpression? runModeAuthority,
    string? publishModeAuthority,
    string? publishModeIssuer)
{
    if (runModeAuthority is not null)
    {
        return service
            .WithEnvironment("Authentication__JwtBearer__Authority", runModeAuthority)
            .WithEnvironment("Authentication__JwtBearer__Issuer", runModeAuthority);
    }

    if (publishModeIssuer is not null)
    {
        return service
            .WithEnvironment("Authentication__JwtBearer__Authority", publishModeAuthority ?? publishModeIssuer)
            .WithEnvironment("Authentication__JwtBearer__Issuer", publishModeIssuer);
    }

    return service;
}
