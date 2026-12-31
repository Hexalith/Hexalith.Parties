using System.Collections.Concurrent;
using System.Text.Json;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Contracts.Serialization;
using Hexalith.EventStore.Contracts.Streams;

namespace Hexalith.Parties.IntegrationTests.Identity;

/// <summary>Disposable synthetic event batches. Only the files survive service replacement.</summary>
internal sealed class SyntheticPartyStreams(string root) : IAuthoritativeEventStreamReader
{
    private readonly Lock _gate = new();

    public bool FailReadsAfterAppend { get; set; }
    private bool _readsInterrupted;

    // Independent inspection must not appear as a service read.
    public ConcurrentQueue<(string Operation, AggregateIdentity Target)> Accesses { get; } = new();

    public EventEnvelope[][] Inspect(AggregateIdentity target)
    {
        if (_readsInterrupted) throw new IOException("Synthetic read interruption.");
        string path = StreamPath(target);
        return File.Exists(path) ? JsonSerializer.Deserialize<EventEnvelope[][]>(File.ReadAllBytes(path))! : [];
    }

    public EventEnvelope[] Read(AggregateIdentity target)
    {
        Accesses.Enqueue(("command", target));
        return Inspect(target).SelectMany(batch => batch).ToArray();
    }

    public bool TryAppend(CommandEnvelope command, int expectedHead, IReadOnlyList<IEventPayload> events,
        PayloadProtectionResult? protectedPayload = null, Func<EventEnvelope[], Action>? prepareCommit = null)
    {
        AggregateIdentity target = command.AggregateIdentity;
        lock (_gate)
        {
            EventEnvelope[][] batches = Inspect(target);
            if (batches.Sum(batch => batch.Length) != expectedHead)
            {
                return false;
            }

            EventEnvelope[] appended = events.Select((item, index) =>
            {
                int position = expectedHead + index + 1;
                var metadata = new EventMetadata(UniqueIdHelper.GenerateSortableUniqueStringId(), target.AggregateId,
                    "party", target.TenantId, target.Domain, position, position, DateTimeOffset.UtcNow,
                    command.CorrelationId, command.MessageId, command.UserId, "synthetic", item.GetType().FullName!, 1, "json");
                if (protectedPayload is not null)
                {
                    if (events.Count != 1) throw new InvalidOperationException();
                    return new EventEnvelope(metadata with { SerializationFormat = protectedPayload.SerializationFormat },
                        protectedPayload.PayloadBytes, EventStorePayloadProtectionMetadataCarrier.Write(
                            (IReadOnlyDictionary<string, string>?)null, protectedPayload.Metadata));
                }
                return new EventEnvelope(metadata,
                    JsonSerializer.SerializeToUtf8Bytes(item, item.GetType(), EventStorePayloadSerialization.Options), null);
            }).ToArray();

            // Compute any independent checkpoint before rename. No read is required after persistence.
            Action? committed = prepareCommit?.Invoke([.. batches.SelectMany(batch => batch), .. appended]);
            string path = StreamPath(target);
            File.WriteAllBytes(path + ".tmp", JsonSerializer.SerializeToUtf8Bytes(batches.Append(appended)));
            File.Move(path + ".tmp", path, overwrite: true);
            committed?.Invoke();
            _readsInterrupted = FailReadsAfterAppend;
            Accesses.Enqueue(("append", target));
            return true;
        }
    }

    public Task<AuthoritativeStreamReadResult> ReadAsync(AggregateIdentity identity, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Accesses.Enqueue(("query", identity));
        StreamReadEvent[] events = Inspect(identity).SelectMany(batch => batch).Select(item =>
        {
            EventMetadata m = item.Metadata;
            return new StreamReadEvent(m.SequenceNumber, m.EventTypeName, item.Payload, m.SerializationFormat,
                m.MetadataVersion, m.MessageId, m.CorrelationId, m.CausationId, m.Timestamp, m.UserId);
        }).ToArray();
        var stream = new AuthoritativeEventStream(identity, events.Length, DateTimeOffset.UtcNow, events,
            UniqueIdHelper.GenerateSortableUniqueStringId());
        return Task.FromResult(new AuthoritativeStreamReadResult(stream, null));
    }

    private string StreamPath(AggregateIdentity target)
        => Path.Combine(root, $"{target.TenantId}_{target.Domain}_{target.AggregateId}.json");
}
