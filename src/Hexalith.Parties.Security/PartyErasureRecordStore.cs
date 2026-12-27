using Microsoft.Extensions.Options;

using Dapr.Client;

using Hexalith.Parties.Contracts.Security;

namespace Hexalith.Parties.Security;

public sealed class PartyErasureRecordStore(DaprClient daprClient, IOptions<PartiesSecurityStoreOptions>? options = null) : IPartyErasureRecordStore {
    /// <summary>Creates an erasure store with the compatible default component.</summary>
    /// <param name="daprClient">The Dapr client.</param>
    public PartyErasureRecordStore(DaprClient daprClient) : this(daprClient, null)
    {
    }

    private readonly string _storeName = (options?.Value ?? new PartiesSecurityStoreOptions()).StateStoreName;

    public Task SaveStatusAsync(PartyErasureStatusRecord status, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(status);
        return daprClient.SaveStateAsync(_storeName, BuildStatusKey(status.TenantId, status.PartyId), status, cancellationToken: cancellationToken);
    }

    public async Task<PartyErasureStatusRecord?> GetStatusAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => await daprClient.GetStateAsync<PartyErasureStatusRecord>(
            _storeName,
            BuildStatusKey(tenantId, partyId),
            cancellationToken: cancellationToken).ConfigureAwait(false);

    public Task SaveCertificateAsync(ErasureCertificate certificate, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(certificate);
        return SaveEvidenceAsync(BuildCertificateKey(certificate.TenantId, certificate.PartyId), certificate,
            current => current.TenantId == certificate.TenantId && current.PartyId == certificate.PartyId
                && current.VerificationStatus == ErasureVerificationStatus.Verified
                && current.KeyVersionsDestroyed is not null && current.KeyVersionsDestroyed.All(static v => v > 0),
            cancellationToken);
    }

    public async Task<ErasureCertificate?> GetCertificateAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => await daprClient.GetStateAsync<ErasureCertificate>(
            _storeName,
            BuildCertificateKey(tenantId, partyId),
            cancellationToken: cancellationToken).ConfigureAwait(false);

    public async Task SaveVerificationReportAsync(ErasureVerificationReport report, CancellationToken cancellationToken = default) {
        ArgumentNullException.ThrowIfNull(report);
        bool complete = ErasureVerificationService.HasCompleteEvidence(report);
        ErasureCertificate? certificate = await GetCertificateAsync(report.TenantId, report.PartyId, cancellationToken)
            .ConfigureAwait(false);
        await SaveEvidenceAsync(BuildReportKey(report.TenantId, report.PartyId), report,
            current => current.TenantId == report.TenantId && current.PartyId == report.PartyId
                && (ErasureVerificationService.HasCompleteEvidence(current)
                    ? certificate is null || current.Timestamp >= certificate.Timestamp || report.Timestamp < certificate.Timestamp
                    : !complete && current.Timestamp > report.Timestamp),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<ErasureVerificationReport?> GetVerificationReportAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => await daprClient.GetStateAsync<ErasureVerificationReport>(
            _storeName,
            BuildReportKey(tenantId, partyId),
            cancellationToken: cancellationToken).ConfigureAwait(false);

    // Manual retries and workers share these security records. Never replace a winner
    // using an ETag observed before a concurrent write.
    private async Task SaveEvidenceAsync<T>(string key, T value, Func<T, bool> retain, CancellationToken token)
        where T : class
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            (T? current, string etag) = await daprClient
                .GetStateAndETagAsync<T>(_storeName, key, cancellationToken: token).ConfigureAwait(false);
            if ((current is not null && retain(current))
                || await daprClient.TrySaveStateAsync(_storeName, key, value, etag ?? string.Empty,
                    new StateOptions { Concurrency = ConcurrencyMode.FirstWrite }, cancellationToken: token).ConfigureAwait(false))
            {
                return;
            }
        }

        throw new InvalidOperationException("Erasure evidence update conflicted.");
    }

    private static string BuildCertificateKey(string tenantId, string partyId) => $"{tenantId}:erasure:{partyId}";

    private static string BuildReportKey(string tenantId, string partyId) => $"{tenantId}:erasure-report:{partyId}";

    private static string BuildStatusKey(string tenantId, string partyId) => $"{tenantId}:erasure-status:{partyId}";
}
