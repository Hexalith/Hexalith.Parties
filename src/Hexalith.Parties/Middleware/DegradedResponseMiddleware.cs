using Hexalith.Parties.Contracts;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Hexalith.Parties.Middleware;

/// <summary>
/// Middleware that injects degradation headers on GET responses when the service
/// is in a degraded state (e.g., pub/sub unavailable but cached reads still work).
/// <para>
/// Failure mode behavior:
/// <list type="bullet">
/// <item>State store unavailable: write commands fail with ProblemDetails (handled by exception handler),
///   reads may serve cached/stale data with X-Service-Degraded and X-Stale-Data-Age headers.</item>
/// <item>Pub/sub unavailable: events committed but not published, retry on recovery.
///   Reads continue normally with degradation headers indicating reduced freshness.</item>
/// <item>Sidecar unavailable: full degradation — health reports Unhealthy, readiness false.</item>
/// </list>
/// </para>
/// </summary>
public sealed class DegradedResponseMiddleware(RequestDelegate next, HealthCheckService healthCheckService)
{
    private readonly Lock _healthStateLock = new();
    private DateTimeOffset? _degradedSince;

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Skip infrastructure endpoints to avoid circular health check invocation:
        // - Health probes: middleware runs health checks → would recurse
        // - Actor invocations: PartyKeyRetryActor (and any residual actor traffic) via DAPR
        //   sidecar → routed back to /actors/* → middleware runs health checks again → infinite loop
        // - DAPR sidecar-internal callbacks: the sidecar invokes these during
        //   startup, before its own health endpoint is guaranteed responsive.
        string path = (context.Request.Path.Value ?? string.Empty).TrimEnd('/');
        if (path.Equals("/healthz", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/health", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/alive", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/ready", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/actors/", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/dapr/", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/tenants/events", StringComparison.OrdinalIgnoreCase))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        if (!HttpMethods.IsGet(context.Request.Method))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        HealthReport report = await healthCheckService.CheckHealthAsync(
            _ => true,
            context.RequestAborted).ConfigureAwait(false);

        // Reads can keep serving stale data when command durability is impaired but
        // the sidecar and SDK read-model store remain reachable (or degraded).
        bool canServeStaleReads = CanServeStaleReads(report);

        DateTimeOffset? requestDegradedSince;
        lock (_healthStateLock)
        {
            _degradedSince = canServeStaleReads ? _degradedSince ?? DateTimeOffset.UtcNow : null;
            requestDegradedSince = _degradedSince;
        }

        if (requestDegradedSince is { } since)
        {
            context.Response.Headers[PartyDegradationHeaders.ServiceDegraded] = "true";
            context.Response.Headers[PartyDegradationHeaders.StaleDataAge] = "0";

            context.Response.OnStarting(static state =>
            {
                var (httpContext, degradedSince) = ((HttpContext, DateTimeOffset))state;
                if (httpContext.Response.StatusCode < StatusCodes.Status500InternalServerError)
                {
                    long staleSeconds = (long)(DateTimeOffset.UtcNow - degradedSince).TotalSeconds;
                    httpContext.Response.Headers[PartyDegradationHeaders.ServiceDegraded] = "true";
                    httpContext.Response.Headers[PartyDegradationHeaders.StaleDataAge] = staleSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
                else
                {
                    httpContext.Response.Headers.Remove(PartyDegradationHeaders.ServiceDegraded);
                    httpContext.Response.Headers.Remove(PartyDegradationHeaders.StaleDataAge);
                }

                return Task.CompletedTask;
            }, (context, since));
        }

        await next(context).ConfigureAwait(false);

        if (!context.Response.HasStarted && context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            context.Response.Headers.Remove(PartyDegradationHeaders.ServiceDegraded);
            context.Response.Headers.Remove(PartyDegradationHeaders.StaleDataAge);
        }
    }

    private static bool CanServeStaleReads(HealthReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (report.Entries.TryGetValue("dapr-sidecar", out HealthReportEntry sidecarEntry)
            && sidecarEntry.Status == HealthStatus.Unhealthy)
        {
            return false;
        }

        if (report.Entries.TryGetValue("party-read-models", out HealthReportEntry readModelEntry)
            && readModelEntry.Status == HealthStatus.Unhealthy)
        {
            return false;
        }

        bool stateStoreUnavailable = report.Entries.TryGetValue("dapr-statestore", out HealthReportEntry stateStoreEntry)
            && stateStoreEntry.Status == HealthStatus.Unhealthy;
        bool pubSubDegraded = report.Entries.TryGetValue("dapr-pubsub", out HealthReportEntry pubSubEntry)
            && pubSubEntry.Status == HealthStatus.Degraded;
        bool readModelsDegraded = report.Entries.TryGetValue("party-read-models", out HealthReportEntry degradedReadModelEntry)
            && degradedReadModelEntry.Status == HealthStatus.Degraded;

        return stateStoreUnavailable || pubSubDegraded || readModelsDegraded;
    }
}
