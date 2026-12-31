using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Contracts.Streams;
using Hexalith.EventStore.Server.Identity;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Platform.Identity;
using Hexalith.Tenants.Authorization;
using Hexalith.Tenants.Contracts.Enums;
using Hexalith.Tenants.Contracts.Events;
using Hexalith.Tenants.Contracts.Identity;

namespace Hexalith.Parties.IntegrationTests.Identity;

/// <summary>Simulates authenticated inputs and native source storage. Tenants performs the real folds.</summary>
internal sealed partial class SyntheticBindingAuthority(MutableUtcClock clock, Lock fence) :
    ICurrentBindingAuthority, IAuthoritativeEventStreamReader, INativeSourceMetadataReader
{
    internal const string Operator = "01HX0000000000000000000003";
    internal const string SecondOperator = "01HX0000000000000000000004";
    internal const string SecondWriter = "second-writer";
    internal const string Writer = "identity-writer";
    public Dictionary<string, ActorRegistryEntry> Registry { get; } = new()
    {
        ["01HX0000000000000000000001"] = new("01HX0000000000000000000001", 7, true, "source"),
        ["01HX0000000000000000000002"] = new("01HX0000000000000000000002", 8, true, "source"),
        [SecondOperator] = new(SecondOperator, 5, true, "source"),
        [Operator] = new(Operator, 5, true, "source"),
    };
    public bool Cleanup { get; set; }
    public bool Membership { get; set; } = true;
    public bool Administrator { get; set; } = true;
    public bool Permission { get; set; } = true;
    public string? Gap { get; set; }

    public async Task<(NativeSourceObservation Tenant, NativeSourceObservation Administrators, DateTimeOffset ExpiresAt)?>
        ObserveAsync(ClaimsPrincipal human, string writer, string operatorId, IdentityAdmissionScope scope, bool cleanup,
            DateTimeOffset started, CancellationToken cancellationToken)
    {
        if (human.FindFirst(PartiesClaimTypes.Subject)?.Value != (operatorId == Operator ? "admin/" : "other/") + scope.TenantId
            || operatorId is not (Operator or SecondOperator) || writer is not (Writer or SecondWriter) || !Permission || cleanup && !Cleanup) return null;
        var end = started.AddSeconds(30);
        var observation = await new BindingWriterAuthority(this, this, clock).ObserveAsync(scope.TenantId, writer,
            human.FindFirst(PartiesClaimTypes.Subject)!.Value, started, end, cancellationToken).ConfigureAwait(false);
        return observation is { } sources ? (sources.Tenant, sources.Administrators, end) : null;
    }

    public bool Current(IdentityAdmissionEvidence evidence, string conditions, bool cleanup)
    {
        using var doc = JsonDocument.Parse(conditions);
        var body = doc.RootElement;
        return Permission && (!cleanup || Cleanup) && Administrator && Membership && Gap is null
            && Registry.TryGetValue(evidence.TargetActorId!, out var actor) && actor.ActorId == evidence.TargetActorId
            && actor.Revision == evidence.ActorRevision && actor.Active == evidence.ActorActive
            && evidence.OperatorActorId is Operator or SecondOperator
            && Registry.TryGetValue(evidence.OperatorActorId, out var op) && op.ActorId == evidence.OperatorActorId
            && op.Active && op.Revision == body.GetProperty("operatorRevision").GetInt64()
            && evidence.SourceId is Writer or SecondWriter
            && body.GetProperty("tenant").Deserialize<NativeSourceObservation>()!.Proof == Source(TenantIdentity.ForTenant(evidence.Scope.TenantId)).NativeProof
            && body.GetProperty("administrators").Deserialize<NativeSourceObservation>()!.Proof == Source(TenantIdentity.ForGlobalAdministrators()).NativeProof;
    }

    public Task<AuthoritativeStreamReadResult> ReadAsync(AggregateIdentity identity, CancellationToken cancellationToken)
    {
        lock (fence) return Task.FromResult(new AuthoritativeStreamReadResult(Source(identity), null));
    }

    Task<NativeSourceObservation?> INativeSourceMetadataReader.ReadAsync(AggregateIdentity identity, CancellationToken cancellationToken)
    {
        lock (fence) return Task.FromResult<NativeSourceObservation?>(new(Source(identity).NativeProof!, clock.UtcNow));
    }

    private AuthoritativeEventStream Source(AggregateIdentity id)
    {
        List<object> values;
        if (id.Domain == "tenants")
        {
            values = [new TenantCreated(id.AggregateId, "synthetic", null, DateTimeOffset.UnixEpoch),
                new UserAddedToTenant(id.AggregateId, Writer, TenantRole.TenantOwner),
                new UserAddedToTenant(id.AggregateId, SecondWriter, TenantRole.TenantOwner),
                new UserAddedToTenant(id.AggregateId, "resolver", TenantRole.TenantReader),
                new UserAddedToTenant(id.AggregateId, "human/" + id.AggregateId, TenantRole.TenantReader)];
            if (!ReadMember) values.Add(new TenantDisabled(id.AggregateId, clock.UtcNow));
            if (!Membership) values.Add(new UserRemovedFromTenant(id.AggregateId, Writer));
        }
        else
        {
            values = [new GlobalAdministratorSet("system", "admin/tenant-a"), new GlobalAdministratorSet("system", "admin/tenant-b"),
                new GlobalAdministratorSet("system", "admin/tenant-c"), new GlobalAdministratorSet("system", "other/tenant-a")];
            if (!Administrator) values.Add(new GlobalAdministratorRemoved("system", "admin/tenant-a"));
        }
        var proof = NativeSourceProofCodec.CreateSeed(id, "01ARZ3NDEKTSV4RRFFQ69G5FAV");
        var events = new List<StreamReadEvent>();
        foreach (object value in values)
        {
            byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value, JsonSerializerOptions.Web);
            int position = events.Count + 1;
            var item = new StreamReadEvent(position, value.GetType().FullName!, bytes, "json", 1, "event-" + position,
                null, null, clock.UtcNow, "source");
            proof = NativeSourceProofCodec.ExtendDigest(proof, id, position, item.MessageId, Convert.ToHexStringLower(SHA256.HashData(bytes)));
            events.Add(item);
        }

        return new(id, events.Count, clock.UtcNow, Gap == id.Domain ? [] : events, "fresh") { NativeProof = proof };
    }
}
