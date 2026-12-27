using System.Security.Cryptography;
using System.Threading;

using Hexalith.Parties.Contracts.Security;

namespace Hexalith.Parties.Security;

public sealed class CachedPartyKeyManagementService(IPartyKeyManagementService inner) : IPartyKeyManagementService, ITenantKeyRotationCacheInvalidator
{
    private static readonly TimeSpan MinTtl = TimeSpan.FromMinutes(4);
    private static readonly TimeSpan TtlJitter = TimeSpan.FromMinutes(2);

    private readonly Lock _gate = new();
    private readonly Dictionary<string, CacheEntry> _cache = new(StringComparer.Ordinal);
    private readonly HashSet<PendingRead> _reads = [];

    static CachedPartyKeyManagementService()
    {
        PartyKeyManagementService.s_meter.CreateObservableGauge(
            "parties.keys.cache_hit_ratio",
            observeValue: () =>
            {
                long hits = Interlocked.Read(ref s_sharedHits);
                long misses = Interlocked.Read(ref s_sharedMisses);
                long total = hits + misses;
                return total == 0 ? 0.0 : (double)hits / total;
            },
            description: "Cache hit ratio for key lookups");
    }

    private static long s_sharedHits;
    private static long s_sharedMisses;

    public Task<PartyKeyInfo> CreateKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => inner.CreateKeyAsync(tenantId, partyId, cancellationToken);

    public Task<byte[]> GetKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => ReadAsync(BuildCacheKey(tenantId, partyId), () => inner.GetKeyAsync(tenantId, partyId, cancellationToken));

    public Task<byte[]> GetKeyVersionAsync(string tenantId, string partyId, int version, CancellationToken cancellationToken = default)
        => ReadAsync(BuildVersionedCacheKey(tenantId, partyId, version),
            () => inner.GetKeyVersionAsync(tenantId, partyId, version, cancellationToken));

    private async Task<byte[]> ReadAsync(string cacheKey, Func<Task<byte[]>> load)
    {
        PendingRead pending;
        lock (_gate)
        {
            if (_cache.TryGetValue(cacheKey, out CacheEntry? entry) && !entry.IsExpired)
            {
                Interlocked.Increment(ref s_sharedHits);
                return (byte[])entry.KeyMaterial.Clone();
            }

            Interlocked.Increment(ref s_sharedMisses);
            pending = new PendingRead(cacheKey);
            _ = _reads.Add(pending);
        }

        try
        {
            byte[] key = await load().ConfigureAwait(false);
            lock (_gate)
            {
                if (!_reads.Contains(pending))
                {
                    CryptographicOperations.ZeroMemory(key);
                    throw new InvalidOperationException("Key invalidated during retrieval.");
                }

                EvictIfPresent(cacheKey);
                _cache[cacheKey] = new CacheEntry((byte[])key.Clone(), DateTimeOffset.UtcNow + JitteredTtl());
                return key;
            }
        }
        finally
        {
            lock (_gate)
            {
                _ = _reads.Remove(pending);
            }
        }
    }

    public async Task<PartyKeyInfo> RotateKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
    {
        PartyKeyInfo result = await inner.RotateKeyAsync(tenantId, partyId, cancellationToken).ConfigureAwait(false);
        EvictAllForParty(tenantId, partyId);
        return result;
    }

    public async Task<ErasureCertificate> DeleteKeyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
    {
        try
        {
            return await inner.DeleteKeyAsync(tenantId, partyId, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            // The provider may have deleted the key before verification failed.
            EvictAllForParty(tenantId, partyId);
        }
    }

    public ValueTask InvalidatePartyAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
    {
        EvictAllForParty(tenantId, partyId);
        return ValueTask.CompletedTask;
    }

    private void EvictAllForParty(string tenantId, string partyId)
    {
        string prefix = BuildCacheKey(tenantId, partyId);
        bool Matches(string key) => key == prefix || key.StartsWith(prefix + ":v", StringComparison.Ordinal);
        lock (_gate)
        {
            _ = _reads.RemoveWhere(read => Matches(read.Key));
            foreach (string key in _cache.Keys.Where(Matches).ToArray())
            {
                EvictIfPresent(key);
            }
        }
    }

    private sealed class PendingRead(string key)
    {
        public string Key { get; } = key;
    }

    private void EvictIfPresent(string cacheKey)
    {
        if (_cache.Remove(cacheKey, out CacheEntry? removed))
        {
            CryptographicOperations.ZeroMemory(removed.KeyMaterial);
        }
    }

    private static string BuildCacheKey(string tenantId, string partyId) => $"{tenantId}:{partyId}";

    private static string BuildVersionedCacheKey(string tenantId, string partyId, int version) => $"{tenantId}:{partyId}:v{version}";

    private static TimeSpan JitteredTtl() => MinTtl + (TtlJitter * Random.Shared.NextDouble());

    private sealed record CacheEntry(byte[] KeyMaterial, DateTimeOffset ExpiresAt)
    {
        public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAt;
    }
}
