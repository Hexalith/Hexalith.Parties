using Hexalith.Parties.Contracts.Security;

namespace Hexalith.Parties.Projections.Erasure;

/// <summary>
/// PII-free operational work item tracking one non-terminal party erasure request.
/// </summary>
public sealed record PendingErasureWorkItem
{
    public required string TenantId { get; init; }

    public required string PartyId { get; init; }

    public required ErasureStatus Status { get; init; }

    public required DateTimeOffset RequestedAt { get; init; }

    public required long RequestedSequenceNumber { get; init; }

    public required long LastSequenceNumber { get; init; }

    public required DateTimeOffset LastTransitionAt { get; init; }

    public string? LeaseOwner { get; init; }

    public DateTimeOffset? LeaseExpiresAt { get; init; }

    /// <summary>Request sequence for which the gateway returned terminal Completed.</summary>
    public long? ConfirmedBeginSequence { get; init; }

    /// <summary>Lease-fenced evidence awaiting durable certificate publication.</summary>
    public ErasureCertificate? PendingCertificate { get; init; }

    public int AttemptCount { get; init; }

    public DateTimeOffset? NextAttemptAt { get; init; }
}
