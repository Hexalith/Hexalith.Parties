using Hexalith.EventStore.Contracts.Commands;
using Hexalith.Parties.Testing;

namespace Hexalith.Parties.Server.Tests.Aggregates;

/// <summary>Provides authenticated metadata for direct aggregate calls.</summary>
internal static class GdprTestEnvelope
{
    internal const string Subject = "gateway-subject";

    internal static CommandEnvelope For(string commandName, string user = Subject)
        => new("01HX00000000000000000000M1", PartyTestData.DefaultTenantId, "party", PartyTestData.DefaultPartyId,
            commandName, [], "01HX00000000000000000000C1", null, $"  {user}  ", null);
}
