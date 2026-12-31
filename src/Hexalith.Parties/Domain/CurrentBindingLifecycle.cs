using System.Security.Cryptography;
using System.Text.Json;

using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Events.Rejections;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Results;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Queries;

namespace Hexalith.Parties.Domain;

/// <summary>One request, one complete verified prefix. No history or snapshot fallback.</summary>
internal sealed class CurrentBindingLifecycle(ICurrentBindingCustody custody, TimeProvider clock)
{
    private sealed record ProtectedGrant(string ActorId, long Revision, string LogicalId);

    private readonly Dictionary<string, ProtectedBindingOutcome> _outcomes = new(StringComparer.Ordinal);
    private static readonly JsonSerializerOptions Strict = new(PartiesJsonOptions.Default)
    {
        AllowDuplicateProperties = false,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
    };

    internal static DomainResult Deny() => DomainResult.Rejection([new HumanActorBindingRejected("binding-unavailable")]);

    internal PartyState Replay(AggregateIdentity target, DomainServiceCurrentState source, CancellationToken token)
    {
        DateTimeOffset now = clock.GetUtcNow();
        if (source.SnapshotState is not null || source.LastSnapshotSequence != 0 || source.CurrentSequence != source.Events.Count
            || source.CurrentSequence < 1) throw Invalid();
        var events = new List<StreamReadEvent>();
        var changes = new List<CurrentHumanBindingChanged>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in source.Events)
        {
            token.ThrowIfCancellationRequested();
            var m = item.Metadata;
            if (m.TenantId != target.TenantId || m.Domain != target.Domain || m.AggregateId != target.AggregateId
                || m.SequenceNumber != events.Count + 1 || m.SerializationFormat != "json" || m.MetadataVersion != 1) throw Invalid();
            events.Add(new(m.SequenceNumber, m.EventTypeName, item.Payload, m.SerializationFormat, m.MetadataVersion,
                m.MessageId, m.CorrelationId, m.CausationId, m.Timestamp, m.UserId));
            if (m.EventTypeName == typeof(CurrentHumanBindingChanged).FullName)
            {
                var change = JsonSerializer.Deserialize<CurrentHumanBindingChanged>(item.Payload, EventOptions) ?? throw Invalid();
                if (change.TenantId != target.TenantId || change.PartyId != target.AggregateId || change.Position != m.SequenceNumber
                    || change.GrantKey is { } key && !keys.Add(key)
                    || change.Receipt is not { Length: > 28 } || change.Authentication is not { Length: 32 }
                    || !CryptographicOperations.FixedTimeEquals(change.Authentication, Authenticate(target, change))) throw Invalid();
                changes.Add(change);
            }
        }

        PartyState state = PartyIdentitySourceFold.Fold(new(target, source.CurrentSequence, now, events, "command"), token, true);
        if (state.HumanActorTransitions.Count != 0 || state.HumanBindingVersion != changes.Count
            || !custody.Confirm(target, source.CurrentSequence, state.CurrentBinding?.Authentication, now)) throw Invalid();

        if (custody.IsDestroyed(target))
        {
            if (state.ErasureStatus is ErasureStatus.Active or ErasureStatus.ErasurePending) throw Invalid();
            return state;
        }
        if (state.ErasureStatus is not (ErasureStatus.Active or ErasureStatus.ErasurePending or ErasureStatus.ErasureInProgress))
            throw Invalid();

        long revision = 0;
        foreach (var change in changes)
        {
            token.ThrowIfCancellationRequested();
            var outcome = Read<ProtectedBindingOutcome>(target, null, change.Receipt, Facts(change));
            var receipt = outcome.Receipt;
            bool revoke = change.ValidUntil is null;
            if (!Canonical(receipt.LogicalId) || receipt != Result(change, receipt.LogicalId)
                || receipt.EffectiveAt.Offset != TimeSpan.Zero || outcome.Intent is not { Length: 32 }
                || outcome.GrantRevision <= 0 || outcome.ObservedRevision < outcome.GrantRevision
                || (revoke ? outcome.GrantRevision != revision || outcome.Disabled && revision == outcome.ObservedRevision
                    : outcome.Disabled || outcome.ObservedRevision != outcome.GrantRevision)
                || !_outcomes.TryAdd(receipt.LogicalId, outcome)) throw Invalid();
            revision = outcome.GrantRevision;
        }

