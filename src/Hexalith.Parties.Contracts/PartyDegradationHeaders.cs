namespace Hexalith.Parties.Contracts;

/// <summary>HTTP header names shared by degraded responses and their readers.</summary>
internal static class PartyDegradationHeaders
{
    /// <summary>Indicates that the service is degraded.</summary>
    internal const string ServiceDegraded = "X-Service-Degraded";

    /// <summary>Reports the age of stale data in seconds.</summary>
    internal const string StaleDataAge = "X-Stale-Data-Age";
}
