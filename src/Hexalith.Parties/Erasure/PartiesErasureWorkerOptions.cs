namespace Hexalith.Parties.Erasure;

/// <summary>
/// Configuration options for the co-located GDPR erasure reconciler and overdue monitor.
/// </summary>
public sealed class PartiesErasureWorkerOptions
{
    /// <summary>The configuration section path.</summary>
    public const string SectionName = "Parties:Erasure";

    /// <summary>The opaque non-PII workload principal identifier for automated erasure commands.</summary>
    public const string DefaultPrincipalId = "parties-erasure-worker";

    /// <summary>Gets or sets whether the background erasure reconciler is enabled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Gets or sets the waiting period after <c>ErasePartyRequested.RequestedAt</c> before shredding begins.</summary>
    public TimeSpan GracePeriod { get; set; } = TimeSpan.Zero;

    /// <summary>Gets or sets the threshold past <see cref="GracePeriod"/> after which a pending erasure is overdue.</summary>
    public TimeSpan OverduePendingThreshold { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>Gets or sets the polling interval between worklist sweeps.</summary>
    public TimeSpan PollInterval { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>Gets or sets the bounded worklist lease duration for in-flight erasure execution.</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>Gets or sets the maximum exponential backoff delay after transient failures.</summary>
    public TimeSpan MaxBackoff { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Gets or sets the polling interval when awaiting EventStore command terminal status.</summary>
    public TimeSpan CommandStatusPollInterval { get; set; } = TimeSpan.FromMilliseconds(100);

    /// <summary>Gets or sets the timeout for awaiting a single submitted command to reach terminal status.</summary>
    public TimeSpan CommandStatusTimeout { get; set; } = TimeSpan.FromSeconds(30);
}
