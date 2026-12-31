using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Queries;
using Hexalith.Parties.Contracts.ValueObjects;

namespace Hexalith.Parties.Client;

public sealed partial class HttpPartiesIdentityClient
{
    private static readonly JsonSerializerOptions CurrentWire = new(PartiesJsonOptions.Default)
    {
        AllowDuplicateProperties = false,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
    };

    /// <inheritdoc/>
    public Task<CurrentPartyResult> VerifyPartyCallerAsync(string tenantId, VerifyPartyCaller query,
        CancellationToken cancellationToken = default)
        => ReadCurrentAsync(tenantId, query?.PartyId, query, cancellationToken);

    /// <inheritdoc/>
    public Task<CurrentPartyResult> ResolvePredefinedApproverAsync(string tenantId, ResolvePredefinedApprover query,
        CancellationToken cancellationToken = default)
        => ReadCurrentAsync(tenantId, query?.PartyId, query, cancellationToken);

    private async Task<CurrentPartyResult> ReadCurrentAsync<T>(string tenant, string? party, T query, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        CurrentPartyResult refused = new(PartyIdentityOutcome.Unavailable, null);
        try
        {
            if (party is null || query is VerifyPartyCaller expected &&
                (!IsCanonicalActorId(expected.AuthenticatedHumanActorId) || expected.HumanActorBindingVersion <= 0))
                return new(PartyIdentityOutcome.Denied, null);
            ValidateScope(tenant, tenant, party);
            string id = UniqueIdHelper.GenerateSortableUniqueStringId();
            var request = new SubmitQueryRequest(tenant, "party", party, typeof(T).FullName!,
                Payload: JsonSerializer.SerializeToElement(query, PartiesJsonOptions.Default), EntityId: party);
            using var message = new HttpRequestMessage(HttpMethod.Post, "api/v1/queries")
            {
                Content = JsonContent.Create(request, options: PartiesJsonOptions.Default),
            };
            message.Headers.Add("X-Correlation-ID", id);
            message.Headers.CacheControl = new() { NoStore = true };
            DateTimeOffset start = _completionClock.GetUtcNow();
            long timestamp = _completionClock.GetTimestamp();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30), _completionClock);
            using var requestLifetime = CancellationTokenSource.CreateLinkedTokenSource(token, deadline.Token);
            var work = requestLifetime.Token;
            using var response = await httpClient.SendAsync(message, work).ConfigureAwait(false);
            work.ThrowIfCancellationRequested();
            if (response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized)
                return new(PartyIdentityOutcome.Denied, null);
            if (response.StatusCode != HttpStatusCode.OK) return refused;
            var root = await response.Content.ReadFromJsonAsync<JsonElement>(CurrentWire, work).ConfigureAwait(false);
            if (!root.GetProperty("success").GetBoolean() || root.GetProperty("correlationId").GetString() != id
                || root.EnumerateObject().Any(p => p.Name is not ("payload" or "success" or "correlationId")
                    && !(p.Name is "metadata" or "errorMessage" && p.Value.ValueKind == JsonValueKind.Null))) return refused;
            JsonElement payload = root.GetProperty("payload");
            var result = payload.Deserialize<CurrentPartyResult>(CurrentWire);
            // Reject permissive enum conversions, omitted flags and extra or ambiguous fields.
            if (result is null || !Enum.IsDefined(result.Outcome)
                || !JsonElement.DeepEquals(payload, JsonSerializer.SerializeToElement(result, PartiesJsonOptions.Default))) return refused;
            work.ThrowIfCancellationRequested();
            if (result.Outcome != PartyIdentityOutcome.Resolved) return result.Evidence is null ? result : refused;
            DateTimeOffset now = _completionClock.GetUtcNow();
            if (result.Evidence is not { ContractVersion: 1, SourcePosition: > 0, IsActive: true,
                    IsRestricted: false, IsErasingOrErased: false } e || e.TenantId != tenant || e.PartyId != party
                || e.ObservationId != id || e.ObservedAt.Offset != TimeSpan.Zero || e.ObservedAt < start || e.ObservedAt > now
                || now - start >= TimeSpan.FromSeconds(30) || _completionClock.GetElapsedTime(timestamp) >= TimeSpan.FromSeconds(30))
                return refused;
            if (e.Classification == PartyIdentityClassification.Organization)
                return query is ResolvePredefinedApprover && e.HumanBinding is null ? result : refused;
            if (e.Classification != PartyIdentityClassification.Human
                || e.HumanBinding is not { ActorRevision: > 0, HumanActorBindingVersion: > 0 } human
                || !IsCanonicalActorId(human.AuthenticatedHumanActorId) || human.HumanActorBindingVersion >= e.SourcePosition
                || human.ValidFrom.Offset != TimeSpan.Zero || human.ValidUntil.Offset != TimeSpan.Zero
                || human.ValidFrom > e.ObservedAt || now >= human.ValidUntil || human.ValidUntil != human.ValidFrom.AddDays(90)
                || query is VerifyPartyCaller caller && (caller.AuthenticatedHumanActorId != human.AuthenticatedHumanActorId
                    || caller.HumanActorBindingVersion != human.HumanActorBindingVersion)) return refused;
            return result;
        }
        catch (Exception)
        {
            token.ThrowIfCancellationRequested();
            return refused;
        }
    }
}
