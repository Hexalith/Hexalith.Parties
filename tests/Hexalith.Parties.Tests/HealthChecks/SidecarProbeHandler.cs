using System.Collections.Concurrent;
using System.Net;

namespace Hexalith.Parties.Tests.HealthChecks;

/// <summary>Controls only the transport used by the EventStore outbound readiness check.</summary>
internal sealed class SidecarProbeHandler : HttpMessageHandler
{
    internal ConcurrentQueue<string> Requests { get; } = new();

    internal HttpStatusCode? Response { get; set; } = HttpStatusCode.NoContent;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Enqueue($"{request.Method} {request.RequestUri!.PathAndQuery}");
        if (Response is not { } status)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(true);
            throw new InvalidOperationException("The timeout probe must be cancelled.");
        }

        return new HttpResponseMessage(status);
    }
}
