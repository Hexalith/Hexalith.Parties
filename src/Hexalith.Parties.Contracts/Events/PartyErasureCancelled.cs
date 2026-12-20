using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

using Hexalith.EventStore.Contracts.Events;

namespace Hexalith.Parties.Contracts.Events;

public sealed record PartyErasureCancelled : IEventPayload
{
    public PartyErasureCancelled()
    {
    }

    // Only the historical JSON reader permits an absent actor. Keep every other
    // required member explicit because SetsRequiredMembers disables inference.
    [JsonConstructor]
    [SetsRequiredMembers]
    private PartyErasureCancelled(
        string partyId,
        string tenantId,
        DateTimeOffset cancelledAt,
        string? cancelledBy = null)
    {
        PartyId = partyId;
        TenantId = tenantId;
        CancelledAt = cancelledAt;
        CancelledBy = cancelledBy!;
    }

    [JsonRequired]
    public required string PartyId { get; init; }

    [JsonRequired]
    public required string TenantId { get; init; }

    [JsonRequired]
    public required DateTimeOffset CancelledAt { get; init; }

    /// <summary>Gets the actor ID, which can be <see langword="null"/> when reading legacy data.</summary>
    public required string CancelledBy { get; init; }
}
