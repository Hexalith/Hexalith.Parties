using System.Collections.Concurrent;

using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Server.Commands;
using Hexalith.EventStore.Server.Pipeline.Commands;

namespace Hexalith.Parties.IntegrationTests.Erasure;

/// <summary>
/// Durable in-memory EventStore status, archive, and committed-event stream store for the live gateway proof.
/// </summary>
internal sealed class LiveEventStoreState : ICommandStatusStore, ICommandArchiveStore
{
    private readonly Lock _streamLock = new();
    private readonly ConcurrentDictionary<string, CommandStatusRecord> _statuses = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, ArchivedCommand> _archives = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<EventEnvelope>> _streams = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<ObservedGatewayCommand> _observedCommands = new();
    private long _globalPosition;

    public TimeProvider WorkerClock { get; set; } = TimeProvider.System;

    public TaskCompletionSource<string>? OnPublishedFailure { get; set; }

    public Func<SubmitCommand, bool>? ShouldFailCommandTransiently { get; set; }

    public IReadOnlyList<ObservedGatewayCommand> ObservedCommands => [.. _observedCommands];

    public void RecordObservedCommand(SubmitCommand command)
        => _observedCommands.Enqueue(new ObservedGatewayCommand(
            command.Tenant,
            command.Domain,
            command.AggregateId,
            command.CommandType,
            command.UserId,
            command.MessageId, WorkerClock.GetUtcNow()));

    public IReadOnlyList<EventEnvelope> GetEvents(string tenantId, string domain, string aggregateId)
    {
        lock (_streamLock)
        {
            return _streams.TryGetValue(StreamKey(tenantId, domain, aggregateId), out List<EventEnvelope>? list)
                ? [.. list]
                : [];
        }
    }

    public IReadOnlyList<EventEnvelope> AppendEvents(
        string tenantId,
        string domain,
        string aggregateId,
        IReadOnlyList<Func<long, long, EventEnvelope>> factories)
    {
        lock (_streamLock)
        {
            string key = StreamKey(tenantId, domain, aggregateId);
            if (!_streams.TryGetValue(key, out List<EventEnvelope>? list))
            {
                list = [];
                _streams[key] = list;
            }

            List<EventEnvelope> appended = new(factories.Count);
            foreach (Func<long, long, EventEnvelope> factory in factories)
            {
                long nextSequence = list.Count + 1;
                long position = ++_globalPosition;
                EventEnvelope envelope = factory(nextSequence, position);
                list.Add(envelope);
                appended.Add(envelope);
            }

            return appended;
        }
    }

    public Task WriteStatusAsync(string tenantId, string messageId, CommandStatusRecord status, CancellationToken cancellationToken = default)
    {
        _statuses[StatusKey(tenantId, messageId)] = status;
        return Task.CompletedTask;
    }

    public Task<CommandStatusRecord?> ReadStatusAsync(string tenantId, string messageId, CancellationToken cancellationToken = default)
        => Task.FromResult(_statuses.GetValueOrDefault(StatusKey(tenantId, messageId)));

    public Task WriteCommandAsync(string tenantId, string messageId, ArchivedCommand command, CancellationToken cancellationToken = default)
    {
        _archives[StatusKey(tenantId, messageId)] = command;
        return Task.CompletedTask;
    }

    public Task<ArchivedCommand?> ReadCommandAsync(string tenantId, string messageId, CancellationToken cancellationToken = default)
        => Task.FromResult(_archives.GetValueOrDefault(StatusKey(tenantId, messageId)));

    private static string StatusKey(string tenantId, string messageId) => $"{tenantId}::{messageId}";

    private static string StreamKey(string tenantId, string domain, string aggregateId) => $"{tenantId}::{domain}::{aggregateId}";

    internal sealed record ObservedGatewayCommand(
        string TenantId,
        string Domain,
        string AggregateId,
        string CommandType,
        string UserId,
        string MessageId, DateTimeOffset ObservedAt);
}
