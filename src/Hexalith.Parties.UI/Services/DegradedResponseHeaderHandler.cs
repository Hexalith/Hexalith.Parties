using System.Globalization;

namespace Hexalith.Parties.UI.Services;

/// <summary>Captures freshness on gateway reads, preserving the previous snapshot on writes.</summary>
internal sealed class DegradedResponseHeaderHandler(GatewayCaller caller) : DelegatingHandler
{
    internal const string ServiceDegradedHeader = "X-Service-Degraded";
    internal const string StaleDataAgeHeader = "X-Stale-Data-Age";

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        bool isRead = request.Method == HttpMethod.Get
            || (request.Method == HttpMethod.Post
                && request.RequestUri?.AbsolutePath.EndsWith("/api/v1/queries", StringComparison.OrdinalIgnoreCase) == true);
        IDegradedStateAccessor? accessor = isRead ? caller.Services?.GetRequiredService<IDegradedStateAccessor>() : null;
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (accessor is not null && response.IsSuccessStatusCode)
        {
            Capture(accessor, response);
        }

        return response;
    }

    private static void Capture(IDegradedStateAccessor accessor, HttpResponseMessage response)
    {
        bool degraded =
            response.Headers.TryGetValues(ServiceDegradedHeader, out IEnumerable<string>? degradedValues)
            && degradedValues.Any(value => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase));

        long? staleDataAgeSeconds = null;
        if (degraded
            && response.Headers.TryGetValues(StaleDataAgeHeader, out IEnumerable<string>? ageValues)
            && long.TryParse(ageValues.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long age))
        {
            staleDataAgeSeconds = age;
        }

        accessor.Set(degraded, staleDataAgeSeconds);
    }
}
