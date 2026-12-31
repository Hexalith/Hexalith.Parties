namespace Hexalith.Parties.Contracts.Queries;

/// <summary>The sole permitted selector within the authenticated tenant scope.</summary>
/// <param name="PartyId">Scoped Party reference.</param>
public sealed record ResolvePredefinedApprover(
    string PartyId);
