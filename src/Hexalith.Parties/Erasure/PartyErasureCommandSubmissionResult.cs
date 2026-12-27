namespace Hexalith.Parties.Erasure;

/// <summary>
/// Result of submitting an automated erasure lifecycle command and awaiting its terminal status.
/// </summary>
/// <param name="Outcome">The classified outcome.</param>
/// <param name="RejectionEventType">The domain rejection event type when <paramref name="Outcome"/> is <see cref="PartyErasureCommandOutcome.Rejected"/>.</param>
/// <param name="CredentialsUnavailable">Whether outbound workload credentials or signing key material were unavailable.</param>
public sealed record PartyErasureCommandSubmissionResult(
    PartyErasureCommandOutcome Outcome,
    string? RejectionEventType = null,
    bool CredentialsUnavailable = false);
