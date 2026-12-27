using System.Collections.Concurrent;

using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Security;

namespace Hexalith.Parties.IntegrationTests.Erasure;

/// <summary>
/// Recording wrapper around <see cref="LocalDevKeyStorageBackend"/> shared across simulated host restarts
/// to assert exact key deletion counts and post-erasure key non-existence.
/// </summary>
internal sealed class LiveKeyStorageBackend : IKeyStorageBackend
{
    private readonly LocalDevKeyStorageBackend _inner = new();
    private readonly ConcurrentDictionary<string, int> _deleteCounts = new(StringComparer.Ordinal);

    public int GetDeleteCallCount(string tenantId, string partyId)
        => _deleteCounts.GetValueOrDefault(Key(tenantId, partyId));

    public async Task<bool> KeyExistsAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => (await _inner.ListKeyVersionsAsync(tenantId, partyId, cancellationToken).ConfigureAwait(false)).Count > 0;

    public Task CreateSecretAsync(string keyPath, byte[] keyMaterial, CancellationToken cancellationToken = default)
        => _inner.CreateSecretAsync(keyPath, keyMaterial, cancellationToken);

    public Task<byte[]> ReadSecretAsync(string keyPath, CancellationToken cancellationToken = default)
        => _inner.ReadSecretAsync(keyPath, cancellationToken);

    public Task DeleteSecretAsync(string keyPath, CancellationToken cancellationToken = default)
        => _inner.DeleteSecretAsync(keyPath, cancellationToken);

    public Task DeleteAllVersionsAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
    {
        _ = _deleteCounts.AddOrUpdate(Key(tenantId, partyId), 1, static (_, count) => count + 1);
        return _inner.DeleteAllVersionsAsync(tenantId, partyId, cancellationToken);
    }

    public Task<IReadOnlyList<int>> ListKeyVersionsAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => _inner.ListKeyVersionsAsync(tenantId, partyId, cancellationToken);

    public Task<TenantKeyMetadata> GetOrCreateTenantKeyAsync(string tenantId, string operationId, CancellationToken cancellationToken = default)
        => _inner.GetOrCreateTenantKeyAsync(tenantId, operationId, cancellationToken);

    public Task<IReadOnlyList<TenantKeyMetadata>> ListTenantKeysAsync(string tenantId, CancellationToken cancellationToken = default)
        => _inner.ListTenantKeysAsync(tenantId, cancellationToken);

    public Task<IReadOnlyList<PartyKeyRecord>> ListPartyKeyRecordsAsync(string tenantId, CancellationToken cancellationToken = default)
        => _inner.ListPartyKeyRecordsAsync(tenantId, cancellationToken);

    public Task<PartyKeyWrappingMetadata?> GetPartyKeyWrappingMetadataAsync(
        string tenantId,
        string partyId,
        int keyVersion,
        CancellationToken cancellationToken = default)
        => _inner.GetPartyKeyWrappingMetadataAsync(tenantId, partyId, keyVersion, cancellationToken);

    public Task SetPartyKeyWrappingMetadataAsync(PartyKeyWrappingMetadata metadata, CancellationToken cancellationToken = default)
        => _inner.SetPartyKeyWrappingMetadataAsync(metadata, cancellationToken);

    private static string Key(string tenantId, string partyId) => $"{tenantId}::{partyId}";
}
