using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;

using FluentValidation;
using FluentValidation.Results;

using Hexalith.EventStore.Client.Aggregates;
using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Replay;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.DomainService;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Authorization;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Events.Rejections;
using Microsoft.Extensions.Options;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Security;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hexalith.Parties.Domain;

internal sealed partial class PartyDomainProcessor(
    IEventPayloadProtectionService payloadProtectionService,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<PartyDomainProcessor> logger,
    IPartyErasureRecordStore? erasureRecordStore = null,
    PartyErasureOrchestrator? erasureOrchestrator = null,
    IHttpContextAccessor? httpContextAccessor = null,
    IPartyIdentityAuthority? identityAuthority = null,
    IIdentityHistoryCustody? identityHistoryCustody = null,
    IOptionsMonitor<PartyIdentityOptions>? identityOptions = null,
    ICurrentBindingCustody? currentCustody = null,
    TimeProvider? currentClock = null) : IDomainProcessor, IAsyncDomainProcessor, IAggregateReplay
#if HEXALITH_EVENTSTORE_CATALOG_API
    , IDomainCommandPayloadInventory
#endif
{
    private const string PartyDomain = "party";
    // Keep room for field-level diagnostics from ordinary composite commands while bounding
    // the number of entries written to a rejection event independently of the payload.
    private const int MaximumPersistedValidationFailures = 512;

    // Allowlist anchor - only types from this assembly may be resolved as command payload types.
    // Prevents Type.GetType from loading arbitrary assemblies via assembly-qualified wire data.
    private static readonly Assembly ContractsAssembly = typeof(CreateParty).Assembly;

#if HEXALITH_EVENTSTORE_CATALOG_API
    /// <summary>The finite payload inventory enforced by the actual custom processor, including its retry route.</summary>
    public IReadOnlyList<Type> CommandPayloadTypes => AllowedCommandPayloadTypes;
#endif

    private static readonly IReadOnlyList<Type> AllowedCommandPayloadTypes = Array.AsReadOnly<Type>([
        typeof(AddContactChannel),
        typeof(AddIdentifier),
        typeof(BeginPartyErasure),
        typeof(CancelPartyErasure),
        typeof(CompletePartyErasure),
        typeof(CreateParty),
        typeof(CreatePartyComposite),
        typeof(DeactivateParty),
        typeof(EraseParty),
        typeof(EstablishHumanActorBinding),
        typeof(LiftRestriction),
        typeof(MarkErasureVerified),
        typeof(MarkPartyEncryptionKeyDeleted),
        typeof(ProvisionAgentParty),
        typeof(ReactivateParty),
        typeof(RebindHumanActorBinding),
        typeof(RecordConsent),
        typeof(RemoveContactChannel),
        typeof(RemoveIdentifier),
        typeof(RestrictProcessing),
        typeof(RetryErasureVerification),
        typeof(RevokeConsent),
        typeof(RevokeHumanActorBinding),
        typeof(RotatePartyKey),
        typeof(SetIsNaturalPerson),
        typeof(UpdateContactChannel),
        typeof(UpdateOrganizationDetails),
        typeof(UpdatePartyComposite),
        typeof(UpdatePersonDetails)]);

    // Symmetric to envelope payload serialization. Deserializing with anything else risks
    // silently dropping required fields, which would yield false-pass / false-fail validation.
    private static readonly JsonSerializerOptions PayloadJsonOptions = PartiesJsonOptions.Default;

    private static readonly ConcurrentDictionary<string, Type?> CommandTypeCache = new(StringComparer.Ordinal);

    public Task<DomainResult> ProcessAsync(CommandEnvelope command, object? currentState)
        => ProcessAsync(
            command,
            currentState,
            httpContextAccessor?.HttpContext?.RequestAborted ?? CancellationToken.None);

    /// <inheritdoc />
    Task<DomainResult> IAsyncDomainProcessor.ProcessAsync(
        CommandEnvelope command,
        object? currentState,
        CancellationToken cancellationToken)
        => ProcessAsync(command, currentState, cancellationToken);

    public bool CanReplayAggregateType(string aggregateType) => new PartyAggregate().CanReplayAggregateType(aggregateType);

    public AggregateReconstructionResult Replay(AggregateReconstructionRequest request) => new PartyAggregate().Replay(request);

    internal async Task<DomainResult> ProcessAsync(
        CommandEnvelope command,
        object? currentState,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        cancellationToken.ThrowIfCancellationRequested();

        if (!string.Equals(command.Domain, PartyDomain, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("PartyDomainProcessor only handles the party domain.");
        }

        DomainResult? rejection = await TryRejectInvalidPayloadAsync(command, cancellationToken).ConfigureAwait(false);
        if (rejection is not null)
        {
            // Short-circuit before any payload unprotection or aggregate processing. Returning a
            // rejection result keeps the failure on the platform's normal IRejectionEvent path
            // (no dead-letter, no AggregateActor infrastructure-failure routing).
            return rejection;
        }

        Type? resolvedType = ResolveCommandType(command.CommandType);
        bool identityCommand = resolvedType == typeof(ProvisionAgentParty)
            || resolvedType == typeof(EstablishHumanActorBinding)
            || resolvedType == typeof(RebindHumanActorBinding)
            || resolvedType == typeof(RevokeHumanActorBinding);
        try
        {
            currentState = DomainStateReplay.SnapshotAware(currentState) ?? currentState;
        }
        catch (JsonException) when (identityCommand)
        {
            return RejectionFor(command.CommandType, "Identity", "SourceUnavailable");
        }

        IdentityAdmissionEvidence? identityEvidence = null;
        IdentityHistoryPolicy? identityPolicy = null;
        if (identityCommand)
        {
            identityEvidence = identityAuthority?.Admit(command).Evidence;
            if (identityEvidence is null || !ValidateIdentityPayloadScope(command, resolvedType!)
                || currentState is not null && currentState is not DomainServiceCurrentState
                || currentState is DomainServiceCurrentState source && (source.LastSnapshotSequence < 0
                    || source.CurrentSequence < source.LastSnapshotSequence
                    || source.Events.Count != source.CurrentSequence - source.LastSnapshotSequence))
            {
                return RejectionFor(command.CommandType, "Identity", "AuthorityUnavailable");
            }

            if (currentState is DomainServiceCurrentState identitySource)
            {
                long sequence = identitySource.LastSnapshotSequence;
                foreach (EventEnvelope envelope in identitySource.Events)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (envelope.Metadata.SequenceNumber != ++sequence || envelope.Metadata.TenantId != command.TenantId
                        || envelope.Metadata.Domain != command.Domain || envelope.Metadata.AggregateId != command.AggregateId)
                    {
                        return RejectionFor(command.CommandType, "Identity", "AuthorityUnavailable");
                    }
                }
            }

            if (resolvedType != typeof(ProvisionAgentParty) && command.Extensions?.ContainsKey("identity:current-v1") == true)
            {
                if (currentCustody is null || currentClock is null || currentState is not DomainServiceCurrentState
                    { LastSnapshotSequence: 0, SnapshotState: null }) return CurrentBindingLifecycle.Deny();
                try
                {
                    var prefix = (DomainServiceCurrentState)(await UnprotectCurrentStateAsync(command, currentState, cancellationToken)
                        .ConfigureAwait(false))!;
                    var bindings = new CurrentBindingLifecycle(currentCustody, currentClock);
                    PartyState party = bindings.Replay(command.AggregateIdentity, prefix, cancellationToken);
                    if (identityAuthority?.Admit(command).Evidence != identityEvidence) return CurrentBindingLifecycle.Deny();
                    var prepared = await bindings.PrepareAsync(command, party, prefix.CurrentSequence, identityEvidence, cancellationToken)
                        .ConfigureAwait(false);
                    cancellationToken.ThrowIfCancellationRequested();
                    return identityAuthority?.Admit(command).Evidence == identityEvidence ? prepared : CurrentBindingLifecycle.Deny();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
                catch { return CurrentBindingLifecycle.Deny(); }
            }

            identityPolicy = identityOptions?.CurrentValue.Policy;
            if (resolvedType != typeof(ProvisionAgentParty)
                && (identityHistoryCustody is null || identityPolicy is not { IsValid: true }))
            {
                return RejectionFor(command.CommandType, "Identity", "CustodyUnavailable");
            }
        }

        if (identityCommand && resolvedType != typeof(ProvisionAgentParty))
        {
            using JsonDocument identityPayload = JsonDocument.Parse(command.Payload);
            if (identityPayload.RootElement.GetProperty("policyId").GetString() != identityPolicy!.PolicyId)
            {
                return RejectionFor(command.CommandType, "Identity", "PolicyUnavailable");
            }
        }

        object? unprotectedState = await UnprotectCurrentStateAsync(command, currentState, cancellationToken)
            .ConfigureAwait(false);

        if (unprotectedState is PartyState { CurrentBinding: not null }
            or DomainServiceCurrentState { SnapshotState: PartyState { CurrentBinding: not null } }
            || unprotectedState is JsonElement { ValueKind: JsonValueKind.Object } json
                && json.EnumerateObject().Any(p => p.Name.Equals("currentBinding", StringComparison.OrdinalIgnoreCase)))
            return CurrentBindingLifecycle.Deny();

        PartyState? verifiedCurrent = null;
        if (unprotectedState is DomainServiceCurrentState full && full.Events.Any(item =>
            item.Metadata.EventTypeName.Split(',', 2)[0].Trim().Split('.').Last() == nameof(CurrentHumanBindingChanged)))
        {
            if (identityCommand || currentCustody is null || currentClock is null) return CurrentBindingLifecycle.Deny();
            try
            {
                verifiedCurrent = new CurrentBindingLifecycle(currentCustody, currentClock).Replay(command.AggregateIdentity, full, cancellationToken);
                if ((resolvedType == typeof(MarkPartyEncryptionKeyDeleted) || resolvedType == typeof(MarkErasureVerified)
                    || resolvedType == typeof(CompletePartyErasure) || resolvedType == typeof(RetryErasureVerification))
                    && !currentCustody.IsDestroyed(command.AggregateIdentity)) return CurrentBindingLifecycle.Deny();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch { return CurrentBindingLifecycle.Deny(); }
        }

        // A state object or a folded prefix cannot attest protection of the original stream.
        if (resolvedType == typeof(BeginPartyErasure) && unprotectedState is not null
            && (unprotectedState is not DomainServiceCurrentState replay || replay.LastSnapshotSequence != 0
                || !EventStorePartyPayloadProtectionAdapter.HasProtectedProfile(replay.Events)))
        {
            return RejectionFor(command.CommandType, "History", "ProtectionUnavailable");
        }

        if (identityCommand)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (identityAuthority?.Admit(command).Evidence != identityEvidence)
            {
                return RejectionFor(command.CommandType, "Identity", "AuthorityUnavailable");
            }

            if (resolvedType != typeof(ProvisionAgentParty) && identityOptions?.CurrentValue.Policy != identityPolicy)
            {
                return RejectionFor(command.CommandType, "Identity", "PolicyUnavailable");
            }

            cancellationToken.ThrowIfCancellationRequested();
            PartyState? identityState = DomainStateReplay.Rehydrate<PartyState>(unprotectedState);
            long sourcePosition = currentState is DomainServiceCurrentState source ? source.CurrentSequence : 0;
            IdentityHistoryPolicy? policy = identityPolicy;
            IdentityHistoryCustodyEvidence? custodyEvidence = null;
            if (resolvedType != typeof(ProvisionAgentParty))
            {
                using JsonDocument payload = JsonDocument.Parse(command.Payload);
                DateTimeOffset effectiveAt = payload.RootElement.GetProperty("effectiveAt").GetDateTimeOffset();
                custodyEvidence = await identityHistoryCustody!.AdmitAsync(command.AggregateIdentity, policy!, effectiveAt, cancellationToken)
                    .ConfigureAwait(false);
                cancellationToken.ThrowIfCancellationRequested();
                if (custodyEvidence?.Satisfies(policy!, effectiveAt) != true)
                {
                    return RejectionFor(command.CommandType, "Identity", "CustodyUnavailable");
                }
            }

            // Replay and custody may outlast the admission or reload its policy. Reverify
            // the original evidence at dispatch, then observe any provider cancellation.
            if (identityAuthority?.Admit(command).Evidence != identityEvidence)
            {
                return RejectionFor(command.CommandType, "Identity", "AuthorityUnavailable");
            }

            if (resolvedType != typeof(ProvisionAgentParty) && identityOptions?.CurrentValue.Policy != policy)
            {
                return RejectionFor(command.CommandType, "Identity", "PolicyUnavailable");
            }

            cancellationToken.ThrowIfCancellationRequested();
            var authorization = new IdentityCommandAuthorization(identityEvidence!, sourcePosition, policy, custodyEvidence);
            return resolvedType == typeof(ProvisionAgentParty)
                ? PartyAggregate.Handle(JsonSerializer.Deserialize<ProvisionAgentParty>(command.Payload, PayloadJsonOptions)! with { Authorization = authorization }, identityState)
                : resolvedType == typeof(EstablishHumanActorBinding)
                    ? PartyAggregate.Handle(JsonSerializer.Deserialize<EstablishHumanActorBinding>(command.Payload, PayloadJsonOptions)! with { Authorization = authorization }, identityState)
                    : resolvedType == typeof(RebindHumanActorBinding)
                        ? PartyAggregate.Handle(JsonSerializer.Deserialize<RebindHumanActorBinding>(command.Payload, PayloadJsonOptions)! with { Authorization = authorization }, identityState)
                        : PartyAggregate.Handle(JsonSerializer.Deserialize<RevokeHumanActorBinding>(command.Payload, PayloadJsonOptions)! with { Authorization = authorization }, identityState);
        }

        // Allocate the aggregate per invocation so the framework's ProcessAsync cannot
        // accidentally retain transient state across concurrent calls. PartyAggregate.Handle
        // methods are static - the allocation cost is negligible.
        PartyAggregate aggregate = new();
        // Only the verified fold can apply sealed transitions. Generic replay always refuses them.
        if (verifiedCurrent is not null) unprotectedState = verifiedCurrent;

        // Re-check cancellation right before dispatch: the unprotect/replay loop above can be
        // long-running for parties with thousands of events, and the framework's ProcessAsync
        // may not natively observe cancellation.
        cancellationToken.ThrowIfCancellationRequested();
        if (ResolveCommandType(command.CommandType) == typeof(RetryErasureVerification))
        {
            return await InvokeRetryErasureVerificationAsync(command, unprotectedState, cancellationToken)
                .ConfigureAwait(false);
        }

        DomainResult result = await aggregate.ProcessAsync(command, unprotectedState, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private static bool ValidateIdentityPayloadScope(CommandEnvelope envelope, Type commandType)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(envelope.Payload);
            JsonElement root = commandType == typeof(ProvisionAgentParty)
                ? document.RootElement.GetProperty("identity") : document.RootElement;
            return root.GetProperty("tenantId").GetString() == envelope.TenantId
                && root.GetProperty("partyId").GetString() == envelope.AggregateId;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            return false;
        }
    }

    private async Task<DomainResult> InvokeRetryErasureVerificationAsync(
        CommandEnvelope envelope,
        object? currentState,
        CancellationToken cancellationToken)
    {
        RetryErasureVerification command = JsonSerializer.Deserialize<RetryErasureVerification>(envelope.Payload, PayloadJsonOptions)
            ?? throw new InvalidOperationException("Validated RetryErasureVerification payload deserialized to null.");

        if (!string.Equals(command.TenantId, envelope.TenantId, StringComparison.Ordinal)
            || !string.Equals(command.PartyId, envelope.AggregateId, StringComparison.Ordinal))
        {
            return RejectionFor(envelope.CommandType, "Route", "RouteMismatch");
        }

        PartyState? state = RehydratePartyState(currentState);
        if (state is null)
        {
            return DomainResult.Rejection([new PartyNotFound { Message = "Party does not exist." }]);
        }

        if (state.ErasureStatus is ErasureStatus.Erased)
        {
            return DomainResult.NoOp();
        }

        if (state.ErasureStatus is not (ErasureStatus.KeyDestroyed or ErasureStatus.VerificationInProgress or ErasureStatus.Verified))
        {
            return DomainResult.Rejection([new PartyErasureInProgress
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                Status = state.ErasureStatus.ToString(),
                Message = "Erasure verification retry is not available for the current party state.",
            }]);
        }

        if (erasureRecordStore is null || erasureOrchestrator is null)
        {
            return RejectionFor(envelope.CommandType, "Contract", "ContractUnavailable");
        }

        await erasureOrchestrator.FenceKeyCreationAsync(command.TenantId, command.PartyId, cancellationToken).ConfigureAwait(false);
        ErasureCertificate? certificate = await erasureRecordStore
            .GetCertificateAsync(command.TenantId, command.PartyId, cancellationToken)
            .ConfigureAwait(false);
        if (command.RecoverKeyDestructionEvidence && (certificate is null
            || certificate.TenantId != command.TenantId || certificate.PartyId != command.PartyId
            || certificate.VerificationStatus != ErasureVerificationStatus.Verified
            || certificate.KeyVersionsDestroyed is null || certificate.KeyVersionsDestroyed.Any(version => version <= 0)))
        {
            // Foreign records are not ambiguous evidence for this party and cannot authorize recovery.
            if (certificate is not null && (certificate.TenantId != command.TenantId || certificate.PartyId != command.PartyId))
            {
                return RejectionFor(envelope.CommandType, "Certificate", "CertificateUnavailable");
            }

            DateTimeOffset recoveryStartedAt = DateTimeOffset.UtcNow;
            ErasureCertificate? fresh = await erasureOrchestrator.ExecuteKeyDestructionAsync(
                command.TenantId, command.PartyId, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            if (fresh is null || fresh.TenantId != command.TenantId || fresh.PartyId != command.PartyId
                || fresh.VerificationStatus != ErasureVerificationStatus.Verified
                || fresh.KeyVersionsDestroyed is null || fresh.KeyVersionsDestroyed.Any(version => version <= 0)
                || fresh.Timestamp < recoveryStartedAt || fresh.Timestamp > DateTimeOffset.UtcNow)
            {
                return RejectionFor(envelope.CommandType, "Certificate", "CertificateUnavailable");
            }

            await erasureRecordStore.SaveCertificateAsync(fresh, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            certificate = await erasureRecordStore.GetCertificateAsync(command.TenantId, command.PartyId, cancellationToken)
                .ConfigureAwait(false);
        }

        if (certificate is null || !await erasureOrchestrator.KeysAbsentAsync(command.TenantId, command.PartyId, cancellationToken).ConfigureAwait(false))
        {
            return RejectionFor(envelope.CommandType, "Certificate", "CertificateUnavailable");
        }

        ErasureVerificationReport? report = await erasureRecordStore
            .GetVerificationReportAsync(command.TenantId, command.PartyId, cancellationToken).ConfigureAwait(false);
        if (!IsComplete(report))
        {
            ErasureVerificationReport attempt = await erasureOrchestrator
                .ExecuteVerificationAsync(command.TenantId, command.PartyId, certificate, cancellationToken)
                .ConfigureAwait(false);
            await erasureRecordStore.SaveVerificationReportAsync(attempt, cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            report = await erasureRecordStore.GetVerificationReportAsync(command.TenantId, command.PartyId, cancellationToken)
                .ConfigureAwait(false);
        }

        bool IsComplete(ErasureVerificationReport? evidence)
            => evidence is not null && ErasureVerificationService.HasCompleteEvidence(evidence)
                && evidence.TenantId == command.TenantId && evidence.PartyId == command.PartyId
                && evidence.Timestamp >= certificate.Timestamp
                && certificate.TenantId == command.TenantId && certificate.PartyId == command.PartyId
                && certificate.VerificationStatus == ErasureVerificationStatus.Verified
                && certificate.KeyVersionsDestroyed is not null && certificate.KeyVersionsDestroyed.All(static v => v > 0);

        if (report is null || !IsComplete(report))
        {
            return DomainResult.NoOp();
        }

        List<IEventPayload> events = [];
        if (state.ErasureStatus is ErasureStatus.KeyDestroyed or ErasureStatus.VerificationInProgress)
        {
            events.Add(new ErasureVerified
            {
                PartyId = command.PartyId,
                TenantId = command.TenantId,
                VerifiedAt = report.Timestamp,
                VerificationReportId = string.IsNullOrWhiteSpace(envelope.CorrelationId)
                    ? "retry-erasure-verification"
                    : envelope.CorrelationId,
            });
        }

        events.Add(new PartyErased
        {
            PartyId = command.PartyId,
            TenantId = command.TenantId,
            ErasedAt = report.Timestamp,
            ErasureStatus = ErasureStatus.Erased.ToString(),
            VerificationStatus = report.OverallStatus.ToString(),
        });

        DomainResult result = DomainResult.Success(events);
        return result;
    }

    private static PartyState? RehydratePartyState(object? currentState)
    {
        if (currentState is null)
        {
            return null;
        }

        if (currentState is PartyState typed)
        {
            return typed;
        }

        if (currentState is DomainServiceCurrentState snapshotAware)
        {
            PartyState? state = snapshotAware.SnapshotState switch
            {
                null when snapshotAware.Events.Count == 0 => null,
                null => new PartyState(),
                PartyState snapshot => snapshot,
                JsonElement json when json.ValueKind == JsonValueKind.Null && snapshotAware.Events.Count == 0 => null,
                JsonElement json when json.ValueKind == JsonValueKind.Object => ReadPartyStateSnapshot(json),
                _ => ReadPartyStateSnapshot(JsonSerializer.SerializeToElement(snapshotAware.SnapshotState, PayloadJsonOptions)),
            };

            if (state is null)
            {
                return null;
            }

            foreach (EventEnvelope historicalEvent in snapshotAware.Events)
            {
                ApplyHistoricalEvent(state, historicalEvent);
            }

            return state;
        }

        if (currentState is JsonElement element && element.ValueKind == JsonValueKind.Object)
        {
            return ReadPartyStateSnapshot(element);
        }

        return null;
    }

    private static PartyState ReadPartyStateSnapshot(JsonElement snapshot)
    {
        PartyState state = new();
        if (TryGetProperty(snapshot, nameof(PartyState.ErasureStatus), out JsonElement erasureStatus)
            && TryReadErasureStatus(erasureStatus, out ErasureStatus status))
        {
            SetPrivateProperty(state, nameof(PartyState.ErasureStatus), status);
        }

        if (TryGetProperty(snapshot, nameof(PartyState.ErasedAt), out JsonElement erasedAt)
            && erasedAt.ValueKind == JsonValueKind.String
            && erasedAt.TryGetDateTimeOffset(out DateTimeOffset value))
        {
            SetPrivateProperty(state, nameof(PartyState.ErasedAt), value);
        }

        if (TryGetProperty(snapshot, nameof(PartyState.IsRestricted), out JsonElement isRestricted)
            && isRestricted.ValueKind is JsonValueKind.True or JsonValueKind.False)
        {
            SetPrivateProperty(state, nameof(PartyState.IsRestricted), isRestricted.GetBoolean());
        }

        return state;
    }

    private static bool TryGetProperty(JsonElement snapshot, string propertyName, out JsonElement value)
    {
        if (snapshot.TryGetProperty(propertyName, out value))
        {
            return true;
        }

        string camelCase = JsonNamingPolicy.CamelCase.ConvertName(propertyName);
        return snapshot.TryGetProperty(camelCase, out value);
    }

    private static bool TryReadErasureStatus(JsonElement element, out ErasureStatus status)
    {
        if (element.ValueKind == JsonValueKind.String
            && Enum.TryParse(element.GetString(), ignoreCase: true, out status))
        {
            return true;
        }

        if (element.ValueKind == JsonValueKind.Number
            && element.TryGetInt32(out int numeric)
            && Enum.IsDefined(typeof(ErasureStatus), numeric))
        {
            status = (ErasureStatus)numeric;
            return true;
        }

        status = ErasureStatus.Active;
        return false;
    }

    private static void SetPrivateProperty<T>(PartyState state, string propertyName, T value)
    {
        PropertyInfo property = typeof(PartyState).GetProperty(propertyName)
            ?? throw new InvalidOperationException($"PartyState property '{propertyName}' was not found.");
        property.SetValue(state, value);
    }

    private static void ApplyHistoricalEvent(PartyState state, EventEnvelope historicalEvent)
    {
        string eventTypeName = historicalEvent.Metadata.EventTypeName.Split(',', 2)[0].Trim();
        Type? eventType = ContractsAssembly.GetType(eventTypeName, throwOnError: false)
            ?? ContractsAssembly.GetTypes().SingleOrDefault(type => string.Equals(type.Name, eventTypeName, StringComparison.Ordinal));
        if (eventType is null)
        {
            return;
        }

        object? payload = JsonSerializer.Deserialize(historicalEvent.Payload, eventType, PayloadJsonOptions);
        if (payload is null)
        {
            return;
        }

        MethodInfo? apply = typeof(PartyState).GetMethod(nameof(PartyState.Apply), [eventType]);
        _ = apply?.Invoke(state, [payload]);
    }

    private async Task<DomainResult?> TryRejectInvalidPayloadAsync(
        CommandEnvelope command,
        CancellationToken cancellationToken)
    {
        Type? commandType = ResolveCommandType(command.CommandType);
        if (commandType is null)
        {
            // Fail-closed on unresolved command types: a command whose payload type cannot be
            // located in the contracts assembly cannot be validated, and silently skipping
            // validation would let an attacker bypass FluentValidation by mangling CommandType.
            LogUnresolvedCommandType(command.CommandType);
            return RejectionFor(command.CommandType, "CommandType", "UnresolvedCommandType");
        }

        // A validation rejection is itself persisted. Deny unattributable writes first.
        if (commandType == typeof(EraseParty) || commandType == typeof(CancelPartyErasure)
            || commandType == typeof(RecordConsent) || commandType == typeof(RevokeConsent)
            || commandType == typeof(RestrictProcessing) || commandType == typeof(LiftRestriction))
        {
            _ = GdprActor.Require(command);
        }

        // Use a synchronous scope: validators are stateless and have no async resources.
        // AsyncServiceScope would force an `await using` whose disposal awaiter does not accept
        // ConfigureAwait, breaking the project-wide CA2007 rule.
        using IServiceScope scope = serviceScopeFactory.CreateScope();
        Type validatorType = typeof(IValidator<>).MakeGenericType(commandType);
        if (scope.ServiceProvider.GetService(validatorType) is not IValidator validator)
        {
            // Preserve the four legacy aggregate-only commands. This exception applies only
            // when no validator resolves, so a host-supplied validator still runs normally.
            if (commandType == typeof(MarkPartyEncryptionKeyDeleted)
                || commandType == typeof(MarkErasureVerified)
                || commandType == typeof(CompletePartyErasure)
                || commandType == typeof(RotatePartyKey))
            {
                return null;
            }

            LogValidatorMissing(commandType.FullName ?? commandType.Name);
            return RejectionFor(commandType.FullName ?? commandType.Name, "CommandType", "ValidatorNotRegistered");
        }

        if (command.Payload.Length == 0)
        {
            return RejectionFor(command.CommandType, "Payload", "EmptyPayload");
        }

        object? payload;
        try
        {
            payload = JsonSerializer.Deserialize(command.Payload, commandType, PayloadJsonOptions);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or ArgumentException)
        {
            // Note: ex.Message is intentionally not surfaced to the rejection event - it can carry
            // payload fragments (offset context, field excerpts) that would end up in persisted
            // events and operator logs. Log the underlying exception type at debug for diagnostics.
            LogPayloadDeserializationFailure(command.CommandType, ex.GetType().Name);
            return RejectionFor(command.CommandType, "Payload", "InvalidJson");
        }

        if (payload is null)
        {
            return RejectionFor(command.CommandType, "Payload", "InvalidJson");
        }

        // The envelope selects the persisted stream. An ordinary payload ID cannot
        // authorize generic creation in the reserved provisioning namespace.
        if (AgentPartyIdMapping.IsReserved(command.AggregateId)
            && (payload is CreateParty create && create.PartyId != command.AggregateId
                || payload is CreatePartyComposite composite && composite.PartyId != command.AggregateId))
        {
            return RejectionFor(command.CommandType, nameof(CreateParty.PartyId), "RouteMismatch");
        }

        IValidationContext context = (IValidationContext)Activator.CreateInstance(
            typeof(ValidationContext<>).MakeGenericType(commandType),
            payload)!;

        ValidationResult result = await validator
            .ValidateAsync(context, cancellationToken)
            .ConfigureAwait(false);

        if (result.IsValid)
        {
            return null;
        }

        IReadOnlyList<PartyValidationFailure> failures = [.. result.Errors
            .Take(MaximumPersistedValidationFailures)
            .Select(failure => new PartyValidationFailure
            {
                PropertyName = failure.PropertyName ?? string.Empty,
                ErrorCode = failure.ErrorCode ?? "ValidationFailure",
            })];

        return DomainResult.Rejection(
            [new PartyCommandValidationRejected
            {
                CommandType = commandType.FullName ?? commandType.Name,
                Failures = failures,
            }]);
    }

    private static DomainResult RejectionFor(string commandType, string propertyName, string errorCode)
        => DomainResult.Rejection(
            [new PartyCommandValidationRejected
            {
                CommandType = commandType,
                Failures = [new PartyValidationFailure { PropertyName = propertyName, ErrorCode = errorCode }],
            }]);

    private static Type? ResolveCommandType(string commandType)
    {
        if (string.IsNullOrWhiteSpace(commandType))
        {
            return null;
        }

        return CommandTypeCache.GetOrAdd(commandType, ResolveCommandTypeUncached);
    }

    private static Type? ResolveCommandTypeUncached(string commandType)
    {
        // Strip optional assembly suffix and surrounding whitespace/quotes that may sneak in
        // through wire serialization variants.
        string typeName = commandType.Split(',', 2)[0].Trim().Trim('"', '\'');
        if (typeName.Length == 0)
        {
            return null;
        }

        // Restrict resolution to the contracts assembly - never call Type.GetType on raw wire
        // input, which would happily load arbitrary assemblies from the probing path given an
        // assembly-qualified attacker-controlled name like "Foo, EvilAssembly".
        Type? exact = ContractsAssembly.GetType(typeName, throwOnError: false);
        if (exact is not null && AllowedCommandPayloadTypes.Contains(exact))
        {
            return exact;
        }

        // Short-name fallback only succeeds when exactly one type in the contracts assembly
        // matches by Name. Multiple matches resolve to null so command-type ambiguity fails-closed.
        Type[] candidates = [.. AllowedCommandPayloadTypes
            .Where(type => string.Equals(type.Name, typeName, StringComparison.Ordinal))
            .Take(2)];
        return candidates.Length == 1 ? candidates[0] : null;
    }

    private async Task<object?> UnprotectCurrentStateAsync(
        CommandEnvelope command,
        object? currentState,
        CancellationToken cancellationToken)
    {
        if (currentState is not DomainServiceCurrentState state)
        {
            return currentState;
        }

        // Validate and detach the complete stored tail before invoking any provider.
        // A redaction marker is an output of this boundary, never an admitted source format.
        bool hasSnapshot = state.SnapshotState is not null
            and not JsonElement { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined };
        if (state.LastSnapshotSequence < 0 || state.CurrentSequence < state.LastSnapshotSequence
            || state.LastSnapshotSequence == 0 && hasSnapshot
            || state.LastSnapshotSequence > 0 && !hasSnapshot
            || state.Events.Count != state.CurrentSequence - state.LastSnapshotSequence)
        {
            throw new InvalidOperationException("Party replay source metadata, scope or checkpoint is inconsistent.");
        }

        var sourceEvents = new EventEnvelope[state.Events.Count];
        int index = 0;
        foreach (EventEnvelope envelope in state.Events)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (envelope.Metadata.SequenceNumber != state.LastSnapshotSequence + index + 1
                || envelope.Metadata.TenantId != command.TenantId || envelope.Metadata.Domain != command.Domain
                || envelope.Metadata.AggregateId != command.AggregateId || envelope.Metadata.MetadataVersion != 1
                || envelope.Metadata.EventContractType is not null || envelope.Metadata.PayloadVersion is not null
                || envelope.Metadata.SerializationFormat is not ("json" or "json+pdenc-v1" or "json+identity-history-v1"))
            {
                throw new InvalidOperationException("Party replay source metadata, scope or checkpoint is inconsistent.");
            }

            sourceEvents[index++] = new EventEnvelope(envelope.Metadata, envelope.Payload.ToArray(), envelope.Extensions);
            cancellationToken.ThrowIfCancellationRequested();
        }

        object? snapshotState = !hasSnapshot
            ? null
            : await payloadProtectionService.UnprotectSnapshotStateAsync(command.AggregateIdentity, state.SnapshotState!, cancellationToken)
                .ConfigureAwait(false);
        if (state.LastSnapshotSequence > 0
            && snapshotState is null or JsonElement { ValueKind: JsonValueKind.Null or JsonValueKind.Undefined })
        {
            throw new InvalidOperationException("Party replay protection did not preserve the required snapshot.");
        }

        var events = new List<EventEnvelope>(state.Events.Count);
        bool keyDestroyed = HasCommittedKeyDestruction(sourceEvents);
        foreach (EventEnvelope envelope in sourceEvents)
        {
            // Per-iteration cancellation: streams of thousands of events were previously
            // un-cancellable inside this loop because only the network call observed CT.
            cancellationToken.ThrowIfCancellationRequested();

            (PayloadProtectionResult result, bool detectedKeyDestruction) = await UnprotectEnvelopeOrRedactAsync(
                command,
                envelope,
                keyDestroyed,
                cancellationToken).ConfigureAwait(false);
            if (detectedKeyDestruction)
            {
                keyDestroyed = true;
            }

            if (result.SerializationFormat != "json"
                || result.Metadata is not { State: PayloadProtectionState.Unprotected,
                    MetadataVersion: EventStorePayloadProtectionMetadata.CurrentMetadataVersion })
            {
                throw new InvalidOperationException("Party replay protection did not produce supported unprotected application JSON.");
            }

            events.Add(new EventEnvelope(
                envelope.Metadata with { SerializationFormat = result.SerializationFormat },
                result.PayloadBytes,
                envelope.Extensions));
        }

        return state with { SnapshotState = snapshotState, Events = events };
    }

    private static bool HasCommittedKeyDestruction(IReadOnlyList<EventEnvelope> sourceEvents)
    {
        for (int index = 0; index < sourceEvents.Count; index++)
        {
            EventEnvelope envelope = sourceEvents[index];
            if (!string.Equals(envelope.Metadata.SerializationFormat, "json", StringComparison.Ordinal))
            {
                continue;
            }

            string eventType = envelope.Metadata.EventTypeName;
            if (string.Equals(eventType, typeof(PartyEncryptionKeyDeleted).FullName, StringComparison.Ordinal)
                || string.Equals(eventType, nameof(PartyEncryptionKeyDeleted), StringComparison.Ordinal)
                || string.Equals(eventType, typeof(PartyErased).FullName, StringComparison.Ordinal)
                || string.Equals(eventType, nameof(PartyErased), StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Unprotect an event payload, or fall back to redaction (encrypted markers replaced with
    /// JSON null) when decryption fails because the party key has been destroyed. After a party's
    /// encryption key has been destroyed (post-erasure), the lifecycle commands
    /// <c>MarkPartyEncryptionKeyDeleted</c>, <c>MarkErasureVerified</c>, and
    /// <c>CompletePartyErasure</c> only need erasure-status flags from non-encrypted events;
    /// redacting earlier encrypted events keeps Apply-replay working without tripping the
    /// decryption circuit breaker across multi-event streams or consecutive lifecycle commands.
    /// </summary>
    private async Task<(PayloadProtectionResult Result, bool DetectedKeyDestruction)> UnprotectEnvelopeOrRedactAsync(
        CommandEnvelope command,
        EventEnvelope envelope,
        bool keyAlreadyDestroyed,
        CancellationToken cancellationToken)
    {
        if (keyAlreadyDestroyed
            && string.Equals(envelope.Metadata.SerializationFormat, "json+pdenc-v1", StringComparison.Ordinal))
        {
            PayloadProtectionResult redacted = PartyPayloadProtectionService.RedactProtectedPayload(
                envelope.Payload,
                envelope.Metadata.SerializationFormat);
            return redacted.SerializationFormat == "json-redacted"
                ? (redacted with { SerializationFormat = "json" }, true)
                : throw new InvalidOperationException("Party profile redaction did not produce supported application JSON.");
        }

        try
        {
            // Preserve the validated bytes for destroyed-profile redaction even if the provider mutates its input.
            PayloadProtectionResult unprotected = await payloadProtectionService
                .UnprotectEventPayloadAsync(
                    command.AggregateIdentity,
                    envelope.Metadata.EventTypeName,
                    envelope.Payload.ToArray(),
                    envelope.Metadata.SerializationFormat,
                    cancellationToken)
                .ConfigureAwait(false);
            return (unprotected, false);
        }
        catch (Exception ex) when (envelope.Metadata.SerializationFormat == "json+pdenc-v1"
            && PartyEncryptionKeyDestroyedException.IsMatch(ex))
        {
            ErasureCertificate? certificate = erasureRecordStore is null ? null
                : await erasureRecordStore.GetCertificateAsync(command.TenantId, command.AggregateId, cancellationToken)
                    .ConfigureAwait(false);
            if (certificate is not { VerificationStatus: ErasureVerificationStatus.Verified, KeyVersionsDestroyed: not null }
                || certificate.TenantId != command.TenantId || certificate.PartyId != command.AggregateId
                || certificate.KeyVersionsDestroyed.Any(static version => version <= 0))
            {
                throw;
            }

            LogRehydrationFallbackToRedaction(
                envelope.Metadata.EventTypeName,
                ex.GetType().Name);
            PayloadProtectionResult redacted = PartyPayloadProtectionService.RedactProtectedPayload(envelope.Payload, envelope.Metadata.SerializationFormat);
            // Only locally generated profile redaction may enter strict SDK JSON replay.
            // Stored envelopes and the security service's audit marker remain unchanged.
            return redacted.SerializationFormat == "json-redacted"
                ? (redacted with { SerializationFormat = "json" }, true)
                : throw new InvalidOperationException("Party profile redaction did not produce supported application JSON.");
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Falling back to redacted event payload during rehydration for event {EventTypeName}: {ExceptionType}")]
    private partial void LogRehydrationFallbackToRedaction(string eventTypeName, string exceptionType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejecting Parties command with unresolved CommandType {CommandType}")]
    private partial void LogUnresolvedCommandType(string commandType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Rejecting Parties command type {CommandType}: no FluentValidation validator is registered")]
    private partial void LogValidatorMissing(string commandType);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Rejecting Parties command {CommandType}: payload deserialization failed with {ExceptionType}")]
    private partial void LogPayloadDeserializationFailure(string commandType, string exceptionType);
}
