using System.Reflection;

using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.Client.Streams;
using Hexalith.Parties.Authorization;
using Hexalith.Parties.Compliance;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Erasure;
using Hexalith.Parties.Extensions;
using Hexalith.Parties.HealthChecks;
using Hexalith.Parties.Middleware;
using Hexalith.Parties.Projections.Handlers;

using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Domain-service SDK host surface: service defaults, EventStore discovery, domain telemetry,
// and canonical DAPR-invoked endpoints are owned by Hexalith.EventStore.
builder.AddEventStoreDomainService(
    typeof(PartyAggregate).Assembly,
    typeof(PartyDetailProjectionHandler).Assembly);

// Story 8.5 keeps the historical Hexalith.Parties telemetry source until the
// platform degraded-response / DAPR-health parity row is resolved.
builder.Services.ConfigureOpenTelemetryTracerProvider(static tracing => tracing.AddSource("Hexalith.Parties"));
builder.Services.ConfigureOpenTelemetryMeterProvider(static metrics => metrics.AddMeter("Hexalith.Parties"));

builder.Services.AddDaprClient();

// DAPR health checks:
// - readiness is gated by sidecar + state store (command-processing dependencies)
// - /health also reports pub/sub degradation and SDK read-model store reachability
builder.Services.AddHealthChecks().AddPartiesDaprHealthChecks(
    builder.Configuration["Parties:Security:StateStoreName"] ?? "statestore",
    builder.Configuration["Tenants:PubSubName"] ?? "pubsub");

builder.Services.AddParties(builder.Configuration);
#if HEXALITH_EVENTSTORE_CATALOG_API
builder.Services.AddEventStoreDevelopmentDomainCatalog(builder.Configuration,
    typeof(Hexalith.Parties.Contracts.Routing.PartiesCatalogDeclarations).Assembly,
    typeof(Hexalith.Parties.EventStoreExtensions.PartiesCatalogAdapters).Assembly);
#endif
string ownerDaprEndpoint = Environment.GetEnvironmentVariable("DAPR_HTTP_ENDPOINT")
    ?? $"http://127.0.0.1:{Environment.GetEnvironmentVariable("DAPR_HTTP_PORT") ?? "3500"}";
// The committed catalog binds the exact sidecar URI. Loopback aliases are not interchangeable here.
builder.Services.AddHttpClient<PartyChatBotSourceGateway>(client => client.BaseAddress = new Uri(ownerDaprEndpoint));
builder.Services.AddHttpClient(BoundWorkloadPartyErasureCommandSubmitter.HttpClientName, client =>
{
    client.BaseAddress = new Uri(ownerDaprEndpoint);
    client.DefaultRequestHeaders.TryAddWithoutValidation("dapr-app-id", "eventstore");
    if (Environment.GetEnvironmentVariable("DAPR_API_TOKEN") is { Length: > 0 } apiToken)
    {
        client.DefaultRequestHeaders.TryAddWithoutValidation("dapr-api-token", apiToken);
    }
});
builder.Services.AddScoped<IAuthoritativeEventStreamReader>(provider =>
    new AuthoritativeEventStreamReader(provider.GetRequiredService<PartyChatBotSourceGateway>(),
        provider.GetRequiredService<TimeProvider>(), TimeSpan.FromSeconds(10)));
builder.Services.Configure<HealthCheckServiceOptions>(RemoveEventStoreDefaultSelfCheck);

WebApplication app = builder.Build();

await Program.ValidateKeyCustodyAsync(app, ownsHost: Assembly.GetEntryAssembly() == typeof(Program).Assembly)
    .ConfigureAwait(false);

// GDPR compliance warning (FR62) — non-dismissable, logged at startup
ILogger startupLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Hexalith.Parties");
if (!app.Configuration.GetValue<bool>(MvpComplianceWarning.ActivationConfigurationKey))
{
    startupLogger.LogWarning("{ComplianceWarning}", MvpComplianceWarning.Message);
}

// Middleware pipeline (order matters)
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<MvpComplianceWarningMiddleware>();
app.UseExceptionHandler();
app.UseMiddleware<DegradedResponseMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseCloudEvents();

// DAPR sidecar-internal discovery (/dapr/subscribe), configuration (/dapr/config),
// actor health (/healthz) and actor invocation routes are infrastructure callbacks.
// The POST /tenants/events pub/sub delivery route receives Tenants lifecycle events;
// these callbacks are not client APIs. Service-invocation accesscontrol.parties.yaml
// is deny by default: only eventstore may invoke the exact POST SDK command, query,
// projection, replay and /admin/operational-index-metadata discovery routes.
// Sidecar discovery, pub/sub delivery and actor runtime calls require the SDK's
// authenticated Dapr application channel. Canonical gateway operations additionally
// require a workload assertion for this service and their exact route operation.
app.MapSubscribeHandler().RequireEventStoreSidecarChannel();
app.MapEventStoreDomainEvents();
app.MapActorsHandlers().RequireEventStoreSidecarChannel();
app.UseEventStoreDomainService();

app.Run();

static void RemoveEventStoreDefaultSelfCheck(HealthCheckServiceOptions options)
{
    ArgumentNullException.ThrowIfNull(options);

    foreach (HealthCheckRegistration registration in options.Registrations
        .Where(static registration => string.Equals(registration.Name, "self", StringComparison.Ordinal))
        .ToArray())
    {
        _ = options.Registrations.Remove(registration);
    }
}

/// <summary>
/// Entry point class, made partial for WebApplicationFactory test access.
/// </summary>
public partial class Program
{
    /// <summary>Validate before host startup and drain standalone logs on refusal.</summary>
    internal static async Task ValidateKeyCustodyAsync(WebApplication app, bool ownsHost)
    {
        try
        {
            app.Services.GetRequiredService<CryptoShreddingKeyCustodyStartupGuard>().Validate();
        }
        catch (OptionsValidationException) when (ownsHost)
        {
            // Run has not taken ownership yet. Only the standalone process owns this host.
            // Disposal can block synchronously while a buffered console waits for its reader.
            try
            {
                await Task.Run(async () => await app.DisposeAsync().ConfigureAwait(false))
                    .WaitAsync(TimeSpan.FromSeconds(3)).ConfigureAwait(false);
            }
            catch (Exception)
            {
                // A timeout or logger disposal failure must never replace the custody refusal.
            }

            throw;
        }
    }
}
