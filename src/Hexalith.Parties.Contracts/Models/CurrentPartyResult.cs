using Hexalith.Parties.Contracts.ValueObjects;

namespace Hexalith.Parties.Contracts.Models;

/// <summary>A refusal never carries an observation.</summary>
/// <param name="Outcome">Bounded resolution decision.</param>
/// <param name="Evidence">Linkable evidence on success only.</param>
public sealed record CurrentPartyResult(
    PartyIdentityOutcome Outcome,
    CurrentPartyObservation? Evidence = null);
