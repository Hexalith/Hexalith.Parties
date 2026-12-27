namespace Hexalith.Parties.Contracts.Commands;

public sealed record BeginPartyErasure
{
    public required string PartyId { get; init; }

    public required string TenantId { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required DateTimeOffset ExpectedRequestedAt { get; init; }

    public required DateTimeOffset GracePeriodEndsAt { get; init; }
}
