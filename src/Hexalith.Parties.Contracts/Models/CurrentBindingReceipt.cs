using System.Text.Json.Serialization;

namespace Hexalith.Parties.Contracts.Models;

/// <summary>Original actor-free outcome. A receipt never attests current eligibility.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CurrentBindingReceipt(
    string LogicalId, string Operation, long Position, long BindingVersion,
    DateTimeOffset EffectiveAt, DateTimeOffset? ValidUntil);
