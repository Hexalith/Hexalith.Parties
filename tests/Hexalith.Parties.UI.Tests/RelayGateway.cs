using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Hexalith.Parties.UI.Services;

using Shouldly;

namespace Hexalith.Parties.UI.Tests;

/// <summary>Records only synthetic requests from the in-process UI host.</summary>
internal sealed class RelayGateway : HttpMessageHandler
{
    internal ConcurrentQueue<(string Operation, string Party, string Tenant, string? Authorization)> Requests { get; } = new();

    internal HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

    internal Action? OnSend { get; set; }

    internal Func<Task>? OnQueryAsync { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        JsonElement body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
        string party = body.GetProperty("aggregateId").GetString()!;
        bool query = request.RequestUri!.AbsolutePath == "/api/v1/queries";
        string operation = query
            ? body.GetProperty("queryType").GetString()!
            : body.GetProperty("commandType").GetString()!.Split('.')[^1];
        Requests.Enqueue((operation, party, body.GetProperty("tenant").GetString()!, request.Headers.Authorization?.ToString()));
        OnSend?.Invoke();

        if (Status != HttpStatusCode.OK)
        {
            return new HttpResponseMessage(Status)
            {
                Content = JsonContent.Create(new
                {
                    status = (int)Status,
                    title = $"Authorization: {request.Headers.Authorization}",
                    detail = request.Headers.Authorization?.Parameter,
                }),
            };
        }

        if (!query)
        {
            body.GetProperty("payload").GetProperty("partyId").GetString().ShouldBe(party);
            return new HttpResponseMessage(HttpStatusCode.Accepted)
            {
                Content = JsonContent.Create(new { correlationId = "accepted" }),
            };
        }

        if (OnQueryAsync is not null)
        {
            await OnQueryAsync().ConfigureAwait(false);
        }

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                payload = new { id = party, type = "Person", displayName = $"Profile {party}", sortName = party, isActive = true },
            }),
        };
        response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, "true");
        response.Headers.Add(DegradedResponseHeaderHandler.StaleDataAgeHeader, operation == "GetParty" ? "77" : party == "party-a" ? "45" : "10");
        return response;
    }
}
