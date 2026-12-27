namespace Hexalith.Parties.Projections.Erasure;

/// <summary>
/// Per-tenant dictionary of non-terminal pending erasure work items keyed by party identifier.
/// </summary>
public sealed record PendingErasureTenantWorklist
{
    /// <summary>Retain the cancellation or terminal sequence even after removing a party.</summary>
    public Dictionary<string, long> RemovedThrough { get; init; } = new(StringComparer.Ordinal);

    /// <summary>Gets the pending erasure work items indexed by party identifier.</summary>
    public Dictionary<string, PendingErasureWorkItem> Items { get; init; } = new(StringComparer.Ordinal);
}
