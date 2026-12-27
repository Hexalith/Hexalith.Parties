namespace Hexalith.Parties.Erasure;

/// <summary>
/// Terminal classification of an outbound erasure lifecycle command submission.
/// </summary>
public enum PartyErasureCommandOutcome
{
    /// <summary>The command reached terminal EventStore <c>Completed</c> status.</summary>
    Completed,

    /// <summary>The command reached a canonical domain-rejected terminal status.</summary>
    Rejected,

    /// <summary>Submission or status observation failed transiently or credentials were unavailable.</summary>
    TransientFailure,
}
