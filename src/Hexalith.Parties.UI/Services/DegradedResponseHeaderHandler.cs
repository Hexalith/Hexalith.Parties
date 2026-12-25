using Hexalith.Parties.Client;

namespace Hexalith.Parties.UI.Services;

/// <summary>Captures freshness on gateway reads, preserving the previous snapshot on writes.</summary>
internal sealed class DegradedResponseHeaderHandler(GatewayCaller caller) : DelegatingHandler
{
    internal const string ServiceDegradedHeader = QueryDegradation.ServiceDegradedHeader;
    internal const string StaleDataAgeHeader = QueryDegradation.StaleDataAgeHeader;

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
            QueryDegradation degradation = QueryDegradation.From(response);
            accessor.Set(degradation.ServiceDegraded, degradation.StaleDataAgeSeconds);
        }

        return response;
    }
}
