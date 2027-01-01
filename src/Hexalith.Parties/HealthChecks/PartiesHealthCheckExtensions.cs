using Dapr.Client;

using Hexalith.EventStore.ServiceDefaults;
using Hexalith.Parties.Configuration;
using Hexalith.Parties.Erasure;

using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Hexalith.Parties.HealthChecks;

/// <summary>
/// Extension methods for registering DAPR health checks for the Parties service.
/// </summary>
public static class PartiesHealthCheckExtensions
{
    /// <summary>
    /// Registers all DAPR infrastructure health checks for the Parties service.
    /// State storage and enabled Tenants integration gate readiness alongside the SDK
    /// dependencies. Pub/sub, read models, Memories and erasure monitoring are diagnostic.
    /// </summary>
    public static IHealthChecksBuilder AddPartiesDaprHealthChecks(
        this IHealthChecksBuilder builder,
        string stateStoreName = "statestore",
        string pubSubName = "pubsub")
    {
        ArgumentNullException.ThrowIfNull(builder);

        var healthCheckTimeout = TimeSpan.FromSeconds(3);

        // Let the domain SDK own the outbound probe regardless of registration order.
        // Older SDKs and standalone compositions still need the DaprClient fallback.
        var fallback = new HealthCheckRegistration(
            "dapr-sidecar",
            static sp => ActivatorUtilities.GetServiceOrCreateInstance<DaprSidecarHealthCheck>(sp),
            failureStatus: HealthStatus.Unhealthy,
            tags: ["ready"],
            timeout: healthCheckTimeout);
        builder.Services.PostConfigure<HealthCheckServiceOptions>(options =>
        {
            if (!options.Registrations.Any(check => check.Name == fallback.Name))
            {
                options.Registrations.Add(fallback);
            }
        });

        // The legacy development writer exposes provider descriptions and data.
        // Use the framework's status-only response there and keep the SDK's redacted writer otherwise.
        builder.Services.AddOptions<EventStoreServiceDefaultsOptions>()
            .Configure<IOptions<HealthCheckServiceOptions>>((defaults, checks) =>
            {
                if (checks.Value.Registrations.Contains(fallback))
                {
                    defaults.DevelopmentHealthResponseWriter = null;
                }
            });

        _ = builder
            .Add(new HealthCheckRegistration(
                "dapr-statestore",
                sp => new DaprStateStoreHealthCheck(
                    sp.GetRequiredService<DaprClient>(), stateStoreName),
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"],
                timeout: healthCheckTimeout))
            .Add(new HealthCheckRegistration(
                "dapr-pubsub",
                sp => new DaprPubSubHealthCheck(
                    sp.GetRequiredService<DaprClient>(), pubSubName),
                failureStatus: HealthStatus.Degraded,
                tags: [],
                timeout: healthCheckTimeout))
            .Add(new HealthCheckRegistration(
                "tenants-integration",
                sp => new TenantsIntegrationHealthCheck(
                    sp.GetRequiredService<IOptions<TenantIntegrationOptions>>(),
                    sp.GetRequiredService<ITenantsReadinessProbe>()),
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"],
                timeout: healthCheckTimeout))
            .AddCheck<MemoriesSearchHealthCheck>(
                "memories-search",
                failureStatus: HealthStatus.Degraded,
                tags: [],
                timeout: TimeSpan.FromSeconds(5))
            .AddCheck<PartyReadModelHealthCheck>(
                "party-read-models",
                failureStatus: HealthStatus.Degraded,
                tags: [],
                timeout: healthCheckTimeout)
            .AddCheck<PartiesErasureWorkerHealthCheck>(
                "parties-erasure-worker",
                failureStatus: HealthStatus.Degraded,
                tags: [],
                timeout: healthCheckTimeout);

        return builder;
    }
}
