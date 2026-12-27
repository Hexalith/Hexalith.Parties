using Hexalith.Parties.Projections.Models;

namespace Hexalith.Parties.Projections.Erasure;

/// <summary>
/// Canonical two-tier state keys for the pending-erasure operational worklist.
/// </summary>
public static class PendingErasureWorklistAddresses
{
    /// <summary>The global active-tenants pointer key.</summary>
    public const string TenantsIndexKey = "parties:erasure-worklist:v1:tenants";

    private const string TenantWorklistPrefix = "parties:erasure-worklist:v1:tenant:";

    /// <summary>Builds the per-tenant pending-erasure worklist key.</summary>
    /// <param name="tenantId">The canonical tenant identifier.</param>
    /// <returns>The per-tenant worklist state key.</returns>
    public static string TenantWorklist(string tenantId)
    {
        PartySdkReadModelAddresses.ValidateSegment(tenantId, nameof(tenantId));
        return TenantWorklistPrefix + tenantId;
    }
}
