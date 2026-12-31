using Hexalith.Parties.Contracts.ValueObjects;

namespace Hexalith.Parties.Contracts.Models;

/// <summary>A request-bound v1 observation without profile or retained attribution data.</summary>
/// <param name="ContractVersion">Observation schema version.</param>
/// <param name="TenantId">Exact tenant scope.</param>
/// <param name="PartyId">Scoped Party reference.</param>
/// <param name="Classification">Kind of the identified Party.</param>
/// <param name="IsActive">Party activation state.</param>
/// <param name="IsRestricted">Party processing restriction.</param>
/// <param name="IsErasingOrErased">Party erasure state.</param>
/// <param name="SourcePosition">Authoritative Party stream head.</param>
/// <param name="ObservationId">Request-specific observation reference.</param>
/// <param name="ObservedAt">UTC source observation instant.</param>
/// <param name="HumanBinding">Qualified grant for a Human only.</param>
public sealed record CurrentPartyObservation(
    int ContractVersion,
    string TenantId,
    string PartyId,
    PartyIdentityClassification Classification,
    bool IsActive,
    bool IsRestricted,
    bool IsErasingOrErased,
    long SourcePosition,
    string ObservationId,
    DateTimeOffset ObservedAt,
    CurrentHumanEvidence? HumanBinding = null);
