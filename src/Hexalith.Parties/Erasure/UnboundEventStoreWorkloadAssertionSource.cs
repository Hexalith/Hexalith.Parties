using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.ServiceDefaults.Authentication;

namespace Hexalith.Parties.Erasure;

/// <summary>
/// Issues unbound EventStore workload assertions so <see cref="BoundWorkloadCommandProof"/> authorizes across tenants.
/// </summary>
internal sealed class UnboundEventStoreWorkloadAssertionSource(
    IWorkloadAssertionIssuer issuer,
    string audience = "eventstore") : IEventStoreGatewayWorkloadAssertionSource
{
    /// <inheritdoc />
    public ValueTask<string?> IssueAsync(string operation, string tenant, CancellationToken cancellationToken)
        => issuer.IssueAsync(new WorkloadAssertionRequest(audience, operation), cancellationToken);

    /// <inheritdoc />
    public ValueTask<string?> IssueAsync(string operation, string tenant, string domain, CancellationToken cancellationToken)
        => issuer.IssueAsync(new WorkloadAssertionRequest(audience, operation), cancellationToken);
}
