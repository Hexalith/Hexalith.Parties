using System.Text.Json.Serialization;
using Hexalith.EventStore.Contracts.Events;

namespace Hexalith.Parties.Contracts.Events;

/// <summary>One authenticated transition. Only an unexpired, unclosed grant can be opened.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CurrentHumanBindingChanged(
    string TenantId, string PartyId, string PolicyId, int Format, string Operation,
    long Position, long BindingVersion, DateTimeOffset EffectiveAt, DateTimeOffset? ValidUntil,
    string? GrantKey, byte[]? Grant, byte[] Receipt, byte[] Authentication) : IEventPayload
{
    /// <summary>Current policy, independent of historical retention.</summary>
    public const string Policy = "party-actor-current-v1";
}
