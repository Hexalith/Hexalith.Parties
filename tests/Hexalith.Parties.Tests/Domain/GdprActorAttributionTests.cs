using System.Net;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using FluentValidation;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Client.Projections;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Projections;
using Hexalith.EventStore.Contracts.Replay;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.DomainService;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.Testing.Fakes;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.State;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Projections.Configuration;
using Hexalith.Parties.Projections.Handlers;
using Hexalith.Parties.Projections.Models;
using Hexalith.Parties.Security;
using Hexalith.Parties.Tests.Gateway;
using Hexalith.Parties.Tests.Security;
using Hexalith.Parties.Validation;

using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.Tests.Domain;

public sealed class GdprActorAttributionTests : IDisposable
{
    private const string Tenant = "tenant-marker";
    private const string Party = "party-marker";
    private const string A = "actor-a-marker";
    private const string B = "actor-b-marker";
    private const string Spoof = "payload-marker";
    private const string Extension = "extension-marker";
    private const string Private = "private-marker@example.test";
    private readonly CapturingStartupLoggerProvider _logs = new();
    private readonly ILoggerFactory _factory;
    private readonly ServiceProvider _services = new ServiceCollection()
        .AddValidatorsFromAssemblyContaining<CreatePartyValidator>().BuildServiceProvider();
    private readonly IEventPayloadProtectionService _protection = Substitute.For<IEventPayloadProtectionService>();
    private readonly PartyDomainProcessor _processor;

