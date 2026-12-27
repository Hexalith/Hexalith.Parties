using Hexalith.Parties.Contracts.Security;

namespace Hexalith.Parties.Projections.Erasure;

/// <summary>
/// Sequence-guarded erasure lifecycle observation reconciled into the pending-erasure worklist.
/// </summary>
/// <param name="TenantId">The tenant identifier.</param>
/// <param name="PartyId">The party identifier.</param>
/// <param name="Status">The committed erasure lifecycle status.</param>
/// <param name="SequenceNumber">The highest committed aggregate sequence reflected in <paramref name="Status"/>.</param>
/// <param name="TransitionAt">The committed event timestamp for <paramref name="Status"/>.</param>
/// <param name="RequestedAt">The request timestamp when an <c>ErasePartyRequested</c> event was observed.</param>
/// <param name="RequestedSequenceNumber">The sequence number of the active <c>ErasePartyRequested</c> event, if known.</param>
public sealed record PendingErasureReconciliation(
    string TenantId,
    string PartyId,
    ErasureStatus Status,
    long SequenceNumber,
    DateTimeOffset TransitionAt,
    DateTimeOffset? RequestedAt,
    long? RequestedSequenceNumber);
