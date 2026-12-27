using Hexalith.Parties.Contracts.Security;

using Microsoft.Extensions.Logging;

namespace Hexalith.Parties.Security;

public sealed partial class PartyErasureOrchestrator(
    IPartyKeyManagementService keyManagementService,
    IErasureVerificationService verificationService,
    ILogger<PartyErasureOrchestrator> logger)
{
    private const int DefaultMaxRetries = 5;

    public int MaxRetries { get; set; } = DefaultMaxRetries;

    public async Task<ErasureCertificate?> ExecuteKeyDestructionAsync(
        string tenantId,
        string partyId,
        CancellationToken cancellationToken = default)
    {
        int attempt = 0;
        while (attempt < MaxRetries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            attempt++;
            try
            {
                ErasureCertificate certificate = await keyManagementService
                    .DeleteKeyAsync(tenantId, partyId, cancellationToken)
                    .ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();
                LogKeyDestructionSucceeded(certificate.KeyVersionsDestroyed.Count);
                return certificate;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (attempt < MaxRetries)
            {
                LogKeyDestructionRetry(attempt, MaxRetries, ex.GetType().Name);
            }
            catch (Exception ex)
            {
                LogKeyDestructionExhausted(MaxRetries, ex.GetType().Name);
                return null;
            }
        }

        return null;
    }

    public async Task<ErasureVerificationReport> ExecuteVerificationAsync(
        string tenantId,
        string partyId,
        ErasureCertificate erasureCertificate,
        CancellationToken cancellationToken = default)
    {
        LogVerificationStarted();
        ErasureVerificationReport report = await verificationService
            .VerifyErasureAsync(tenantId, partyId, erasureCertificate, cancellationToken)
            .ConfigureAwait(false);
        LogVerificationCompleted(report.OverallStatus.ToString());
        return report;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Key destruction succeeded: {VersionsDestroyed} versions destroyed.")]
    private partial void LogKeyDestructionSucceeded(int versionsDestroyed);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Key destruction attempt {Attempt}/{MaxRetries} failed with {FailureType}.")]
    private partial void LogKeyDestructionRetry(int attempt, int maxRetries, string failureType);

    [LoggerMessage(Level = LogLevel.Error, Message = "Key destruction exhausted all {MaxRetries} retries with {FailureType}.")]
    private partial void LogKeyDestructionExhausted(int maxRetries, string failureType);

    [LoggerMessage(Level = LogLevel.Information, Message = "Erasure verification started.")]
    private partial void LogVerificationStarted();

    [LoggerMessage(Level = LogLevel.Information, Message = "Erasure verification completed: {OverallStatus}.")]
    private partial void LogVerificationCompleted(string overallStatus);
}
