using System.Text;
using System.Text.Json.Nodes;

internal sealed class ObservationTransport() : DelegatingHandler(new HttpClientHandler { AllowAutoRedirect = false })
{
    internal string Subject { get; set; } = "resolver";
    internal string Tenant { get; set; } = "tenant-a";
    internal Func<string, string>? Change { get; set; }
    internal string Last { get; private set; } = "";
    internal bool Stall { get; set; }
    internal int Calls { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++;
        if (Stall) await Task.Delay(TimeSpan.FromSeconds(1), token);
        request.Headers.Add("Synthetic-Subject", Subject);
        request.Headers.Add("Synthetic-Tenant", Tenant);
        var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(token))!;
        if (body["queryType"]!.GetValue<string>().EndsWith("ResolvePredefinedApprover", StringComparison.Ordinal)
            && body["payload"]!.AsObject().Single().Key != "partyId") throw new InvalidOperationException();
        var result = await base.SendAsync(request, token);
        Last = await result.Content.ReadAsStringAsync(token);
        if (Change is not null)
        {
            result.Content.Dispose();
            result.Content = new StringContent(Change(Last), Encoding.UTF8, "application/json");
        }
        return result;
    }
}
