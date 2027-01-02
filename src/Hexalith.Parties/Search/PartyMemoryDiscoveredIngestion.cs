namespace Hexalith.Parties.Search;

/// <summary>Represents one discovered producer observation queued for atomic retention under the cleanup fence.</summary>
internal readonly record struct PartyMemoryDiscoveredIngestion(
    string CaseId,
    string SourceUri,
    string? WorkflowId,
    string? CanonicalId,
    string? RetryIdentityHash,
    bool TerminalVerified,
    string? ProducerAuthority = null,
    bool RequireTerminalEvidence = false,
    (string? ProtocolVersion, long? SourceRevision, string? IdentityDigest) Admission = default,
    bool UnitPresent = false);
