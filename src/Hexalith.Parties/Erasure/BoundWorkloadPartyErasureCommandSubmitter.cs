using System.Security.Cryptography;
using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Client.Gateway;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.Parties.Contracts;

using Microsoft.Extensions.Options;

namespace Hexalith.Parties.Erasure;

/// <summary>
/// Submits automated erasure lifecycle commands through EventStore's bound-workload endpoints
/// using an unbound workload assertion and RSA-signed <see cref="BoundWorkloadCommandProof"/>.
/// </summary>
internal sealed class BoundWorkloadPartyErasureCommandSubmitter(
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    TimeProvider timeProvider,
    IOptionsMonitor<PartiesErasureWorkerOptions> workerOptions,
    IWorkloadAssertionIssuer? workloadAssertionIssuer = null) : IPartyErasureCommandSubmitter
{
    /// <summary>Named <see cref="HttpClient"/> configured for outbound EventStore gateway calls.</summary>
    public const string HttpClientName = "parties-erasure-eventstore-gateway";

    private const string PartyDomain = "party";
    private const string DefaultCaller = "parties";
    private const string DefaultAudience = "eventstore";
    private const string PrivateKeyConfigPath = "Authentication:BoundStreamRead:PrivateKey";
    private const string WorkloadConfigPath = "Authentication:WorkloadIssuer:Workload";
    private const string AudienceConfigPath = "Authentication:Workload:EventStoreAudience";

    private readonly Lock _keyValidationLock = new();
    private string? _lastValidatedKey;
    private bool _lastValidatedKeyValid;

    /// <inheritdoc />
    public bool AreCredentialsConfigured
        => workloadAssertionIssuer is not null && HasValidPrivateKey(configuration[PrivateKeyConfigPath]);

    /// <inheritdoc />
    public async Task<PartyErasureCommandSubmissionResult> SubmitAndAwaitAsync(
        string tenantId,
        string partyId,
        string commandType,
        object payload,
        string principalId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantId);
        ArgumentException.ThrowIfNullOrWhiteSpace(partyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(commandType);
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentException.ThrowIfNullOrWhiteSpace(principalId);
        cancellationToken.ThrowIfCancellationRequested();

        string? privateKey = configuration[PrivateKeyConfigPath];
        if (workloadAssertionIssuer is null || !HasValidPrivateKey(privateKey))
        {
            return new PartyErasureCommandSubmissionResult(
                PartyErasureCommandOutcome.TransientFailure,
                CredentialsUnavailable: true);
        }

        string caller = ResolveConfigValue(WorkloadConfigPath, DefaultCaller);
        string audience = ResolveConfigValue(AudienceConfigPath, DefaultAudience);
        string messageId = UniqueIdHelper.GenerateSortableUniqueStringId();
        JsonElement payloadElement = JsonSerializer.SerializeToElement(payload, PartiesJsonOptions.Default);

        var submitRequest = new SubmitCommandRequest(
            MessageId: messageId,
            Tenant: tenantId,
            Domain: PartyDomain,
            AggregateId: partyId,
            CommandType: commandType,
            Payload: payloadElement,
            CorrelationId: messageId);
        var boundRequest = new BoundWorkloadCommandRequest(submitRequest, principalId);

        string commandProof;
        try
        {
            commandProof = BoundWorkloadCommandProof.Issue(
                boundRequest,
                caller,
                privateKey!,
                timeProvider.GetUtcNow().ToUniversalTime());
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or CryptographicException)
        {
            return new PartyErasureCommandSubmissionResult(
                PartyErasureCommandOutcome.TransientFailure,
                CredentialsUnavailable: true);
        }

        using HttpClient httpClient = httpClientFactory.CreateClient(HttpClientName);
        var gatewayClient = new EventStoreGatewayClient(
            httpClient,
            Options.Create(new EventStoreGatewayClientOptions { UseWorkloadTransport = true }),
            new UnboundEventStoreWorkloadAssertionSource(workloadAssertionIssuer, audience));

        SubmitCommandResponse receipt;
        try
        {
            receipt = await gatewayClient
                .SubmitBoundWorkloadCommandAsync(boundRequest, commandProof, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (InvalidOperationException)
        {
            // EventStoreGatewayClient throws InvalidOperationException when workload assertions return null.
            return new PartyErasureCommandSubmissionResult(
                PartyErasureCommandOutcome.TransientFailure,
                CredentialsUnavailable: true);
        }
        catch (Exception ex) when (ex is EventStoreGatewayException or HttpRequestException or TaskCanceledException)
        {
            return TransientGatewayFailure(ex);
        }

        string trackingMessageId = string.IsNullOrWhiteSpace(receipt.MessageId) ? messageId : receipt.MessageId;
        return await PollUntilTerminalAsync(
            gatewayClient,
            tenantId,
            partyId,
            trackingMessageId,
            caller,
            privateKey!,
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<PartyErasureCommandSubmissionResult> PollUntilTerminalAsync(
        EventStoreGatewayClient gatewayClient,
        string tenantId,
        string partyId,
        string messageId,
        string caller,
        string privateKey,
        CancellationToken cancellationToken)
    {
        PartiesErasureWorkerOptions options = workerOptions.CurrentValue;
        DateTimeOffset deadline = timeProvider.GetUtcNow() + options.CommandStatusTimeout;

        using var budget = new CancellationTokenSource(options.CommandStatusTimeout, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, budget.Token);
        var timeout = new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure);

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (budget.IsCancellationRequested || timeProvider.GetUtcNow() >= deadline)
            {
                return timeout;
            }

            string statusProof;
            try
            {
                statusProof = BoundWorkloadCommandProof.IssueStatusLookup(
                    tenantId,
                    messageId,
                    caller,
                    privateKey,
                    timeProvider.GetUtcNow().ToUniversalTime());
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or CryptographicException)
            {
                return new PartyErasureCommandSubmissionResult(
                    PartyErasureCommandOutcome.TransientFailure,
                    CredentialsUnavailable: true);
            }

            CommandStatusQueryResponse? status;
            try
            {
                status = await gatewayClient
                    .GetBoundWorkloadCommandStatusAsync(tenantId, messageId, statusProof, linked.Token)
                    .WaitAsync(linked.Token)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException) when (budget.IsCancellationRequested)
            {
                return timeout;
            }
            catch (InvalidOperationException)
            {
                return new PartyErasureCommandSubmissionResult(
                    PartyErasureCommandOutcome.TransientFailure,
                    CredentialsUnavailable: true);
            }
            catch (Exception ex) when (ex is EventStoreGatewayException or HttpRequestException or TaskCanceledException)
            {
                return TransientGatewayFailure(ex);
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (budget.IsCancellationRequested || timeProvider.GetUtcNow() >= deadline)
            {
                return timeout;
            }

            if (status is not null)
            {
                if ((status.Domain is not null && status.Domain != PartyDomain)
                    || (status.AggregateId is not null && status.AggregateId != partyId)
                    || (status.MessageId is not null && status.MessageId != messageId))
                {
                    return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure);
                }

                if (status.StatusCode == (int)CommandStatus.Completed
                    && string.Equals(status.Status, nameof(CommandStatus.Completed), StringComparison.Ordinal))
                {
                    return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.Completed);
                }

                if (status.IsRejected)
                {
                    return new PartyErasureCommandSubmissionResult(
                        PartyErasureCommandOutcome.Rejected,
                        status.RejectionEventType);
                }

                if (status.StatusCode is (int)CommandStatus.Rejected
                    or (int)CommandStatus.PublishFailed
                    or (int)CommandStatus.TimedOut)
                {
                    return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure);
                }
            }

            if (timeProvider.GetUtcNow() >= deadline)
            {
                return new PartyErasureCommandSubmissionResult(PartyErasureCommandOutcome.TransientFailure);
            }

            try
            {
                await Task.Delay(options.CommandStatusPollInterval, timeProvider, linked.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (budget.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                return timeout;
            }
        }
    }

    // 401/403 (missing outbound grant) and 503 (gateway/sidecar unavailable) mean the worker cannot
    // submit at all, so health must report Degraded while the worklist is retained.
    private static PartyErasureCommandSubmissionResult TransientGatewayFailure(Exception exception)
        => new(
            PartyErasureCommandOutcome.TransientFailure,
            CredentialsUnavailable: exception is EventStoreGatewayException { StatusCode: 401 or 403 or 503 });

    private string ResolveConfigValue(string key, string fallback)
    {
        string? configured = configuration[key];
        return string.IsNullOrWhiteSpace(configured) ? fallback : configured.Trim();
    }

    private bool HasValidPrivateKey(string? privateKey)
    {
        if (string.IsNullOrWhiteSpace(privateKey))
        {
            return false;
        }

        lock (_keyValidationLock)
        {
            if (string.Equals(_lastValidatedKey, privateKey, StringComparison.Ordinal))
            {
                return _lastValidatedKeyValid;
            }

            bool valid = ValidateRsaPrivateKey(privateKey);
            _lastValidatedKey = privateKey;
            _lastValidatedKeyValid = valid;
            return valid;
        }
    }

    private static bool ValidateRsaPrivateKey(string privateKeyPkcs8Base64)
    {
        try
        {
            byte[] keyBytes = Convert.FromBase64String(privateKeyPkcs8Base64);
            try
            {
                using RSA rsa = RSA.Create();
                rsa.ImportPkcs8PrivateKey(keyBytes, out _);
                return rsa.KeySize >= 2048;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(keyBytes);
            }
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            return false;
        }
    }
}
