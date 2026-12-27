using System.Collections.Concurrent;

using Hexalith.Parties.Contracts.Security;

namespace Hexalith.Parties.IntegrationTests.Erasure;

/// <summary>
/// Thread-safe persistent in-memory <see cref="IPartyErasureRecordStore"/> shared across simulated host restarts.
/// </summary>
internal sealed class LiveErasureRecordStore : IPartyErasureRecordStore
{
    private readonly ConcurrentDictionary<string, PartyErasureStatusRecord> _statuses = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, ErasureCertificate> _certificates = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, ErasureVerificationReport> _reports = new(StringComparer.Ordinal);

    public int SaveStatusCallCount => _statuses.Count;

    public Task SaveStatusAsync(PartyErasureStatusRecord status, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(status);
        _statuses[Key(status.TenantId, status.PartyId)] = status;
        return Task.CompletedTask;
    }

    public Task<PartyErasureStatusRecord?> GetStatusAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => Task.FromResult(_statuses.GetValueOrDefault(Key(tenantId, partyId)));

    public Task SaveCertificateAsync(ErasureCertificate certificate, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        _certificates[Key(certificate.TenantId, certificate.PartyId)] = certificate;
        return Task.CompletedTask;
    }

    public Task<ErasureCertificate?> GetCertificateAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => Task.FromResult(_certificates.GetValueOrDefault(Key(tenantId, partyId)));

    public Task SaveVerificationReportAsync(ErasureVerificationReport report, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);
        _reports[Key(report.TenantId, report.PartyId)] = report;
        return Task.CompletedTask;
    }

    public Task<ErasureVerificationReport?> GetVerificationReportAsync(string tenantId, string partyId, CancellationToken cancellationToken = default)
        => Task.FromResult(_reports.GetValueOrDefault(Key(tenantId, partyId)));

    private static string Key(string tenantId, string partyId) => $"{tenantId}::{partyId}";
}
