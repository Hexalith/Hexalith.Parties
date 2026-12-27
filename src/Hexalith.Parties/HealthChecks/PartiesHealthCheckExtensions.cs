using Dapr.Client;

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
    /// Readiness is gated only on command-processing dependencies tagged "ready":
    /// the DAPR sidecar and the state store. Pub/sub and SDK read-model connectivity
    /// still contribute to /health, but their degradation must not block writes.
    /// </summary>
    public static IHealthChecksBuilder AddPartiesDaprHealthChecks(
        this IHealthChecksBuilder builder,
        string stateStoreName = "statestore",
        string pubSubName = "pubsub")
    {
        ArgumentNullException.ThrowIfNull(builder);

        var healthCheckTimeout = TimeSpan.FromSeconds(3);
        _ = builder
            .AddCheck<DaprSidecarHealthCheck>(
                "dapr-sidecar",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready"],
                timeout: healthCheckTimeout)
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
