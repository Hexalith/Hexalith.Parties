namespace Hexalith.Parties.IntegrationTests.Gateway;

/// <summary>Captures one observed HTTP exchange between the standalone Parties UI and the real EventStore gateway.</summary>
internal sealed record GatewayTrafficRecord(
    DateTimeOffset TimestampUtc,
    string Method,
    string Path,
    bool HasBearerToken,
    string? TokenSha256,
    string? Algorithm,
    string? Issuer,
    string? Subject,
    string? PartyIdClaim,
    string? TenantClaim,
    long? ExpiresUnix,
    string? RequestTenant,
    string? RequestDomain,
    string? RequestAggregateId,
    string? RequestOperation,
    int StatusCode,
    string? ResponseServiceDegraded,
    string? ResponseStaleDataAge);
