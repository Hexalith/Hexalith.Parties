using System.Text.Json;

using Hexalith.EventStore.Client.Security;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.Parties.Authorization;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Queries;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Domain;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Queries;

/// <summary>Private selection stage for conditional gateway dispatch. A selection is never a public result.
/// The gateway must obtain registry confirmation and call the eligibility predicate under its release fence.</summary>
internal sealed class CurrentPartyIdentityReader(IHostEnvironment environment, IIdentityAdmissionProof verifier,
    IEventPayloadProtectionService protection, TimeProvider clock, IOptionsMonitor<PartyIdentityOptions> options,
    ICurrentBindingCustody? custody = null)
{
    internal async Task<(byte[] Observation, Func<bool> Eligible)?> SelectAsync(QueryEnvelope query,
        IdentityAdmissionScope scope, EventEnvelope[] source, CancellationToken token)
    {
        if (!environment.IsDevelopment() || custody is null) return null;
        using var deadline = new PartyIdentityQueryDeadline(TimeSpan.FromSeconds(30), clock, token, clock.GetTimestamp());
        deadline.ApplyTimeout(await deadline.RunAsync(_ => options.CurrentValue.QueryTimeout).ConfigureAwait(false));
        return await deadline.ReadAsync<(byte[], Func<bool>)?>(async ct =>
        {
            var target = new AggregateIdentity(query.TenantId, query.Domain, query.AggregateId);
            if (target.Domain != "party" || query.EntityId != target.AggregateId || query.IsGlobalAdmin || query.IsDelegated
                || query.Paging is not null || !scope.LogicalId.StartsWith("current-read-v1.", StringComparison.Ordinal)
                || scope != new IdentityAdmissionScope(target.TenantId, target.Domain, target.AggregateId, query.QueryType,
                    query.CorrelationId, scope.LogicalId, IdentityAdmissionProof.Digest(query.Payload))) return null;
            var admitted = verifier.Verify(query.IdentityAdmissionProof, scope);
            if (admitted is null || admitted.SourceId != query.UserId || admitted.ActorActive || admitted.ActorRevision != 0
                || admitted.OperatorActorId is not null) return null;
            bool caller = query.QueryType == typeof(VerifyPartyCaller).FullName;
            using var doc = JsonDocument.Parse(query.Payload, new JsonDocumentOptions { AllowDuplicateProperties = false });
            var body = doc.RootElement;
            if (body.GetProperty("partyId").GetString() != target.AggregateId || body.EnumerateObject().Count() != (caller ? 3 : 1)
                || (caller ? admitted.TargetActorId is null || admitted.TargetActorId != body.GetProperty("authenticatedHumanActorId").GetString()
                    : query.QueryType != typeof(ResolvePredefinedApprover).FullName || admitted.TargetActorId is not null)) return null;

            var started = clock.GetUtcNow();
            var events = new List<EventEnvelope>(source.Length);
            foreach (var item in source)
            {
                ct.ThrowIfCancellationRequested();
                var m = item.Metadata;
                if (m.TenantId != target.TenantId || m.Domain != target.Domain || m.AggregateId != target.AggregateId) return null;
                var clear = await protection.UnprotectEventPayloadAsync(target, m.EventTypeName, item.Payload.ToArray(),
                    m.SerializationFormat, ct).ConfigureAwait(false);
                events.Add(new(m with { SerializationFormat = clear.SerializationFormat }, clear.PayloadBytes, item.Extensions));
            }
            var lifecycle = new CurrentBindingLifecycle(custody, clock);
            var state = lifecycle.Replay(target, new(null, events, 0, events.Count), ct);
            if (!state.HasBeenCreated || !state.IsActive || state.IsRestricted || state.ErasureStatus != ErasureStatus.Active
                || state.Type is not (PartyType.Person or PartyType.Organization)) return null;
            var human = lifecycle.Select(target, state, events.Count);
            if (state.Type == PartyType.Person && human is null
                || caller && (human is null || human.AuthenticatedHumanActorId != admitted.TargetActorId
                    || human.HumanActorBindingVersion != body.GetProperty("humanActorBindingVersion").GetInt64())) return null;
            var observed = clock.GetUtcNow();
            if (observed < started || observed < admitted.IssuedAt || state.CreatedAt > observed) return null;
            var evidence = new CurrentPartyObservation(1, target.TenantId, target.AggregateId,
                human is null ? PartyIdentityClassification.Organization : PartyIdentityClassification.Human,
                state.IsActive, state.IsRestricted, false, events.Count, query.CorrelationId, observed, human);
            bool Eligible() => clock.GetUtcNow() >= observed && verifier.Verify(query.IdentityAdmissionProof, scope) == admitted
                && (human is null ? custody.Confirm(target, events.Count, null, clock.GetUtcNow()) && !custody.IsDestroyed(target)
                    : lifecycle.Eligible(target, state, events.Count, human.AuthenticatedHumanActorId, human.ActorRevision, true));
            return Eligible() ? (JsonSerializer.SerializeToUtf8Bytes(evidence, PartiesJsonOptions.Default), Eligible) : null;
        }).ConfigureAwait(false);
    }
}