    public GdprActorAttributionTests()
    {
        _factory = LoggerFactory.Create(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs));
        _processor = new PartyDomainProcessor(_protection, _services.GetRequiredService<IServiceScopeFactory>(),
            _factory.CreateLogger<PartyDomainProcessor>());
    }

    private static (object Command, string User, Type Event, string Field)[] Writes =>
    [
        (new RestrictProcessing { PartyId = Party, TenantId = Tenant, Reason = Private, ActorUserId = Spoof },
            A, typeof(ProcessingRestricted), nameof(ProcessingRestricted.RestrictedBy)),
        (new RecordConsent { PartyId = Party, TenantId = Tenant, ChannelId = "email", Purpose = "news",
            LawfulBasis = LawfulBasis.Consent, ActorUserId = Spoof }, A, typeof(ConsentRecorded), nameof(ConsentRecorded.GrantedBy)),
        (new RevokeConsent { PartyId = Party, TenantId = Tenant, ConsentId = "email:news", ActorUserId = Spoof },
            B, typeof(ConsentRevoked), nameof(ConsentRevoked.RevokedBy)),
        (new LiftRestriction { PartyId = Party, TenantId = Tenant, ActorUserId = Spoof },
            B, typeof(RestrictionLifted), nameof(RestrictionLifted.LiftedBy)),
        (new EraseParty { PartyId = Party, TenantId = Tenant }, A, typeof(ErasePartyRequested), nameof(ErasePartyRequested.RequestedBy)),
        (new CancelPartyErasure { PartyId = Party, TenantId = Tenant }, B, typeof(PartyErasureCancelled), nameof(PartyErasureCancelled.CancelledBy)),
    ];

    [Fact]
    public async Task GatewayActorsMatchPersistedEventsAndProcessingHistory()
    {
        ProjectionEventDto[] events = await PersistAsync();
        await AssertProjectionAsync(events);
        foreach (var (command, user, eventType, field) in Writes)
        {
            ProjectionEventDto item = events.Single(e => e.EventTypeName == eventType.FullName);
            item.UserId!.Trim().ShouldBe(user);
            JsonNode.Parse(item.Payload)![field]!.GetValue<string>().ShouldBe(user, command.GetType().Name);
        }
        AssertPrivate();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("\u200B\u200B")]
    [InlineData("actor\u2060marker")]
    [InlineData("actor\U000E0001marker")]
    [InlineData(Private)]
    [InlineData("Private Marker")]
    [InlineData("actor-marker\r")]
    [InlineData("actor\0marker")]
    public async Task InvalidActorDeniesBothProcessorPathsBeforePayloadValidationOrUnprotection(string? invalid)
    {
        var state = new DomainServiceCurrentState(new PartyState(), [], 1, 1);
        foreach (var write in Writes)
        {
            CommandEnvelope valid = Envelope(write.Command, A) with { UserId = invalid! };
            CommandEnvelope malformed = Envelope(write.Command, A) with
            {
                UserId = invalid!, CommandType = write.Command.GetType().Name, Payload = "{"u8.ToArray(),
            };
            foreach (CommandEnvelope envelope in new[] { valid, malformed })
            {
                var denied = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
                    ((IDomainProcessor)_processor).ProcessAsync(envelope, state));
                AssertPrivate(denied.Message, invalid);
                denied = await Should.ThrowAsync<UnauthorizedAccessException>(() =>
                    ((IAsyncDomainProcessor)_processor).ProcessAsync(envelope, state, TestContext.Current.CancellationToken));
                AssertPrivate(denied.Message, invalid);
            }
        }
        _protection.ReceivedCalls().ShouldBeEmpty();
        _logs.Entries.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true, HttpStatusCode.Forbidden)]
    [InlineData(false, HttpStatusCode.ServiceUnavailable)]
    public async Task ProcessEndpointDeniesInvalidSubjectBeforeValidation(bool auditAvailable, HttpStatusCode status)
    {
        using var factory = new PartiesProcessTestFactory(useProductionProcessor: true);
        // The SDK persists a bounded denial disposition before returning Forbidden.
        var audit = new InMemoryReadModelStore();
        if (!auditAvailable)
        {
            audit.ConcurrentWriteBeforeTrySave = () => throw new IOException(Private);
        }
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IReadModelStore>(audit);
            services.AddSingleton<ILoggerProvider>(_logs);
        }));
        using HttpClient client = host.CreateClient();
        string assertion = (await host.Services.GetRequiredService<IWorkloadAssertionIssuer>().IssueAsync(
            new("parties", EventStoreWorkloadOperations.DomainServiceProcess), TestContext.Current.CancellationToken)).ShouldNotBeNull();
        client.DefaultRequestHeaders.Add(DaprAppChannelToken.HeaderName, PartiesProcessTestFactory.ChannelToken);
        client.DefaultRequestHeaders.Add(EventStoreWorkloadAuthenticationDefaults.AssertionHeaderName, assertion);
        var command = Envelope(Writes[0].Command, Private) with { Payload = "{"u8.ToArray() };
        using HttpResponseMessage response = await client.PostAsJsonAsync("/process",
            new DomainServiceRequest(command, null), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(status);
        var entries = audit.SnapshotRawEntries("statestore").Values;
        if (auditAvailable)
        {
            AssertPrivate(Encoding.UTF8.GetString(entries.ShouldHaveSingleItem()));
        }
        else
        {
            entries.ShouldBeEmpty();
        }
        AssertPrivate(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task InvalidPayloadWithAuthenticatedActorLogsOnlySafeDiagnostics()
    {
        var malformed = Envelope(Writes[0].Command, A) with { Payload = Encoding.UTF8.GetBytes(Private) };
        DomainResult result = await _processor.ProcessAsync(malformed, null);
        result.IsRejection.ShouldBeTrue();
        _logs.Entries.ShouldNotBeEmpty();
        AssertPrivate();
    }

    [Theory]
    [InlineData(null, true, null)]
    [InlineData(null, true, "consumer")]
    [InlineData(null, false, null)]
    [InlineData("", false, "")]
    [InlineData("admin", false, "admin")]
    [InlineData("consumer", false, "consumer")]
    [InlineData("unknown", false, "unknown")]
    public async Task HistoricalActorsReplayWithoutInference(string? actor, bool absent, string? revokedBy)
    {
        ProjectionEventDto[] events = await PersistAsync();
        for (int i = 2; i < events.Length; i++)
        {
            ProjectionEventDto item = events[i];
            var (_, _, eventType, field) = Writes[i - 2];
            string? expected = eventType == typeof(ConsentRevoked) ? revokedBy : actor;
            JsonObject payload = JsonNode.Parse(item.Payload)!.AsObject();
            if (absent && expected is null)
            {
                payload.Remove(field).ShouldBeTrue();
                if (eventType == typeof(ProcessingRestricted) || eventType == typeof(RestrictionLifted))
                {
                    expected = "unknown";
                }
            }
            else
            {
                payload[field] = expected;
            }

            object deserialized = payload.Deserialize(eventType).ShouldNotBeNull();
            eventType.GetProperty(field)!.GetValue(deserialized).ShouldBe(expected);
            events[i] = item with
            {
                Payload = JsonSerializer.SerializeToUtf8Bytes(payload),
                UserId = i switch { 3 => null, 5 => "", 7 => "  ", _ => "  historical-marker  " },
            };
        }

        AggregateReconstructionResult replay = _processor.Replay(new AggregateReconstructionRequest(
            Tenant, "party", "Party", Party, events.Length,
            [.. events.Select(e => new ReplayEventEnvelope(e.SequenceNumber, e.EventTypeName, e.Payload,
                e.SerializationFormat, 1, e.MessageId!, e.CorrelationId, null))], false, null));
        replay.Status.ShouldBe(AggregateReconstructionStatus.Succeeded);
        replay.LastAppliedSequenceNumber.ShouldBe(events.Length);
        JsonNode replayed = JsonNode.Parse(replay.StateJson!)!;
        JsonNode grant = replayed["consentRecords"]![0]!;
        (grant["grantedBy"]?.GetValue<string>()).ShouldBe(actor);
        (grant["revokedBy"]?.GetValue<string>()).ShouldBe(revokedBy);

        JsonNode snapshot = replayed.DeepClone();
        var protection = new PartyPayloadProtectionService(Substitute.For<IPartyKeyManagementService>(),
            Substitute.For<IKeyStorageBackend>(), Substitute.For<IPartyKeyLifecycleService>(),
            new DecryptionCircuitBreaker(_factory.CreateLogger<DecryptionCircuitBreaker>()),
            Substitute.For<IOptionsMonitor<CryptoShreddingOptions>>(), _factory.CreateLogger<PartyPayloadProtectionService>());
        if (absent)
        {
            JsonObject record = snapshot["consentRecords"]![0]!.AsObject();
            record.Remove("grantedBy");
            if (revokedBy is null)
            {
                record.Remove("revokedBy");
            }
        }
        PartyState restored = (await protection.UnprotectSnapshotStateAsync(Envelope(Writes[0].Command, A).AggregateIdentity,
            JsonSerializer.SerializeToElement(snapshot), TestContext.Current.CancellationToken)).ShouldBeOfType<PartyState>();
        restored.IsRestricted.ShouldBeFalse();
        restored.ErasureStatus.ShouldBe(ErasureStatus.Active);
        ConsentRecord consent = restored.ConsentRecords.ShouldHaveSingleItem();
        consent.GrantedBy.ShouldBe(actor);
        consent.RevokedBy.ShouldBe(revokedBy);
        consent.IsActive.ShouldBeFalse();
        await AssertProjectionAsync(events);
        AssertPrivate();
    }

    [Fact]
    public async Task HistoricalReadStillRequiresNonActorFields()
    {
        ProjectionEventDto[] events = await PersistAsync();
        foreach (var write in Writes)
        {
            JsonObject payload = JsonNode.Parse(events.Single(e => e.EventTypeName == write.Event.FullName).Payload)!.AsObject();
            payload.Remove(write.Field).ShouldBeTrue();
            AssertRequiredFields(payload, write.Event, write.Field);
            if (write.Event == typeof(ConsentRecorded))
            {
                payload.Remove("PartyId");
                payload.Remove("TenantId");
                AssertRequiredFields(payload, typeof(ConsentRecord), nameof(ConsentRecord.GrantedBy));
            }
        }
    }

    private static void AssertRequiredFields(JsonObject actorless, Type contract, string actorField)
    {
        actorless.Deserialize(contract).ShouldNotBeNull();
        foreach (var field in contract.GetProperties().Where(p => p.Name != actorField && p.IsDefined(typeof(RequiredMemberAttribute), false)))
        {
            JsonObject incomplete = actorless.DeepClone().AsObject();
            incomplete.Remove(field.Name).ShouldBeTrue();
            Should.Throw<JsonException>(() => incomplete.Deserialize(contract), $"{contract.Name}.{field.Name}");
        }
    }

    public void Dispose()
    {
        _services.Dispose();
        _factory.Dispose();
        _logs.Dispose();
    }

    private static CommandEnvelope Envelope(object command, string actor) => new(
        UniqueIdHelper.GenerateSortableUniqueStringId(), Tenant, "party", Party, command.GetType().FullName!,
        JsonSerializer.SerializeToUtf8Bytes(command, PartiesJsonOptions.Default), "01HX00000000000000000000C1",
        null, $"  {actor}  ", new() { ["userId"] = Extension, ["actorUserId"] = Extension });

    private async Task<ProjectionEventDto[]> PersistAsync()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var persister = new FakeEventPersister();
        List<IEventPayload> history =
        [
            new PartyCreated { Type = PartyType.Person },
            new ContactChannelAdded { ContactChannelId = "email", Type = ContactChannelType.Email, Value = Private },
        ];
        CommandEnvelope seed = Envelope(new CreateParty { PartyId = Party, Type = PartyType.Person }, A);
        await persister.PersistEventsAsync(seed.AggregateIdentity, "Party", seed, DomainResult.Success(history), "v1", token).ConfigureAwait(false);
        foreach (var write in Writes)
        {
            CommandEnvelope command = Envelope(write.Command, write.User);
            DomainResult result = await _processor.ProcessAsync(command, history, token).ConfigureAwait(false);
            IEventPayload emitted = result.Events.ShouldHaveSingleItem();
            emitted.GetType().ShouldBe(write.Event);
            await persister.PersistEventsAsync(command.AggregateIdentity, "Party", command, result, "v1", token).ConfigureAwait(false);
            history.Add(emitted);
        }

        return [.. persister.PersistedEvents.Select(item => new ProjectionEventDto(item.EventTypeName, item.Payload,
            item.SerializationFormat, item.SequenceNumber, item.Timestamp, item.CorrelationId, item.MessageId, item.UserId))];
    }

    private async Task AssertProjectionAsync(ProjectionEventDto[] events)
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        var store = new InMemoryReadModelStore();
        var request = new ProjectionRequest(Tenant, "party", Party, events);
        var handler = new PartyDetailSdkProjectionHandler(store, store, Options.Create(new PartySdkReadModelOptions()), _factory);
        // Split after the grant so the second delivery must reload both persisted slots.
        var first = request with { Events = events[..4] };
        var second = request with { Events = events[4..] };
        (await handler.ProjectAsync(first, "first", token).ConfigureAwait(false)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        (await handler.ProjectAsync(second, "second", token).ConfigureAwait(false)).Status.ShouldBe(ProjectionDispatchStatus.Completed);
        string key = PartySdkReadModelAddresses.Processing(Tenant, Party);
        var live = (await store.GetAsync<PartyProcessingSdkReadModel>("statestore", key, token).ConfigureAwait(false)).Value.ShouldNotBeNull();
        DomainProjectionRebuildPlan plan = await handler.PrepareRebuildAsync(request, "rebuild", token).ConfigureAwait(false);
        var rebuilt = JsonSerializer.Deserialize<PartyProcessingSdkReadModel>(
            plan.Operations.Single(op => op.Key == key).CanonicalValue.Span, PartiesJsonOptions.Default)!;
        foreach (var model in new[] { live, rebuilt })
        {
            model.Records.Count.ShouldBe(events.Length);
            foreach (ProjectionEventDto item in events)
            {
                var record = model.Records.Single(r => r.SequenceNumber == item.SequenceNumber);
                record.Outcome.ShouldBe("Succeeded");
                record.ActorId.ShouldBe(string.IsNullOrWhiteSpace(item.UserId) ? "system" : item.UserId.Trim());
                record.EventType.ShouldBe(item.EventTypeName.Split('.').Last());
            }
        }
    }

    private void AssertPrivate(string message = "", string? invalid = null)
    {
        string diagnostics = message + string.Join(" ", _logs.Entries.Select(e => $"{e.Message} {e.Exception}"));
        foreach (string marker in new[] { A, B, Spoof, Extension, Private, Party, Tenant, "historical-marker" })
        {
            diagnostics.ShouldNotContain(marker);
        }

        if (!string.IsNullOrWhiteSpace(invalid))
        {
            diagnostics.ShouldNotContain(invalid);
        }
    }
}
