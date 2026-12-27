using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using SemanticId = Hexalith.Parties.Contracts.ValueObjects.PartyIdentifier;

namespace Hexalith.Parties.Client.AdminPortal;

public sealed class HttpAdminPortalGdprClient : IAdminPortalGdprClient
{
    private const string CommandGatewayPath = "api/v1/commands";
    private const string QueryGatewayPath = "api/v1/queries";
    private const string PartyDomain = "party";

    private readonly HttpClient _httpClient;
    private readonly PartiesClientOptions _options;

    public HttpAdminPortalGdprClient(HttpClient httpClient)
        : this(httpClient, Options.Create(new PartiesClientOptions()))
    {
    }

    [ActivatorUtilitiesConstructor]
    public HttpAdminPortalGdprClient(HttpClient httpClient, IOptions<PartiesClientOptions> options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<AdminPortalGdprCommandResult> RequestErasureAsync(string partyId, CancellationToken cancellationToken)
        => PostCommandAsync(
            partyId,
            new EraseParty { PartyId = partyId, TenantId = _options.Tenant },
            AdminPortalGdprRoutes.EraseParty,
            cancellationToken);

    public Task<AdminPortalGdprCommandResult> CancelErasureAsync(string partyId, CancellationToken cancellationToken)
        => PostCommandAsync(
            partyId,
            new CancelPartyErasure { PartyId = partyId, TenantId = _options.Tenant },
            AdminPortalGdprRoutes.CancelErasure,
            cancellationToken);

    public async Task<PartyErasureStatusRecord?> GetErasureStatusAsync(string partyId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(partyId);
        PartyErasureStatusRecord? status = await PostNullableQueryAsync<PartyErasureStatusRecord>(
            partyId,
            queryType: "GetErasureStatus",
            projectionType: PartyProjectionNames.Detail,
            payload: new PartyQueryPayload(partyId),
            cancellationToken).ConfigureAwait(false);
        if (status is not null && (status.TenantId != _options.Tenant || status.PartyId != partyId))
        {
            throw new JsonException("Unexpected erasure status scope.");
        }

        return status;
    }

    public async Task<ErasureCertificate?> GetErasureCertificateAsync(string partyId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(partyId);
        ErasureCertificate? certificate = await PostNullableQueryAsync<ErasureCertificate>(
            partyId,
            queryType: "GetErasureCertificate",
            projectionType: PartyProjectionNames.Detail,
            payload: new PartyQueryPayload(partyId),
            cancellationToken).ConfigureAwait(false);
        if (certificate is not null && (certificate.TenantId != _options.Tenant || certificate.PartyId != partyId))
        {
            throw new JsonException("Unexpected certificate scope.");
        }

        return certificate;
    }

    public Task<AdminPortalGdprCommandResult> RetryErasureVerificationAsync(string partyId, CancellationToken cancellationToken)
        => PostCommandAsync(
            partyId,
            new RetryErasureVerification { PartyId = partyId, TenantId = _options.Tenant },
            AdminPortalGdprRoutes.RetryVerification,
            cancellationToken);

    public Task<AdminPortalGdprCommandResult> RestrictProcessingAsync(
        string partyId,
        string? reason,
        CancellationToken cancellationToken)
        => PostCommandAsync(
            partyId,
            new RestrictProcessing { PartyId = partyId, TenantId = _options.Tenant, Reason = reason },
            AdminPortalGdprRoutes.RestrictProcessing,
            cancellationToken);

    public Task<AdminPortalGdprCommandResult> LiftRestrictionAsync(string partyId, CancellationToken cancellationToken)
        => PostCommandAsync(
            partyId,
            new LiftRestriction { PartyId = partyId, TenantId = _options.Tenant },
            AdminPortalGdprRoutes.LiftRestriction,
            cancellationToken);

    public Task<AdminPortalGdprCommandResult> AddConsentAsync(
        string partyId,
        string channelId,
        string purpose,
        LawfulBasis lawfulBasis,
        CancellationToken cancellationToken)
    {
        ValidateChannelId(channelId);
        ValidatePurpose(purpose);

        return PostCommandAsync(
            partyId,
            new RecordConsent
            {
                PartyId = partyId,
                TenantId = _options.Tenant,
                ChannelId = channelId,
                Purpose = purpose,
                LawfulBasis = lawfulBasis,
            },
            AdminPortalGdprRoutes.Consent,
            cancellationToken);
    }

    public Task<AdminPortalGdprCommandResult> RevokeConsentAsync(string partyId, string consentId, CancellationToken cancellationToken)
    {
        ValidateConsentId(consentId);

        return PostCommandAsync(
            partyId,
            new RevokeConsent { PartyId = partyId, TenantId = _options.Tenant, ConsentId = consentId },
            AdminPortalGdprRoutes.ConsentById,
            cancellationToken);
    }

    public Task<IReadOnlyList<ConsentRecord>> GetConsentAsync(string partyId, CancellationToken cancellationToken)
        => GetConsentFromPartyDetailAsync(partyId, cancellationToken);

    public async Task<AdminPortalExportDownload> ExportPartyDataAsync(string partyId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(partyId);
        PartyDataPortabilityPackage package = await PostQueryAsync<PartyDataPortabilityPackage>(
            partyId,
            queryType: "ExportPartyData",
            projectionType: PartyProjectionNames.Detail,
            payload: new PartyQueryPayload(partyId),
            cancellationToken).ConfigureAwait(false);

        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(package, HttpPartiesCommandClient.JsonOptions);
        return new AdminPortalExportDownload(
            PartyExportFileName.Build(package.PartyId, package.ExportedAt),
            "application/json",
            payload);
    }

    public static AdminPortalGdprOutcome MapGdprOutcome(
        int status,
        string? title = null,
        string? detail = null,
        IEnumerable<string>? globalErrors = null)
        => status switch
        {
            401 => AdminPortalGdprOutcome.AuthenticationRequired,
            403 => PartiesTextHeuristics.ContainsTenant(title)
                || PartiesTextHeuristics.ContainsTenant(detail)
                || (globalErrors?.Any(PartiesTextHeuristics.ContainsTenant) == true)
                ? AdminPortalGdprOutcome.MissingTenant
                : AdminPortalGdprOutcome.Forbidden,
            404 => AdminPortalGdprOutcome.NotFound,
            409 => AdminPortalGdprOutcome.ErasureInProgress,
            410 => AdminPortalGdprOutcome.Erased,
            501 => AdminPortalGdprOutcome.ContractUnavailable,
            400 or 422 => AdminPortalGdprOutcome.ValidationRejected,
            408 or 429 => AdminPortalGdprOutcome.TransientFailure,
            >= 500 => AdminPortalGdprOutcome.TransientFailure,
            _ => AdminPortalGdprOutcome.Unknown,
        };

    public async Task<IReadOnlyList<ProcessingActivityRecord>> GetProcessingRecordsAsync(string partyId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(partyId);
        ProcessingActivityRecord[] records = await PostQueryAsync<ProcessingActivityRecord[]>(
            partyId,
            queryType: "GetProcessingRecords",
            projectionType: PartyProjectionNames.Detail,
            payload: new PartyQueryPayload(partyId),
            cancellationToken).ConfigureAwait(false);

        return records;
    }

    /// <inheritdoc/>
    public async Task<ProcessingActivityPage> GetProcessingRecordsPageAsync(string partyId, int pageSize, string? cursor, CancellationToken cancellationToken)
    {
        ValidateAggregateId(partyId);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, 100);
        var request = new SubmitQueryRequest(Tenant: _options.Tenant, Domain: PartyDomain, AggregateId: partyId,
            QueryType: "GetProcessingRecords", ProjectionType: PartyProjectionNames.Detail,
            Payload: JsonSerializer.SerializeToElement(new PartyQueryPayload(partyId), HttpPartiesCommandClient.JsonOptions),
            EntityId: partyId) { Paging = new QueryPagingOptions(PageSize: pageSize, Cursor: cursor) };
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync(QueryGatewayPath, request, HttpPartiesCommandClient.JsonOptions, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode) await ThrowQueryErrorAsync(response, cancellationToken).ConfigureAwait(false);
        using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false), cancellationToken: cancellationToken).ConfigureAwait(false);
        var records = document.RootElement.GetProperty("payload").Deserialize<ProcessingActivityRecord[]>(HttpPartiesCommandClient.JsonOptions)
            ?? throw new InvalidOperationException("Processing-history payload is missing.");
        QueryPagingMetadata? paging = document.RootElement.TryGetProperty("metadata", out JsonElement metadata)
            && metadata.TryGetProperty("paging", out JsonElement pagingElement)
            ? pagingElement.Deserialize<QueryPagingMetadata>(HttpPartiesCommandClient.JsonOptions) : null;
        if (paging is null || paging.PageSize != pageSize || records.Length > pageSize || paging.HasMore is null
            || paging.HasMore == true && (records.Length == 0 || string.IsNullOrWhiteSpace(paging.NextCursor) || paging.NextCursor == cursor)
            || paging.HasMore == false && paging.NextCursor is not null
            || paging.TotalCount is < 0 || paging.TotalCount < records.Length
            || string.IsNullOrWhiteSpace(cursor) && paging.HasMore == false && paging.TotalCount is { } total && total != records.Length
            || records.Any(record => record is null || record.SequenceNumber < 0 || record.PartyId != partyId || record.TenantId != _options.Tenant)
            || !records.Select(record => record.SequenceNumber).SequenceEqual(records.Select(record => record.SequenceNumber).Distinct().Order()))
            throw new InvalidOperationException("Processing-history paging metadata is incomplete.");
        return new(records, paging.NextCursor, paging.TotalCount);
    }

    private async Task<AdminPortalGdprCommandResult> PostCommandAsync<TCommand>(
        string aggregateId,
        TCommand command,
        string route,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aggregateId);
        ArgumentNullException.ThrowIfNull(command);

        if (!SemanticId.IsValid(aggregateId))
        {
            throw new ArgumentException("AggregateId must be a support-safe identifier.", nameof(aggregateId));
        }

        string messageId = UniqueIdHelper.GenerateSortableUniqueStringId();
        var request = new EventStoreCommandRequest(
            MessageId: messageId,
            Tenant: _options.Tenant,
            Domain: PartyDomain,
            AggregateId: aggregateId,
            CommandType: typeof(TCommand).FullName ?? typeof(TCommand).Name,
            Payload: JsonSerializer.SerializeToElement(command, HttpPartiesCommandClient.JsonOptions),
            CorrelationId: messageId,
            Extensions: null);

        using HttpResponseMessage response = await _httpClient
            .PostAsJsonAsync(CommandGatewayPath, request, HttpPartiesCommandClient.JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            return await OutcomeFromErrorAsync(response, cancellationToken).ConfigureAwait(false);
        }

        string? correlationId = await ReadCorrelationIdAsync(response, cancellationToken).ConfigureAwait(false);
        return new AdminPortalGdprCommandResult(AdminPortalGdprOutcome.Accepted, correlationId ?? messageId);
    }

    private async Task<T> PostQueryAsync<T>(
        string aggregateId,
        string queryType,
        string projectionType,
        object? payload,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aggregateId);
        ValidateAggregateId(aggregateId);

        var request = new SubmitQueryRequest(
            Tenant: _options.Tenant,
            Domain: PartyDomain,
            AggregateId: aggregateId,
            QueryType: queryType,
            ProjectionType: projectionType,
            Payload: payload is null ? null : JsonSerializer.SerializeToElement(payload, HttpPartiesCommandClient.JsonOptions),
            EntityId: aggregateId);

        using HttpResponseMessage response = await _httpClient
            .PostAsJsonAsync(QueryGatewayPath, request, HttpPartiesCommandClient.JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            await ThrowQueryErrorAsync(response, cancellationToken).ConfigureAwait(false);
        }

        using JsonDocument doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false),
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (doc.RootElement.TryGetProperty("payload", out JsonElement payloadElement)
            && payloadElement.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined)
        {
            return payloadElement.Deserialize<T>(HttpPartiesCommandClient.JsonOptions)
                ?? throw new PartiesClientException((int)response.StatusCode, "OK", null, "Query payload was null.", null);
        }

        throw new PartiesClientException((int)response.StatusCode, "OK", null, "Response did not contain a query payload.", null);
    }

    private async Task<T?> PostNullableQueryAsync<T>(
        string aggregateId,
        string queryType,
        string projectionType,
        object? payload,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aggregateId);
        ValidateAggregateId(aggregateId);

        var request = new SubmitQueryRequest(
            Tenant: _options.Tenant,
            Domain: PartyDomain,
            AggregateId: aggregateId,
            QueryType: queryType,
            ProjectionType: projectionType,
            Payload: payload is null ? null : JsonSerializer.SerializeToElement(payload, HttpPartiesCommandClient.JsonOptions),
            EntityId: aggregateId);

        using HttpResponseMessage response = await _httpClient
            .PostAsJsonAsync(QueryGatewayPath, request, HttpPartiesCommandClient.JsonOptions, cancellationToken)
            .ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            await ThrowQueryErrorAsync(response, cancellationToken).ConfigureAwait(false);
        }

        using JsonDocument doc = await JsonDocument.ParseAsync(
            await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false),
            cancellationToken: cancellationToken).ConfigureAwait(false);

        if (doc.RootElement.TryGetProperty("success", out JsonElement success) && success.ValueKind != JsonValueKind.True)
        {
            throw new JsonException("Erasure query failed.");
        }

        if (doc.RootElement.TryGetProperty("payload", out JsonElement payloadElement))
        {
            return payloadElement.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
                ? default
                : payloadElement.Deserialize<T>(HttpPartiesCommandClient.JsonOptions);
        }

        if (typeof(T) == typeof(PartyErasureStatusRecord))
        {
            throw new JsonException("Missing erasure status payload.");
        }

        return default;
    }

    private async Task<PartyDetail> GetPartyDetailAsync(string partyId, CancellationToken cancellationToken)
        => await PostQueryAsync<PartyDetail>(
            partyId,
            queryType: "GetParty",
            projectionType: PartyProjectionNames.Detail,
            payload: null,
            cancellationToken).ConfigureAwait(false);

    private async Task<IReadOnlyList<ConsentRecord>> GetConsentFromPartyDetailAsync(
        string partyId,
        CancellationToken cancellationToken)
    {
        PartyDetail detail = await GetPartyDetailAsync(partyId, cancellationToken).ConfigureAwait(false);
        return detail.ConsentRecords;
    }

    private static async Task<string?> ReadCorrelationIdAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentLength == 0)
        {
            return null;
        }

        try
        {
            using JsonDocument doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false),
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return doc.RootElement.TryGetProperty("correlationId", out JsonElement element)
                && element.ValueKind == JsonValueKind.String
                ? element.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static async Task<AdminPortalGdprCommandResult> OutcomeFromErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        string? rawDetail = await TryReadDetailAsync(response, cancellationToken).ConfigureAwait(false);
        AdminPortalGdprOutcome outcome = MapGdprOutcome((int)response.StatusCode, detail: rawDetail);

        return new AdminPortalGdprCommandResult(outcome, null, SanitizeDetail(rawDetail));
    }

    private static async Task ThrowQueryErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        AdminPortalGdprCommandResult result = await OutcomeFromErrorAsync(response, cancellationToken).ConfigureAwait(false);
        throw new PartiesClientException(
            (int)response.StatusCode,
            result.Outcome.ToString(),
            null,
            result.Detail,
            result.CorrelationId);
    }

    private static async Task<string?> TryReadDetailAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using JsonDocument doc = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false),
                cancellationToken: cancellationToken).ConfigureAwait(false);

            if (doc.RootElement.TryGetProperty("detail", out JsonElement detail)
                && detail.ValueKind == JsonValueKind.String)
            {
                return detail.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    private static string? SanitizeDetail(string? detail)
        => string.IsNullOrWhiteSpace(detail)
            ? detail
            : "Operation details are available from the server audit trail.";

    private static void ValidateAggregateId(string aggregateId)
    {
        if (!SemanticId.IsValid(aggregateId))
        {
            throw new ArgumentException("AggregateId must be a support-safe identifier.", nameof(aggregateId));
        }
    }

    private static void ValidateChannelId(string channelId)
    {
        if (!ConsentIdentifier.IsValidChannelId(channelId))
        {
            throw new ArgumentException("ChannelId must be a support-safe identifier.", nameof(channelId));
        }
    }

    private static void ValidateConsentId(string consentId)
    {
        if (!ConsentIdentifier.IsValidConsentId(consentId))
        {
            throw new ArgumentException("ConsentId must be a support-safe identifier.", nameof(consentId));
        }
    }

    private static void ValidatePurpose(string purpose)
    {
        if (!string.IsNullOrWhiteSpace(purpose)
            && ConsentIdentifier.IsValidPurpose(purpose.Trim()))
        {
            return;
        }

        throw new ArgumentException(
            "Purpose must contain 1 to 100 ASCII alphanumeric characters, hyphens, or underscores.",
            nameof(purpose));
    }

    private sealed record PartyQueryPayload(string PartyId);

    private sealed record EventStoreCommandRequest(
        string MessageId,
        string Tenant,
        string Domain,
        string AggregateId,
        string CommandType,
        JsonElement Payload,
        string? CorrelationId,
        Dictionary<string, string>? Extensions);
}
