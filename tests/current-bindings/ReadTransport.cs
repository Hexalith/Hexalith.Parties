namespace Hexalith.Parties.IntegrationTests.Identity;

internal sealed class ReadTransport(CurrentBindingHost host, string subject, string tenant) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        byte[] response = await host.QueryAsync(subject, tenant,
            await request.Content!.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false),
            request.Headers.GetValues("X-Correlation-ID").Single(), cancellationToken).ConfigureAwait(false);
        return new HttpResponseMessage { Content = new ByteArrayContent(response) };
    }
}
