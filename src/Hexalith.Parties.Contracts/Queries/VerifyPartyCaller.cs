namespace Hexalith.Parties.Contracts.Queries;

/// <summary>An exact caller expectation checked against the independently authenticated subject.</summary>
/// <param name="PartyId">Scoped Party reference.</param>
/// <param name="AuthenticatedHumanActorId">Opaque stable actor reference.</param>
/// <param name="HumanActorBindingVersion">Version of this Party grant.</param>
public sealed record VerifyPartyCaller(
    string PartyId,
    string AuthenticatedHumanActorId,
    long HumanActorBindingVersion);
