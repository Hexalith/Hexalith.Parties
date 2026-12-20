using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

using Hexalith.EventStore.Contracts.Events;

namespace Hexalith.Parties.Contracts.Events;

public sealed record ConsentRevoked : IEventPayload
{
    public ConsentRevoked()
    {
    }

    // Only the historical JSON reader permits an absent actor. Keep every other
    // required member explicit because SetsRequiredMembers disables inference.
    [JsonConstructor]
    [SetsRequiredMembers]
    private ConsentRevoked(
        string partyId,
        string tenantId,
        string consentId,
        DateTimeOffset revokedAt,
        string? revokedBy = null)
    {
        PartyId = partyId;
        TenantId = tenantId;
        ConsentId = consentId;
        RevokedAt = revokedAt;
        RevokedBy = revokedBy!;
    }

    [JsonRequired]
    public required string PartyId { get; init; }

    [JsonRequired]
    public required string TenantId { get; init; }

    [JsonRequired]
    public required string ConsentId { get; init; }

    [JsonRequired]
    public required DateTimeOffset RevokedAt { get; init; }

    /// <summary>Gets the actor ID, which can be <see langword="null"/> when reading legacy data.</summary>
    public required string RevokedBy { get; init; }

    public string? Reason { get; init; }

    public string Source { get; init; } = "unspecified";
}
