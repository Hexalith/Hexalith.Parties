using Hexalith.Parties.Contracts.Security;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Tests.Security;

internal sealed class OptionsReadingDurableKeyStorageBackend : IKeyStorageBackend
{
    public OptionsReadingDurableKeyStorageBackend(
        IOptions<CryptoShreddingOptions> options,
        IOptionsMonitor<CryptoShreddingOptions> optionsMonitor)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(optionsMonitor);

        ObservedOptionsIsEnabled = options.Value.IsEnabled;
        ObservedMonitorIsEnabled = optionsMonitor.CurrentValue.IsEnabled;
    }

    public bool ObservedOptionsIsEnabled { get; }

    public bool ObservedMonitorIsEnabled { get; }

    public Task CreateSecretAsync(string keyPath, byte[] keyMaterial, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<byte[]> ReadSecretAsync(string keyPath, CancellationToken cancellationToken = default)
        => Task.FromResult(Array.Empty<byte>());

    public Task DeleteSecretAsync(string keyPath, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task DeleteAllVersionsAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<IReadOnlyList<int>> ListKeyVersionsAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<int>>([]);

    public Task<TenantKeyMetadata> GetOrCreateTenantKeyAsync(string tenantId, string operationId, CancellationToken cancellationToken = default)
        => Task.FromResult(new TenantKeyMetadata
        {
            TenantId = tenantId,
            KeyId = $"{tenantId}/tenant-keys/v1",
            Version = 1,
            ProviderName = "options-reading-durable",
            CreatedAt = DateTimeOffset.UtcNow,
            OperationId = operationId,
        });

    public Task<IReadOnlyList<TenantKeyMetadata>> ListTenantKeysAsync(string tenantId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<TenantKeyMetadata>>([]);

    public Task<IReadOnlyList<PartyKeyRecord>> ListPartyKeyRecordsAsync(string tenantId, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PartyKeyRecord>>([]);

    public Task<PartyKeyWrappingMetadata?> GetPartyKeyWrappingMetadataAsync(
        string tenantId,
        string partyId,
        int keyVersion,
        CancellationToken cancellationToken = default)
        => Task.FromResult<PartyKeyWrappingMetadata?>(null);

    public Task SetPartyKeyWrappingMetadataAsync(PartyKeyWrappingMetadata metadata, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
