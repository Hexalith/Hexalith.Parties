namespace Hexalith.Parties.Erasure;

/// <summary>
/// Narrow outbound command submission port for automated party erasure lifecycle stages.
/// </summary>
public interface IPartyErasureCommandSubmitter
{
    /// <summary>Gets whether outbound bound-workload credentials are currently configured.</summary>
    bool AreCredentialsConfigured { get; }

    /// <summary>
    /// Submits one erasure lifecycle command with a fresh ULID <c>MessageId</c> and awaits terminal status.
    /// </summary>
    Task<PartyErasureCommandSubmissionResult> SubmitAndAwaitAsync(
        string tenantId,
        string partyId,
        string commandType,
        object payload,
        string principalId,
        CancellationToken cancellationToken = default);
}
