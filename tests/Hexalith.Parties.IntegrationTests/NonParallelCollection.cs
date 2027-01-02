using Hexalith.Parties.IntegrationTests.HealthChecks;

namespace Hexalith.Parties.IntegrationTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class NonParallelCollection : ICollectionFixture<CompleteMtlsTopologyFixture>
{
    public const string Name = "Non-parallel";
}
