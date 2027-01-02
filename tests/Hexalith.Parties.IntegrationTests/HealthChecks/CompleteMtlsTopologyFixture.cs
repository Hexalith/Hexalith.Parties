namespace Hexalith.Parties.IntegrationTests.HealthChecks;

/// <summary>Lazily shares one complete mTLS Aspire topology across read-compatible E2E test classes in the non-parallel collection.</summary>
public sealed class CompleteMtlsTopologyFixture : IAsyncLifetime
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private PartiesAspireTopologyFixture? _topology;

    /// <inheritdoc />
    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    /// <summary>Returns the shared complete mTLS topology, starting it on first request.</summary>
    internal async Task<PartiesAspireTopologyFixture> GetOrStartAsync(CancellationToken cancellationToken)
    {
        if (_topology is not null)
        {
            return _topology;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_topology is not null)
            {
                return _topology;
            }

            var candidate = new PartiesAspireTopologyFixture(
                completeMtlsProfile: true,
                isolatedIdentities: string.Equals(
                    Environment.GetEnvironmentVariable("PARTIES_MTLS_ISOLATED_IDENTITIES"),
                    "true",
                    StringComparison.OrdinalIgnoreCase));
            try
            {
                await candidate.InitializeAsync(cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                await candidate.DisposeAsync().ConfigureAwait(false);
                throw;
            }

            _topology = candidate;
            return _topology;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_topology is { } topology)
        {
            _topology = null;
            await topology.DisposeAsync().ConfigureAwait(false);
        }

        _gate.Dispose();
    }
}
