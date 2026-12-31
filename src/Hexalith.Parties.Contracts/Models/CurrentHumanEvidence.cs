namespace Hexalith.Parties.Contracts.Models;

/// <summary>The stable actor and exclusive UTC interval of one qualified current grant.</summary>
/// <param name="AuthenticatedHumanActorId">Opaque stable actor reference.</param>
/// <param name="ActorRevision">Registry revision of that actor.</param>
/// <param name="HumanActorBindingVersion">Version of this Party grant.</param>
/// <param name="ValidFrom">Inclusive grant start.</param>
/// <param name="ValidUntil">Exclusive grant end.</param>
public sealed record CurrentHumanEvidence(
    string AuthenticatedHumanActorId,
    long ActorRevision,
    long HumanActorBindingVersion,
    DateTimeOffset ValidFrom,
    DateTimeOffset ValidUntil);
