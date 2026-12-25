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

    private readonly TaskCompletionSource _buffering = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _releaseBody = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal Func<string, int, Task<HttpResponseMessage>>? OnPageAsync { get; set; }

    internal Task BodyStarted => _buffering.Task.WaitAsync(TimeSpan.FromSeconds(10));

    internal void ReleaseBody() => _releaseBody.TrySetResult();

    internal HttpResponseMessage Page(
        string operation, int page, string name, string? flag = null, string? age = null,
        bool hold = false, int totalCount = 27, bool stale = false)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                payload = new
                {
                    items = ItemsAsync(),
                    page = totalCount == 0 ? 0 : page,
                    pageSize = 20,
                    totalCount,
                    totalPages = (int)Math.Ceiling(totalCount / 20d),
                    freshness = new { status = stale ? "Stale" : "Current" },
                },
            }),
        };
        response.Headers.ETag = new("\"page-v1\"");
        if (flag is not null)
        {
            response.Headers.Add(DegradedResponseHeaderHandler.ServiceDegradedHeader, flag);
        }

        if (age is not null)
        {
            response.Headers.Add(DegradedResponseHeaderHandler.StaleDataAgeHeader, age);
        }

        return response;

        // JsonContent enumerates items only when HttpClient starts buffering the body, after the handlers see headers.
        async IAsyncEnumerable<object> ItemsAsync()
        {
            if (hold)
            {
                _buffering.TrySetResult();
                await _releaseBody.Task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            }

            if (totalCount > 0)
            {
                var party = new { id = $"party-{name}", displayName = name, type = "Person", isActive = true };
                yield return operation == "PartySearch" ? new { party, matches = Array.Empty<object>() } : party;
            }
        }
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method == HttpMethod.Get && request.RequestUri!.AbsolutePath == "/health")
        {
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    results = new Dictionary<string, object>
                    {
                        ["memories-search"] = new { status = "Healthy", data = new { enabled = true, searchReachable = true } },
                    },
                }),
            };
        }

        request.Method.ShouldBe(HttpMethod.Post);
        // A 503 may retry the same request. Leave the buffered content readable for every attempt.
        byte[] bytes = await request.Content!.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
        JsonElement body = JsonSerializer.Deserialize<JsonElement>(bytes);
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

        if (OnPageAsync is not null && operation is "PartyIndex" or "PartySearch")
        {
            int page = body.GetProperty("payload").GetProperty("page").GetInt32();
            return await OnPageAsync(operation, page).ConfigureAwait(false);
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
