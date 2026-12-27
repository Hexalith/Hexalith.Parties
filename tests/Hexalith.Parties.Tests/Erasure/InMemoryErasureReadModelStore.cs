using System.Globalization;
using System.Text.Json;

using Hexalith.EventStore.Client.Projections;
using Hexalith.Parties.Contracts;

namespace Hexalith.Parties.Tests.Erasure;

/// <summary>
/// Thread-safe in-memory <see cref="IReadModelStore"/> and <see cref="IReadModelBatchStore"/> for erasure tests.
/// </summary>
internal sealed class InMemoryErasureReadModelStore : IReadModelStore, IReadModelBatchStore, IReadModelRecoveryScopeStore
{
    public Task<ReadModelBatchStagingResult> PrepareRecoveryManifestAsync(ReadModelBatch batch, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Simple in-memory test store does not stage private recovery manifests.");

    public Task<ReadModelBatch?> ReadPreparedRecoveryBatchAsync(ReadModelBatchScope scope, CancellationToken cancellationToken = default)
        => Task.FromResult<ReadModelBatch?>(null);

    public Task<ReadModelBatchStagingResult> ReadRecoveryDecisionAsync(ReadModelBatchScope scope, string fingerprint, CancellationToken cancellationToken = default)
        => throw new NotSupportedException("Simple in-memory test store does not stage private recovery manifests.");

    public Task<ReadModelPendingBatchRecoveryResult> SettleRecoveryScopeAsync(ReadModelBatchScope scope, CancellationToken cancellationToken = default)
        => Task.FromResult(new ReadModelPendingBatchRecoveryResult(true));

    public Task<ReadModelPendingBatchRecoveryResult> RetireRecoveryScopeAsync(ReadModelBatchScope scope, CancellationToken cancellationToken = default)
        => Task.FromResult(new ReadModelPendingBatchRecoveryResult(true));

    public Task ReleaseRecoveryScopeAsync(ReadModelBatchScope scope, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public string? UnavailableKey { get; set; }
    private readonly Lock _lock = new();
    private readonly Dictionary<string, (byte[] Bytes, string ETag)> _entries = new(StringComparer.Ordinal);
    private long _version;

    public Task<ReadModelEntry<TValue>> GetAsync<TValue>(
        string storeName,
        string key,
        CancellationToken cancellationToken = default)
        where TValue : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (key == UnavailableKey)
        {
            throw new IOException("Synthetic read outage.");
        }

        lock (_lock)
        {
            if (!_entries.TryGetValue(Combine(storeName, key), out (byte[] Bytes, string ETag) entry))
            {
                return Task.FromResult(new ReadModelEntry<TValue>(null, null));
            }

            TValue? value = JsonSerializer.Deserialize<TValue>(entry.Bytes, PartiesJsonOptions.Default);
            return Task.FromResult(new ReadModelEntry<TValue>(value, entry.ETag));
        }
    }

    public Task SaveAsync<TValue>(
        string storeName,
        string key,
        TValue value,
        CancellationToken cancellationToken = default)
        where TValue : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value, PartiesJsonOptions.Default);
        lock (_lock)
        {
            _entries[Combine(storeName, key)] = (bytes, NextEtagLocked());
        }

        return Task.CompletedTask;
    }

    public Action<object?>? AfterConditionalWrite { get; set; }

    public Task<bool> TrySaveAsync<TValue>(
        string storeName,
        string key,
        TValue value,
        string expectedETag,
        CancellationToken cancellationToken = default)
        where TValue : class
    {
        cancellationToken.ThrowIfCancellationRequested();
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value, PartiesJsonOptions.Default);
        lock (_lock)
        {
            string fullKey = Combine(storeName, key);
            string currentEtag = _entries.TryGetValue(fullKey, out (byte[] Bytes, string ETag) existing)
                ? existing.ETag
                : string.Empty;
            if (!string.Equals(expectedETag ?? string.Empty, currentEtag, StringComparison.Ordinal))
            {
                return Task.FromResult(false);
            }

            _entries[fullKey] = (bytes, NextEtagLocked());
        }

        AfterConditionalWrite?.Invoke(value);
        return Task.FromResult(true);
    }

    public Task DeleteAsync(
        string storeName,
        string key,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            _ = _entries.Remove(Combine(storeName, key));
        }

        return Task.CompletedTask;
    }

    public Task<bool> TryDeleteAsync(
        string storeName,
        string key,
        string expectedETag,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            string fullKey = Combine(storeName, key);
            if (!_entries.TryGetValue(fullKey, out (byte[] Bytes, string ETag) existing))
            {
                return Task.FromResult(string.IsNullOrEmpty(expectedETag));
            }

            if (!string.Equals(expectedETag, existing.ETag, StringComparison.Ordinal))
            {
                return Task.FromResult(false);
            }

            _ = _entries.Remove(fullKey);
            return Task.FromResult(true);
        }
    }

    public Task<ReadModelBatchResult> ExecuteAsync(
        ReadModelBatch batch,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(batch);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_lock)
        {
            foreach (ReadModelBatchOperation operation in batch.Operations)
            {
                string fullKey = Combine(batch.Scope.StoreName, operation.Key);
                bool exists = _entries.TryGetValue(fullKey, out (byte[] Bytes, string ETag) existing);
                if (operation.Concurrency.Mode == ReadModelBatchConcurrencyMode.ExpectedETag)
                {
                    bool matches = string.IsNullOrEmpty(operation.Concurrency.ExpectedETag)
                        ? !exists
                        : exists && string.Equals(existing.ETag, operation.Concurrency.ExpectedETag, StringComparison.Ordinal);
                    if (!matches)
                    {
                        return Task.FromResult(new ReadModelBatchResult(
                            ReadModelBatchStatus.Conflict,
                            batch.Scope.BatchId,
                            ReadModelBatchConflictKind.Optimistic,
                            "etag-mismatch"));
                    }
                }
            }

            foreach (ReadModelBatchOperation operation in batch.Operations)
            {
                string fullKey = Combine(batch.Scope.StoreName, operation.Key);
                if (operation.Kind == ReadModelBatchOperationKind.Delete)
                {
                    _ = _entries.Remove(fullKey);
                }
                else
                {
                    _entries[fullKey] = (operation.CanonicalValue.ToArray(), NextEtagLocked());
                }
            }

            return Task.FromResult(ReadModelBatchResult.Completed(batch.Scope.BatchId));
        }
    }

    private string NextEtagLocked() => (++_version).ToString(CultureInfo.InvariantCulture);

    private static string Combine(string storeName, string key) => $"{storeName}::{key}";
}
