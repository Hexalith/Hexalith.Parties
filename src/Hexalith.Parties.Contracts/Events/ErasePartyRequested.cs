using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

using Hexalith.EventStore.Contracts.Events;

namespace Hexalith.Parties.Contracts.Events;

public sealed record ErasePartyRequested : IEventPayload
{
    public ErasePartyRequested()
    {
    }

    // Only the historical JSON reader permits an absent actor. Keep every other
    // required member explicit because SetsRequiredMembers disables inference.
    [JsonConstructor]
    [SetsRequiredMembers]
    private ErasePartyRequested(
        string partyId,
        string tenantId,
        DateTimeOffset requestedAt,
        string? requestedBy = null)
    {
        PartyId = partyId;
        TenantId = tenantId;
        RequestedAt = requestedAt;
        RequestedBy = requestedBy!;
    }

    [JsonRequired]
    public required string PartyId { get; init; }

    [JsonRequired]
    public required string TenantId { get; init; }

    [JsonRequired]
    public required DateTimeOffset RequestedAt { get; init; }

    /// <summary>Gets the actor ID, which can be <see langword="null"/> when reading legacy data.</summary>
    public required string RequestedBy { get; init; }
}
