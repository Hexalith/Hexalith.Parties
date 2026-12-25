using System.Globalization;

using Hexalith.Parties.Contracts;

namespace Hexalith.Parties.Client;

/// <summary>Transport freshness of a single query response, independent of its projection status.</summary>
/// <param name="ServiceDegraded">Whether the response explicitly reports degradation.</param>
/// <param name="StaleDataAgeSeconds">The reported age in seconds when available.</param>
internal readonly record struct QueryDegradation(bool ServiceDegraded, long? StaleDataAgeSeconds)
{
    internal const string ServiceDegradedHeader = PartyDegradationHeaders.ServiceDegraded;
    internal const string StaleDataAgeHeader = PartyDegradationHeaders.StaleDataAge;

    /// <summary>Reads the degradation signal and its optional age from this response only.</summary>
    internal static QueryDegradation From(HttpResponseMessage response)
    {
        bool degraded =
            response.Headers.TryGetValues(ServiceDegradedHeader, out IEnumerable<string>? degradedValues)
            && degradedValues.Any(value => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase));

        long? staleDataAgeSeconds = null;
        if (degraded
            && response.Headers.TryGetValues(StaleDataAgeHeader, out IEnumerable<string>? ageValues)
            && long.TryParse(ageValues.FirstOrDefault(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long age)
            && age >= 0)
        {
            staleDataAgeSeconds = age;
        }

        return new(degraded, staleDataAgeSeconds);
    }
}
