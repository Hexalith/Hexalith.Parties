using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

using Dapr.Actors;
using Dapr.Actors.Client;
using Dapr.Client;

using Hexalith.EventStore.Authentication;
using Hexalith.EventStore.Authorization;
using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Client.Security;
using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Identity;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.Contracts.Queries;
using Hexalith.Parties.Queries;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Security;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Extensions;
using Hexalith.Parties.Security;
using Hexalith.Platform.Identity;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using NSubstitute;
using Shouldly;

using static Hexalith.Parties.IntegrationTests.Identity.SyntheticBindingAuthority;

namespace Hexalith.Parties.IntegrationTests.Identity;

internal sealed partial class CurrentBindingHost : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("bindings-");
    private readonly Lock _fence = new();
    private readonly RSA _gateway = RSA.Create(2048);
    private readonly RSA _operator = RSA.Create(2048);
    private readonly LocalDevKeyStorageBackend _profiles = new();
    private ServiceProvider _services = null!;
    private readonly bool _encrypted;
    public SyntheticPartyStreams Streams { get; private set; } = null!;
    public MutableUtcClock Clock { get; } = new() { UtcNow = DateTimeOffset.UnixEpoch.AddDays(20000) };
    public SyntheticBindingAuthority Authority { get; }
    public SyntheticBindingCustody Keys { get; }
    public Func<Task>? BeforeCommit { get; set; }
    public Func<Task>? BeforeRelease { get; set; }
    public Func<Task>? AfterValidation { get; set; }
    public List<string> Observations { get; } = [];
    public bool FailAppend { get; set; }
    public string? LastCommittedReceipt { get; private set; }
    public bool LoseReply { get; set; }
    public Func<EventEnvelope[], EventEnvelope[]>? OverrideRead { get; set; }
    public string OperatorId { get; set; } = Operator;
    public string? SubstituteOperatorProof { get; set; }
    public string? Subject { get; set; }
    public string? Workload { get; set; }
    public CancellationToken Token { get; set; } = TestContext.Current.CancellationToken;

    public CurrentBindingHost(bool encrypted = false)
    {
        _encrypted = encrypted;
        Authority = new(Clock, _fence);
        Keys = new(Clock, _fence);
        Restart();
    }

    public void Restart(bool development = true)
    {
        _services?.Dispose();
        Streams = new(_root.FullName);
        Keys.Sweep();
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.AddProvider(new ObservationLog(Observations)));
        services.AddSingleton(Substitute.For<DaprClient>());
        var environment = Substitute.For<IHostEnvironment>();
        environment.EnvironmentName.Returns(development ? "Development" : "Production");
        services.AddSingleton(environment);
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IKeyStorageBackend>(_profiles);
        services.AddSingleton<ICurrentBindingCustody>(Keys);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityAdmission:VerificationKeyPem"] = _gateway.ExportSubjectPublicKeyInfoPem(),
            ["IdentityAdmission:AuthorityRevision"] = "1",
            ["Parties:CryptoShredding:IsEnabled"] = _encrypted.ToString(),
            ["Tenants:PubSubName"] = "pubsub",
            ["Tenants:TopicName"] = "system.tenants.events",
        }).Build();
        services.AddParties(config);
        services.AddSingleton(Substitute.For<IPartyKeyRetryScheduler>());
        services.AddSingleton(Substitute.For<IKeyOperationAuditService>());
        services.Any(d => d.ServiceType == typeof(IIdentityHistoryCustody)
            || d.ServiceType == typeof(IRetainedIdentityHistoryReader)).ShouldBeFalse();
        _services = services.BuildServiceProvider();
    }

    public void Dispose()
    {
        _services.Dispose();
        _gateway.Dispose();
        _operator.Dispose();
        _root.Delete(true);
    }

    public async Task<bool> EligibleAsync(AggregateIdentity target, string actor, Action? beforeRelease = null)
    {
        var prefix = Streams.Read(target);
        var protection = _services.GetRequiredService<IEventPayloadProtectionService>();
        var events = new List<EventEnvelope>();
        foreach (var item in prefix)
        {
            var result = await protection.UnprotectEventPayloadAsync(target, item.Metadata.EventTypeName,
                item.Payload, item.Metadata.SerializationFormat, Token).ConfigureAwait(false);
            events.Add(new(item.Metadata with { SerializationFormat = result.SerializationFormat }, result.PayloadBytes, item.Extensions));
        }

        var lifecycle = new CurrentBindingLifecycle(Keys, Clock);
        var state = lifecycle.Replay(target, new(null, events, 0, events.Count), Token);
        lock (_fence)
        {
            if (!Authority.Registry.TryGetValue(actor, out var entry) || entry.ActorId != actor) return false;
            bool eligible = lifecycle.Eligible(target, state, events.Count, actor, entry.Revision, entry.Active);
            beforeRelease?.Invoke();
            return eligible && Authority.Registry.GetValueOrDefault(actor) == entry
                && Keys.ConfirmSource(target, Streams.Read(target)) && Keys.ConfirmSource(target, prefix)
                && lifecycle.Eligible(target, state, events.Count, actor, entry.Revision, entry.Active);
        }
    }

    public async Task SeedAsync(AggregateIdentity target, PartyType type = PartyType.Person)
    {
        var created = new PartyCreated { CreatedAt = Clock.UtcNow, Type = type,
            PersonDetails = type == PartyType.Person ? new PersonDetails { FirstName = "Synthetic", LastName = "Example" } : null };
        await AppendAsync(SyntheticIdentityHost.Command(target, new CreateParty { PartyId = target.AggregateId, Type = type }),
            0, created).ConfigureAwait(false);
        Keys.Seed(target, Stored(target));
    }

    private EventEnvelope[] Stored(AggregateIdentity target) => Streams.Inspect(target).SelectMany(batch => batch).ToArray();

    private async Task AppendAsync(CommandEnvelope command, int head, IEventPayload item)
    {
        var protection = _services.GetRequiredService<IEventPayloadProtectionService>();
        var payload = await protection.ProtectEventPayloadAsync(command.AggregateIdentity, item, item.GetType().FullName!,
            JsonSerializer.SerializeToUtf8Bytes(item, item.GetType(), Hexalith.EventStore.Contracts.Serialization.EventStorePayloadSerialization.Options), "json", Token).ConfigureAwait(false);
        lock (_fence)
        {
            Streams.TryAppend(command, head, [item], payload, head == 0 ? null
                : source => Keys.PrepareCommit(command.AggregateIdentity, null, source)).ShouldBeTrue();
        }
    }

    public async Task<DomainResult> OrdinaryAsync(AggregateIdentity target, object command)
    {
        CommandEnvelope envelope = SyntheticIdentityHost.Command(target, command);
        var prefix = Streams.Read(target);
        var result = await ProcessAsync(envelope, prefix, Token).ConfigureAwait(false);
        if (result.IsSuccess)
        {
            int head = prefix.Length;
            foreach (var item in result.Events)
            {
                await AppendAsync(envelope, head++, item).ConfigureAwait(false);
            }
        }
        return result;
    }

    public CurrentHumanBindingChanged[] Changes(AggregateIdentity target) => Streams.Inspect(target).SelectMany(b => b)
        .Where(e => e.Metadata.EventTypeName == typeof(CurrentHumanBindingChanged).FullName)
        .Select(e => JsonSerializer.Deserialize<CurrentHumanBindingChanged>(e.Payload, PartiesJsonOptions.Default)!).ToArray();

    private static IdentityAdmissionSigner Signer(RSA key)
    {
        var options = Substitute.For<IOptionsMonitor<IdentityAdmissionSigningOptions>>();
        options.CurrentValue.Returns(new IdentityAdmissionSigningOptions { PrivateKeyPem = key.ExportPkcs8PrivateKeyPem() });
        return new(options);
    }

    public async Task<CommandEnvelope?> AdmitAsync(AggregateIdentity target, object intent, string purpose)
    {
        var command = SyntheticIdentityHost.Command(target, intent);
        var body = JsonNode.Parse(command.Payload)!.AsObject();
        body["bindingPurpose"] = purpose;
        body.Remove("operatorProof");
        string logical = body["logicalId"]!.GetValue<string>();
        var scope = new IdentityAdmissionScope(target.TenantId, target.Domain, target.AggregateId, command.CommandType,
            command.MessageId, logical, IdentityAdmissionProof.Digest(JsonSerializer.SerializeToUtf8Bytes(body)));
        var opScope = scope with { Domain = "identity-operator", MessageId = logical };
        var now = Clock.UtcNow;
        body["operatorProof"] = SubstituteOperatorProof ?? Signer(_operator).Sign(new(opScope, "operator-service", OperatorId, OperatorId, 5,
            true, now, now.AddMinutes(1), 1));
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(body);
        var options = Options.Create(new PlatformIdentityOptions { AuthorityRevision = 1, IdentityWriterSources = [Writer, SecondWriter],
            RegistryServiceSourceId = "registry", OperatorProvenanceSources = ["operator-service"] });
        var opOptions = Substitute.For<IOptionsMonitor<IdentityAdmissionOptions>>();
        opOptions.CurrentValue.Returns(new IdentityAdmissionOptions { VerificationKeyPem = _operator.ExportSubjectPublicKeyInfoPem(), AuthorityRevision = 1 });
        var registry = Substitute.For<IIdentityActorRegistryActor>();
        registry.ReadAsync(Arg.Any<string>(), false, Arg.Any<string>(), Arg.Any<string>())
            .Returns(call => Authority.Registry.GetValueOrDefault(call.ArgAt<string>(0)));
        var proxies = Substitute.For<IActorProxyFactory>();
        proxies.CreateActorProxy<IIdentityActorRegistryActor>(Arg.Any<ActorId>(), IdentityActorRegistryActor.ActorTypeName).Returns(registry);
        var signer = Signer(_gateway);
        var gateway = new PlatformIdentityGatewayAdmission(options, signer, new(proxies, signer, options, Clock),
            new ClaimsTenantValidator(), new ClaimsRbacValidator(), Clock, new(new IdentityAdmissionProof(opOptions, Clock), options));
        var principal = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim("dapr_caller_app_id", Workload ?? Writer), new Claim(PartiesClaimTypes.EventStoreTenant, target.TenantId),
            new Claim("eventstore:domain", "party"), new Claim("eventstore:permission", "command:submit")],
            DaprInternalAuthenticationOptions.SchemeName));
        var human = new ClaimsPrincipal(new ClaimsIdentity([new Claim(PartiesClaimTypes.Subject, Subject ?? (OperatorId == Operator ? "admin/" : "other/") + target.TenantId)], "operator"));
        var result = await gateway.AdmitCurrentAsync(principal, human, scope with { PayloadDigest = IdentityAdmissionProof.Digest(bytes) },
            bytes, Authority, Token).ConfigureAwait(false);
        return result is { } granted ? command with { Payload = bytes, Extensions = new()
            { [IdentityAdmissionProof.ExtensionKey] = granted.Proof, ["identity:current-v1"] = granted.Conditions } } : null;
    }

    public async Task<string?> HumanAsync(AggregateIdentity target, object intent, string purpose = "write-v1")
    {
        var command = await AdmitAsync(target, intent, purpose).ConfigureAwait(false);
        return command is null ? null : await DeliverAsync(command).ConfigureAwait(false);
    }

    public async Task<string?> DeliverAsync(CommandEnvelope delivery)
    {
        var target = delivery.AggregateIdentity;
        var dispatch = new CurrentIdentityDispatch(_services.GetRequiredService<IIdentityAdmissionProof>(), Clock);
        using var document = JsonDocument.Parse(delivery.Payload);
        bool cleanup = document.RootElement.GetProperty("bindingPurpose").GetString()!.StartsWith("cleanup", StringComparison.Ordinal);
        if (!Keys.Begin(target, delivery.MessageId)) return null;
        try
        {
            string? reply = await dispatch.ExecuteAsync(delivery, _fence,
                (evidence, conditions) => Keys.Available && Authority.Current(evidence, conditions, cleanup),
                () => OverrideRead?.Invoke(Streams.Read(target)) ?? Streams.Read(target),
                source => Keys.ConfirmSource(target, source),
                ProcessAsync,
                (safe, head, item) =>
                {
                    safe.Payload.ShouldBeEmpty();
                    safe.Extensions.ShouldBeNull();
                    safe.UserId.ShouldBe("current-binding");
                    safe.MessageId.ShouldNotBe(delivery.MessageId);
                    safe.CorrelationId.ShouldBe(safe.MessageId);
                    safe.CausationId.ShouldBeNull();
                    var change = (CurrentHumanBindingChanged)item;
                    return !FailAppend && Keys.CanCommit(target, change) && Streams.TryAppend(safe, head, [item],
                        prepareCommit: source => Keys.PrepareCommit(target, change, source));
                },
                _ => BeforeCommit?.Invoke() ?? Task.CompletedTask,
                _ => BeforeRelease?.Invoke() ?? Task.CompletedTask, Token).ConfigureAwait(false);
            if (LoseReply) LastCommittedReceipt = reply;
            return LoseReply ? null : reply;
        }
        catch (IOException) { return null; }
        finally
        {
            Keys.Finish(target, delivery.MessageId);
        }
    }

    private async Task<DomainResult> ProcessAsync(CommandEnvelope command, EventEnvelope[] source, CancellationToken token)
    {
        if (AfterValidation is { } pause) await pause().ConfigureAwait(false);
        using var scope = _services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredKeyedService<IAsyncDomainProcessor>("party");
        var result = await processor.ProcessAsync(command, new DomainServiceCurrentState(null, source, 0, source.Length), token)
            .ConfigureAwait(false);
        if (result.IsRejection)
        {
            foreach (var rejection in result.Events)
                Observations.Add(JsonSerializer.Serialize(rejection, rejection.GetType()));
        }
        return result;
    }

    public async Task DeleteProfileAsync(AggregateIdentity target)
    {
        using var services = _services.CreateScope();
        var certificate = await services.ServiceProvider.GetRequiredService<IPartyKeyManagementService>()
            .DeleteKeyAsync(target.TenantId, target.AggregateId, Token).ConfigureAwait(false);
        certificate.KeyVersionsDestroyed.ShouldNotBeEmpty();
        certificate.VerificationStatus.ShouldBe(ErasureVerificationStatus.Verified);
    }

    public async Task AssertHistoryUnavailableAsync(AggregateIdentity target, string actor)
    {
        var query = new ResolveHumanActorBindingAt(target.TenantId, target.AggregateId, Clock.UtcNow, actor, 1);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(query, PartiesJsonOptions.Default);
        string id = Hexalith.Commons.UniqueIds.UniqueIdHelper.GenerateSortableUniqueStringId();
        var scope = new IdentityAdmissionScope(target.TenantId, target.Domain, target.AggregateId,
            query.GetType().FullName!, id, id, IdentityAdmissionProof.Digest(bytes));
        var envelope = new QueryEnvelope(target.TenantId, target.Domain, target.AggregateId, scope.Operation,
            bytes, id, "reader", target.AggregateId)
        {
            IdentityAdmissionProof = Signer(_gateway).Sign(new(scope, "reader", null, actor, 7,
                true, Clock.UtcNow, Clock.UtcNow.AddMinutes(1), 1)),
        };
        using var services = _services.CreateScope();
        var result = await services.ServiceProvider.GetRequiredService<PartyIdentityQueryService>()
            .ResolveAtAsync(envelope, Token).ConfigureAwait(false);
        result.Outcome.ShouldBe(HumanActorBindingOutcome.Unavailable);
        result.Evidence.ShouldBeNull();
    }

    public async Task AssertSnapshotRefusalAsync(AggregateIdentity target)
    {
        var prefix = Streams.Read(target);
        var state = new CurrentBindingLifecycle(Keys, Clock).Replay(target, new(null, prefix, 0, prefix.Length), Token);
        var protection = _services.GetRequiredService<IEventPayloadProtectionService>();
        using var scope = _services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredKeyedService<IAsyncDomainProcessor>("party");
        var command = SyntheticIdentityHost.Command(target, new DeactivateParty { PartyId = target.AggregateId });
        (await processor.ProcessAsync(command, state, Token).ConfigureAwait(false)).IsRejection.ShouldBeTrue();
        foreach (object snapshot in new object[] { state, JsonSerializer.SerializeToElement(state, PartiesJsonOptions.Default) })
        {
            await Should.ThrowAsync<InvalidOperationException>(() => protection.ProtectSnapshotStateAsync(target, snapshot, Token))
                .ConfigureAwait(false);
            await Should.ThrowAsync<InvalidOperationException>(() => protection.UnprotectSnapshotStateAsync(target, snapshot, Token))
                .ConfigureAwait(false);
        }
        Should.Throw<InvalidOperationException>(() => state.Apply(Changes(target).Single()));
    }

    private sealed class ObservationLog(List<string> messages) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;
        public void Dispose() { }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => messages.Add(formatter(state, exception));
    }
}
