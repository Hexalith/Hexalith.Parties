using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Server.Identity;
using Hexalith.Platform.Identity;
using Hexalith.Tenants.Authorization;
using Hexalith.Tenants.Contracts.Identity;

namespace Hexalith.Parties.IntegrationTests.Identity;

internal sealed partial class SyntheticBindingAuthority : ICurrentReaderAuthority
{
    internal const string First = "01HX0000000000000000000001";
    internal const string Second = "01HX0000000000000000000002";
    internal bool ReadMember { get; set; } = true;
    internal long AliasGeneration { get; set; } = 1;
    internal string MappedActor { get; set; } = First;
    internal long Version { get; set; } = 1;
    internal bool CandidatePermission { get; set; } = true;

    public async Task<CurrentReaderGrant?> ObserveAsync(string principal, string? issuer, IdentityAdmissionScope scope,
        DateTimeOffset started, DateTimeOffset expires, CancellationToken token)
    {
        bool caller = issuer is not null;
        if (!Permission || (caller ? principal != "human/" + scope.TenantId || scope.AggregateId != "party-1"
            : !CandidatePermission || principal != "resolver" || scope.AggregateId is not ("party-1" or "org"))) return null;
        var membership = await new BindingReaderAuthority(this, this, clock).ObserveAsync(scope.TenantId, principal,
            started, expires, token).ConfigureAwait(false);
        return membership is null ? null : new(scope, principal, issuer, caller ? MappedActor : null,
            caller ? Version : 0, AliasGeneration, new(membership.NativeProof, membership.VerifiedAt), expires);
    }

    public bool Current(CurrentReaderGrant grant, ActorRegistryEntry? actor)
    {
        lock (fence)
        {
            return Permission && Gap is null && grant.Revision == AliasGeneration
                && (grant.Issuer is null ? CandidatePermission : MappedActor == grant.Actor && Version == grant.BindingVersion)
                && grant.Membership.Proof == Source(TenantIdentity.ForTenant(grant.Scope.TenantId)).NativeProof
                && (actor is null || Registry.GetValueOrDefault(actor.ActorId) == actor);
        }
    }
}
