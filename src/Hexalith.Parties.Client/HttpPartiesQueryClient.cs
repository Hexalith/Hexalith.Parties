using System.Net.Http.Json;
using System.Text.Json;

using Hexalith.EventStore.Contracts.Queries;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Client.Paging;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.ValueObjects;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using SemanticId = Hexalith.Parties.Contracts.ValueObjects.PartyIdentifier;

namespace Hexalith.Parties.Client;

public sealed class HttpPartiesQueryClient : IPartiesQueryClient
{
    private const string PartyDomain = "party";
    private const string QueryGatewayPath = "api/v1/queries";
    private const string ListAggregateId = "parties";
    private const string PartyDetailProjectionType = PartyProjectionNames.Detail;
    private const string PartyDetailQueryType = "PartyDetail";
    private const string PartyIndexProjectionType = PartyProjectionNames.Index;
    private const string PartyIndexQueryType = "PartyIndex";
    private const string PartySearchQueryType = "PartySearch";

    private readonly HttpClient _httpClient;
    private readonly PartiesClientOptions _options;

    public HttpPartiesQueryClient(HttpClient httpClient)
        : this(httpClient, Options.Create(new PartiesClientOptions()))
    {
    }

    [ActivatorUtilitiesConstructor]
    public HttpPartiesQueryClient(HttpClient httpClient, IOptions<PartiesClientOptions> options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<PartyDetail> GetPartyAsync(
        string partyId,
        CancellationToken ct,
        Func<HttpRequestMessage, CancellationToken, ValueTask>? requestCustomizer = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(partyId);
        ct.ThrowIfCancellationRequested();

        ValidatePartyId(partyId);

        var request = new SubmitQueryRequest(
            Tenant: HttpPartiesCommandClient.GetValidatedTenant(_options),
            Domain: PartyDomain,
            AggregateId: partyId,
            QueryType: PartyDetailQueryType,
            ProjectionType: PartyDetailProjectionType,
            Payload: null,
            EntityId: partyId);

        return PayloadAsync(PostQueryAsync<PartyDetail>(request, ct, requestCustomizer));
    }

    public Task<PagedResult<PartyIndexEntry>> ListPartiesAsync(
        int page,
        int pageSize,
        PartyType? type,
        bool? active,
        DateTimeOffset? createdAfter,
        DateTimeOffset? createdBefore,
        DateTimeOffset? modifiedAfter,
        DateTimeOffset? modifiedBefore,
        CancellationToken ct)
        => PayloadAsync(ListPartiesWithMetadataAsync(
            page, pageSize, type, active, createdAfter, createdBefore, modifiedAfter, modifiedBefore, ct));

    /// <summary>Returns the normalized index page with the degradation headers of the same response.</summary>
    internal Task<(PagedResult<PartyIndexEntry> Page, QueryDegradation Degradation)> ListPartiesWithMetadataAsync(
        int page,
        int pageSize,
        PartyType? type,
        bool? active,
        DateTimeOffset? createdAfter,
        DateTimeOffset? createdBefore,
        DateTimeOffset? modifiedAfter,
        DateTimeOffset? modifiedBefore,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var payload = new ListPartiesQueryPayload(
            page,
            pageSize,
            type?.ToString(),
            active,
            FormatDate(createdAfter),
            FormatDate(createdBefore),
            FormatDate(modifiedAfter),
            FormatDate(modifiedBefore));

        var request = new SubmitQueryRequest(
            Tenant: HttpPartiesCommandClient.GetValidatedTenant(_options),
            Domain: PartyDomain,
            AggregateId: ListAggregateId,
            QueryType: PartyIndexQueryType,
            ProjectionType: PartyIndexProjectionType,
            Payload: JsonSerializer.SerializeToElement(payload, HttpPartiesCommandClient.JsonOptions),
            EntityId: ListAggregateId);

        return PostPagedQueryAsync<PartyIndexEntry>(request, ct);
    }

    public Task<PagedResult<PartySearchResult>> SearchPartiesAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken ct,
        string? mode = null,
        string? caseId = null,
        Func<HttpRequestMessage, CancellationToken, ValueTask>? requestCustomizer = null,
        PartyType? type = null,
        bool? active = null)
        => PayloadAsync(SearchPartiesWithMetadataAsync(
            query, page, pageSize, ct, mode, caseId, requestCustomizer, type, active));