        if (state.CurrentBinding is { GrantKey: { } live } last && now < last.ValidUntil && !custody.IsLive(target, live, now))
            throw Invalid();
        return state;
    }

    /// <summary>Select only the final authenticated grant. Never open a former grant or a retained binding.</summary>
    internal CurrentHumanEvidence? Select(AggregateIdentity target, PartyState state, long head)
    {
        if (state.Type != PartyType.Person || !state.IsActive || state.IsRestricted || state.ErasureStatus != ErasureStatus.Active
            || state.CurrentBinding is not { GrantKey: { } key, Grant: not null, ValidUntil: { } end } last
            || clock.GetUtcNow() < last.EffectiveAt || clock.GetUtcNow() >= end || !custody.IsLive(target, key, clock.GetUtcNow()))
            return null;
        var actor = ReadGrant(target, last);
        return Eligible(target, state, head, actor.ActorId, actor.Revision, true)
            ? new(actor.ActorId, actor.Revision, last.BindingVersion, last.EffectiveAt, end) : null;
    }

    /// <summary>Current eligibility only. The caller must fence the observed registry and source through release.</summary>
    internal bool Eligible(AggregateIdentity target, PartyState state, long head, string actorId, long revision, bool active)
    {
        DateTimeOffset now = clock.GetUtcNow();
        if (!active || revision <= 0 || !state.IsActive || state.IsRestricted || state.ErasureStatus != ErasureStatus.Active
            || state.CurrentBinding is not { GrantKey: { } key, Grant: not null, ValidUntil: { } end } last
            || now < last.EffectiveAt || now >= end || !custody.Confirm(target, head, last.Authentication, now)
            || !custody.IsLive(target, key, now)) return false;
        var actor = ReadGrant(target, last);
        DateTimeOffset released = clock.GetUtcNow();
        return actor.ActorId == actorId && actor.Revision == revision && released >= now && released < end
            && custody.Confirm(target, head, last.Authentication, released) && custody.IsLive(target, key, released);
    }

    private static readonly JsonSerializerOptions EventOptions = new(PartiesJsonOptions.Default) { AllowDuplicateProperties = false };

    internal async Task<DomainResult> PrepareAsync(CommandEnvelope command, PartyState state, long head,
        IdentityAdmissionEvidence admission, CancellationToken token)
    {
        var target = command.AggregateIdentity;
        // The three catalogued operations have identical fields. Reject unknown or ambiguous input.
        using var document = JsonDocument.Parse(command.Payload, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var body = document.RootElement;
        var intent = body.Deserialize<EstablishHumanActorBinding>(Strict) ?? throw Invalid();
        string operation = command.CommandType.Split('.').Last();
        bool revoke = operation == nameof(RevokeHumanActorBinding);
        bool establish = operation == nameof(EstablishHumanActorBinding);
        bool lookup = intent.BindingPurpose is "receipt-v1" or "cleanup-receipt-v1";
        bool cleanup = intent.BindingPurpose is "cleanup-v1" or "cleanup-receipt-v1";
        DateTimeOffset at = intent.EffectiveAt;
        DateTimeOffset now = clock.GetUtcNow();
        var last = state.CurrentBinding;
        if (body.EnumerateObject().Count() != 11 || !body.TryGetProperty("expectedBindingVersion", out _)
            || command.CommandType != typeof(EstablishHumanActorBinding).Namespace + "." + operation
            || !establish && !revoke && operation != nameof(RebindHumanActorBinding)
            || intent.PolicyId != CurrentHumanBindingChanged.Policy || string.IsNullOrWhiteSpace(intent.OperatorProof)
            || intent.BindingPurpose is not ("write-v1" or "receipt-v1" or "cleanup-v1" or "cleanup-receipt-v1")
            || cleanup && !revoke || state.ErasureStatus != ErasureStatus.Active || intent.PartyId != target.AggregateId
            || intent.TenantId != target.TenantId || !Canonical(intent.LogicalId) || !Canonical(intent.ActorId)
            || intent.LogicalId == intent.ActorId || intent.LogicalId == admission.OperatorActorId
            || intent.LogicalId == command.MessageId || intent.LogicalId == admission.SourceId
            || admission.TargetActorId != intent.ActorId || !Canonical(admission.OperatorActorId)
            || admission.SourceId == admission.OperatorActorId || admission.ActorRevision < intent.ActorRevision
            || intent.ActorRevision <= 0 || admission.IssuedAt > now || now >= admission.ExpiresAt
            || at.Offset != TimeSpan.Zero || !lookup && (admission.ActorRevision != intent.ActorRevision || admission.ActorActive == cleanup))
            return Deny();

        byte[] comparison = Intent(target, command.CommandType, admission, intent);
        if (comparison.Length != 32) return Deny();
        if (_outcomes.TryGetValue(intent.LogicalId, out var saved))
        {
            return saved.Disabled == cleanup && CryptographicOperations.FixedTimeEquals(comparison, saved.Intent)
                ? new PartyIdentityCommandResult([], saved.Receipt) : Deny();
        }
        if (lookup || intent.ExpectedPartyRevision != head || intent.ExpectedBindingVersion != state.HumanBindingVersion
            || !state.HasBeenCreated || state.Type != PartyType.Person || !state.IsActive || state.IsRestricted
            || at < state.CreatedAt || at > admission.IssuedAt
            || (establish ? at < (last?.ValidUntil ?? last?.EffectiveAt ?? state.CreatedAt)
                : last?.ValidUntil is not { } end || at <= last.EffectiveAt || at >= end || now >= end)) return Deny();

        long grantRevision = intent.ActorRevision;
        if (!establish)
        {
            var actor = ReadGrant(target, last!);
            if (actor.ActorId == intent.ActorId && actor.Revision > intent.ActorRevision
                || revoke && (actor.ActorId != intent.ActorId || cleanup && actor.Revision == intent.ActorRevision)) return Deny();
            if (revoke) grantRevision = actor.Revision;
        }

        DateTimeOffset? until = revoke ? null : at.AddDays(90);
        if (until <= now) return Deny();
        string? key = revoke ? null : await custody.StageAsync(target, command.MessageId, token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var change = new CurrentHumanBindingChanged(target.TenantId, target.AggregateId, intent.PolicyId, 1, operation,
            checked(head + 1), checked(state.HumanBindingVersion + 1), at, until, key, null, [], []);
        byte[] facts = Facts(change);
        var receipt = Result(change, intent.LogicalId);
        var outcome = new ProtectedBindingOutcome(receipt, comparison, grantRevision, intent.ActorRevision, cleanup);
        change = change with
        {
            Grant = revoke ? null : Seal(target, key, new ProtectedGrant(intent.ActorId, grantRevision, intent.LogicalId), facts),
            Receipt = Seal(target, null, outcome, facts),
        };
        change = change with { Authentication = Authenticate(target, change) };
        if (change.Authentication.Length != 32) return Deny();
        state.ApplyVerified(change);
        DateTimeOffset ready = clock.GetUtcNow();
        if (ready < now || ready >= admission.ExpiresAt || !establish && ready >= last!.ValidUntil
            || !custody.Confirm(target, head, last?.Authentication, ready)) return Deny();
        return new PartyIdentityCommandResult([change], receipt);
    }

    private static CurrentBindingReceipt Result(CurrentHumanBindingChanged e, string id)
        => new(id, e.Operation, e.Position, e.BindingVersion, e.EffectiveAt, e.ValidUntil);

    private byte[] Intent(AggregateIdentity target, string operation, IdentityAdmissionEvidence admission, EstablishHumanActorBinding intent)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new { version = 1, operation, admission.SourceId,
            admission.OperatorActorId, intent = intent with { BindingPurpose = null, OperatorProof = null } }, Strict);
        try { return custody.CompareIntent(target, bytes); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    private byte[] Authenticate(AggregateIdentity target, CurrentHumanBindingChanged change)
        => custody.Authenticate(target, JsonSerializer.SerializeToUtf8Bytes(new { facts = Facts(change), change.Grant, change.Receipt }));

    internal static byte[] Facts(CurrentHumanBindingChanged change)
        => JsonSerializer.SerializeToUtf8Bytes(new { domain = "party", kind = nameof(CurrentHumanBindingChanged),
            expectedHead = change.Position - 1, previousVersion = change.BindingVersion - 1,
            transition = change with { Authentication = [], Receipt = [], Grant = null } });

    private ProtectedGrant ReadGrant(AggregateIdentity target, CurrentHumanBindingChanged change)
    {
        var actor = Read<ProtectedGrant>(target, change.GrantKey, change.Grant!, Facts(change));
        if (!Canonical(actor.ActorId) || !_outcomes.TryGetValue(actor.LogicalId, out var outcome)
            || actor.Revision != outcome.GrantRevision || outcome.Receipt.Position != change.Position) throw Invalid();
        return actor;
    }

    private T Read<T>(AggregateIdentity target, string? key, byte[] ciphertext, byte[] facts)
    {
        byte[] bytes = custody.Open(target, key, ciphertext, facts);
        try { return JsonSerializer.Deserialize<T>(bytes, Strict) ?? throw Invalid(); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    private byte[] Seal<T>(AggregateIdentity target, string? key, T value, byte[] facts)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value, Strict);
        try
        {
            byte[] cipher = custody.Seal(target, key, bytes, facts);
            if (cipher.Length != bytes.Length + 28 || cipher.AsSpan().IndexOf(bytes) >= 0
                || !custody.VerifySeal(target, key, cipher, bytes, facts)) throw Invalid();
            return cipher;
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    private static bool Canonical(string? id) => id is { Length: 26 } && id[0] <= '7'
        && id.All(c => "0123456789ABCDEFGHJKMNPQRSTVWXYZ".Contains(c, StringComparison.Ordinal));

    private static InvalidOperationException Invalid() => new("Current binding unavailable.");
}
