namespace Hexalith.Parties.Projections.Erasure;

/// <summary>
/// Global active-tenants pointer identifying tenants with non-terminal pending erasures.
/// </summary>
public sealed record PendingErasureTenantIndex
{
    /// <summary>Gets the canonical tenant identifiers holding at least one pending erasure.</summary>
    public IReadOnlyList<string> Tenants { get; init; } = [];
}