    /// <summary>Returns the normalized search page with the degradation headers of the same response.</summary>
    internal Task<(PagedResult<PartySearchResult> Page, QueryDegradation Degradation)> SearchPartiesWithMetadataAsync(
        string query,
        int page,
        int pageSize,
        CancellationToken ct,
        string? mode = null,
        string? caseId = null,
        Func<HttpRequestMessage, CancellationToken, ValueTask>? requestCustomizer = null,
        PartyType? type = null,
        bool? active = null)
    {
        ct.ThrowIfCancellationRequested();

        var payload = new SearchPartiesQueryPayload(query, page, pageSize, type?.ToString(), active, mode, caseId);
        var request = new SubmitQueryRequest(
            Tenant: HttpPartiesCommandClient.GetValidatedTenant(_options),
            Domain: PartyDomain,
            AggregateId: ListAggregateId,
            QueryType: PartySearchQueryType,
            ProjectionType: PartyIndexProjectionType,
            Payload: JsonSerializer.SerializeToElement(payload, HttpPartiesCommandClient.JsonOptions),
            EntityId: ListAggregateId);

        return PostPagedQueryAsync<PartySearchResult>(request, ct, requestCustomizer);
    }

    private static async Task<T> PayloadAsync<T>(Task<(T Payload, QueryDegradation Degradation)> response)
        => (await response.ConfigureAwait(false)).Payload;

    private async Task<(PagedResult<TItem> Page, QueryDegradation Degradation)> PostPagedQueryAsync<TItem>(
        SubmitQueryRequest request,
        CancellationToken ct,
        Func<HttpRequestMessage, CancellationToken, ValueTask>? requestCustomizer = null)
    {
        var (page, degradation) = await PostQueryAsync<PagedResult<TItem>>(request, ct, requestCustomizer)
            .ConfigureAwait(false);

        return (PartiesPagedResultAdapter.Normalize(page), degradation);
    }

    private async Task<(T Payload, QueryDegradation Degradation)> PostQueryAsync<T>(
        SubmitQueryRequest request,
        CancellationToken ct,
        Func<HttpRequestMessage, CancellationToken, ValueTask>? requestCustomizer = null)
    {
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, QueryGatewayPath)
        {
            Content = JsonContent.Create(request, options: HttpPartiesCommandClient.JsonOptions),
        };

        if (requestCustomizer is not null)
        {
            await requestCustomizer(httpRequest, ct).ConfigureAwait(false);
        }

        using HttpResponseMessage response = await _httpClient
            .SendAsync(httpRequest, ct)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            await HttpPartiesCommandClient.ThrowOnErrorAsync(response, ct).ConfigureAwait(false);
        }

        string? correlationId = null;
        try
        {
            using JsonDocument doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false),
                cancellationToken: ct).ConfigureAwait(false);

            if (doc.RootElement.TryGetProperty("correlationId", out JsonElement correlationIdElement)
                && correlationIdElement.ValueKind == JsonValueKind.String)
            {
                correlationId = correlationIdElement.GetString();
            }

            if (doc.RootElement.TryGetProperty("payload", out JsonElement payloadElement)
                && payloadElement.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
            {
                T payload = payloadElement.Deserialize<T>(HttpPartiesCommandClient.JsonOptions)
                    ?? throw new PartiesClientException(200, "OK", null, "Response body was null.", correlationId);
                return (payload, QueryDegradation.From(response));
            }
        }
        catch (JsonException)
        {
            throw new PartiesClientException(
                (int)response.StatusCode,
                response.ReasonPhrase ?? "OK",
                null,
                "Response did not contain a valid query payload.",
                correlationId);
        }

        throw new PartiesClientException(
            (int)response.StatusCode,
            response.ReasonPhrase ?? "OK",
            null,
            "Response did not contain a valid query payload.",
            correlationId);
    }

    private static string? FormatDate(DateTimeOffset? value)
        => value?.ToString("O", System.Globalization.CultureInfo.InvariantCulture);

    private static void ValidatePartyId(string partyId)
    {
        if (!SemanticId.IsValid(partyId))
        {
            throw new ArgumentException("PartyId must be a support-safe identifier.", nameof(partyId));
        }
    }

    private sealed record ListPartiesQueryPayload(
        int Page,
        int PageSize,
        string? Type,
        bool? Active,
        string? CreatedAfter,
        string? CreatedBefore,
        string? ModifiedAfter,
        string? ModifiedBefore);

    private sealed record SearchPartiesQueryPayload(
        string Query,
        int Page,
        int PageSize,
        string? Type,
        bool? Active,
        string? Mode,
        string? CaseId);
}
