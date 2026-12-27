using Dapr.Actors.Runtime;

using Microsoft.Extensions.Logging;

namespace Hexalith.Parties.Security;

public sealed partial class PartyKeyRetryActor(
    ActorHost host,
    PartyKeyManagementService keyManagementService,
    ILogger<PartyKeyRetryActor> logger) : Actor(host), IPartyKeyRetryActor, IRemindable
{
    private const string PendingStateKey = "crypto-pending";
    private const string RetryReminderName = "retry-key-creation";

    private const string ErasureFenceKey = "erasure-fenced";

    // The actor turn drains any running retry. Persist the fence before unregistering
    // so even a delayed schedule or reminder after reactivation cannot recreate a key.
    public async Task FenceForErasureAsync()
    {
        await StateManager.SetStateAsync(ErasureFenceKey, true).ConfigureAwait(false);
        await StateManager.SaveStateAsync().ConfigureAwait(false);
        await ClearRetryAsync().ConfigureAwait(false);
    }

    public async Task ScheduleRetryAsync(CryptoPendingRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        if (!string.Equals(Id.GetId(), $"{record.TenantId}:{record.PartyId}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Mismatched retry scope.");
        }

        if (await StateManager.ContainsStateAsync(ErasureFenceKey).ConfigureAwait(false))
        {
            return;
        }

        await StateManager.SetStateAsync(PendingStateKey, record).ConfigureAwait(false);
        await RegisterReminderAsync(
            RetryReminderName,
            null,
            TimeSpan.FromSeconds(30),
            TimeSpan.FromMinutes(1)).ConfigureAwait(false);

        logger.LogWarning("Scheduled durable key retry.");
    }

    public async Task ClearRetryAsync()
    {
        _ = await StateManager.TryRemoveStateAsync(PendingStateKey).ConfigureAwait(false);
        await TryUnregisterReminderAsync().ConfigureAwait(false);
    }

    public async Task<bool> IsPendingAsync()
        => (await StateManager.TryGetStateAsync<CryptoPendingRecord>(PendingStateKey).ConfigureAwait(false)).HasValue;

    public async Task ReceiveReminderAsync(string reminderName, byte[] state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reminderName);

        if (!string.Equals(reminderName, RetryReminderName, StringComparison.Ordinal))
        {
            return;
        }

        await RetryPendingAsync().ConfigureAwait(false);
    }

    public async Task RetryPendingAsync()
    {
        ConditionalValue<CryptoPendingRecord> pending = await StateManager
            .TryGetStateAsync<CryptoPendingRecord>(PendingStateKey)
            .ConfigureAwait(false);

        if (await StateManager.ContainsStateAsync(ErasureFenceKey).ConfigureAwait(false))
        {
            await ClearRetryAsync().ConfigureAwait(false);
            return;
        }

        if (!pending.HasValue)
        {
            await TryUnregisterReminderAsync().ConfigureAwait(false);
            return;
        }

        CryptoPendingRecord record = pending.Value;
        if (!string.Equals(Id.GetId(), $"{record.TenantId}:{record.PartyId}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Mismatched retry scope.");
        }

        try
        {
            _ = await keyManagementService.CreateKeyAsync(record.TenantId, record.PartyId).ConfigureAwait(false);
            await ClearRetryAsync().ConfigureAwait(false);
            logger.LogInformation("Durable key retry succeeded.");
        }
        catch (Exception ex)
        {
            // Protected-data no-leak: never persist or log the raw exception message. It can carry
            // provider/connection/exception text that must not reach the state store or logs (AC4).
            CryptoPendingRecord updated = record with
            {
                LastError = "Key infrastructure unavailable.",
                LastAttemptedAt = DateTimeOffset.UtcNow,
                AttemptCount = record.AttemptCount + 1,
            };

            await StateManager.SetStateAsync(PendingStateKey, updated).ConfigureAwait(false);
            logger.LogWarning("Durable key retry attempt {AttemptCount} failed with {FailureType}.",
                updated.AttemptCount, ex.GetType().Name);
        }
    }

    private async Task TryUnregisterReminderAsync()
    {
        try
        {
            await UnregisterReminderAsync(RetryReminderName).ConfigureAwait(false);
        }
        catch
        {
            // Best effort only.
        }
    }
}
