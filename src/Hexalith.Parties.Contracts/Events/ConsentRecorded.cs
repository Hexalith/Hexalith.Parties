using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

using Hexalith.EventStore.Contracts.Events;
using Hexalith.Parties.Contracts.Security;

namespace Hexalith.Parties.Contracts.Events;

public sealed record ConsentRecorded : IEventPayload
{
    public ConsentRecorded()
    {
    }

    // Only the historical JSON reader permits an absent actor. Keep every other
    // required member explicit because SetsRequiredMembers disables inference.
    [JsonConstructor]
    [SetsRequiredMembers]
    private ConsentRecorded(
        string partyId,
        string tenantId,
        string consentId,
        string channelId,
        string purpose,
        LawfulBasis lawfulBasis,
        DateTimeOffset grantedAt,
        string? grantedBy = null)
    {
        PartyId = partyId;
        TenantId = tenantId;
        ConsentId = consentId;
        ChannelId = channelId;
        Purpose = purpose;
        LawfulBasis = lawfulBasis;
        GrantedAt = grantedAt;
        GrantedBy = grantedBy!;
    }

    [JsonRequired]
    public required string PartyId { get; init; }

    [JsonRequired]
    public required string TenantId { get; init; }

    [JsonRequired]
    public required string ConsentId { get; init; }

    [JsonRequired]
    public required string ChannelId { get; init; }

    [JsonRequired]
    public required string Purpose { get; init; }

    [JsonRequired]
    public required LawfulBasis LawfulBasis { get; init; }

    [JsonRequired]
    public required DateTimeOffset GrantedAt { get; init; }

    /// <summary>Gets the actor ID, which can be <see langword="null"/> when reading legacy data.</summary>
    public required string GrantedBy { get; init; }

    public string Source { get; init; } = "unspecified";
}
