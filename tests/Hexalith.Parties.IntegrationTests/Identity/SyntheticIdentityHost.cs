using System.Security.Cryptography;
using System.Text.Json;

using Dapr.Client;

using Hexalith.Commons.UniqueIds;
using Hexalith.EventStore.Client.Handlers;
using Hexalith.EventStore.Client.Security;
using Hexalith.EventStore.Client.Streams;
using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Server.Identity;
using Hexalith.Parties.Authorization;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Extensions;
using Hexalith.Parties.Queries;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;
using Shouldly;

namespace Hexalith.Parties.IntegrationTests.Identity;

/// <summary>Rebuilds the registered Parties handlers over disposable synthetic streams, without historical services.</summary>
internal sealed class SyntheticIdentityHost : IDisposable
{
    private readonly DirectoryInfo _root;
    private readonly string _verificationKey;
    private readonly IdentityAdmissionSigner _signer;
    private ServiceProvider _services;

    public SyntheticIdentityHost()
    {
        using RSA key = RSA.Create(2048);
        _verificationKey = key.ExportSubjectPublicKeyInfoPem();
        var options = Substitute.For<IOptionsMonitor<IdentityAdmissionSigningOptions>>();
        options.CurrentValue.Returns(new IdentityAdmissionSigningOptions { PrivateKeyPem = key.ExportPkcs8PrivateKeyPem() });
        _signer = new IdentityAdmissionSigner(options);
        _root = Directory.CreateTempSubdirectory("parties-identity-");
        try
        {
            Streams = new(_root.FullName);
            _services = Build();
        }
        catch
        {
            _root.Delete(recursive: true);
            throw;
        }
    }

    public SyntheticPartyStreams Streams { get; private set; }

    public void Restart()
    {
        _services.Dispose();
        Streams = new(_root.FullName);
        _services = Build();
    }

    public void Dispose()
    {
        try
        {
            _services.Dispose();
        }
        finally
        {
            _root.Delete(recursive: true);
        }
    }

    public static CommandEnvelope Command(AggregateIdentity target, object body)
    {
        string id = UniqueIdHelper.GenerateSortableUniqueStringId();
        return new(id, target.TenantId, target.Domain, target.AggregateId, body.GetType().FullName!,
            JsonSerializer.SerializeToUtf8Bytes(body, body.GetType(), PartiesJsonOptions.Default), id, null, "operator", []);
    }

    // Only the simulated tenant-scoped Agents workload may obtain a provisioning proof.
    public CommandEnvelope Admit(CommandEnvelope command, string subject, string source,
        Func<IdentityAdmissionScope, IdentityAdmissionScope>? changeScope = null)
    {
        if (subject != $"agents/{command.TenantId}" || command.CommandType != typeof(ProvisionAgentParty).FullName)
        {
            return command with { UserId = subject, Extensions = [] };
        }

        var body = JsonSerializer.Deserialize<ProvisionAgentParty>(command.Payload, PartiesJsonOptions.Default)!;
        var scope = new IdentityAdmissionScope(command.TenantId, command.Domain, command.AggregateId,
            command.CommandType, command.MessageId, body.LogicalId, IdentityAdmissionProof.Digest(command.Payload));
        string proof = Sign(changeScope?.Invoke(scope) ?? scope, source);
        return command with { UserId = subject, Extensions = new() { [IdentityAdmissionProof.ExtensionKey] = proof } };
    }

    public async Task<DomainResult> DispatchAsync(CommandEnvelope command, Func<Task>? beforeAppend = null)
    {
        using IServiceScope scope = _services.CreateScope();
        var processor = scope.ServiceProvider.GetRequiredKeyedService<IAsyncDomainProcessor>("party");
        CancellationToken token = TestContext.Current.CancellationToken;
        if (command.CommandType == typeof(ProvisionAgentParty).FullName)
        {
            // Verify before loading a stream. Still exercise the processor's own refusal on denied requests.
            var authority = scope.ServiceProvider.GetRequiredService<IPartyIdentityAuthority>();
            var body = JsonSerializer.Deserialize<ProvisionAgentParty>(command.Payload, PartiesJsonOptions.Default)!;
            if (authority.Admit(command).Evidence is null || body.Identity.TenantId != command.TenantId
                || body.Identity.PartyId != command.AggregateId)
            {
                return await processor.ProcessAsync(command, null, token).ConfigureAwait(false);
            }
        }

        while (true)
        {
            EventEnvelope[] events = Streams.Read(command.AggregateIdentity);
            var state = events.Length == 0 ? null : new DomainServiceCurrentState(null, events, 0, events.Length);
            DomainResult result = await processor.ProcessAsync(command, state, token).ConfigureAwait(false);
            // EventStore persists admitted rejections too. Only no-ops leave the head unchanged.
            if (result.IsNoOp)
            {
                return result;
            }

            if (beforeAppend is not null)
            {
                await beforeAppend().ConfigureAwait(false);
                beforeAppend = null;
            }

            if (Streams.TryAppend(command, events.Length, result.Events))
            {
                return result;
            }

            // Another delivery won. Reprocess the same attempt against the committed head.
        }
    }

    public QueryEnvelope Query(AggregateIdentity target, object query, AggregateIdentity? proofTarget = null)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(query, query.GetType(), PartiesJsonOptions.Default);
        string id = UniqueIdHelper.GenerateSortableUniqueStringId();
        string operation = query.GetType().FullName!;
        proofTarget ??= target;
        var scope = new IdentityAdmissionScope(proofTarget.TenantId, proofTarget.Domain, proofTarget.AggregateId,
            operation, id, id, IdentityAdmissionProof.Digest(payload));
        return new(target.TenantId, target.Domain, target.AggregateId, operation, payload, id, "reader", target.AggregateId)
        {
            IdentityAdmissionProof = Sign(scope, "reader"),
        };
    }

    public async Task<PartyIdentityResult> CurrentAsync(QueryEnvelope query)
    {
        using IServiceScope scope = _services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<PartyIdentityQueryService>()
            .ResolveAsync(query, TestContext.Current.CancellationToken).ConfigureAwait(false);
    }

    public async Task<HumanActorBindingResult> HistoryAsync(QueryEnvelope query)
    {
        using IServiceScope scope = _services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<PartyIdentityQueryService>()
            .ResolveAtAsync(query, TestContext.Current.CancellationToken).ConfigureAwait(false);
    }

    private string Sign(IdentityAdmissionScope scope, string source)
    {
        DateTimeOffset issued = DateTimeOffset.UtcNow;
        return _signer.Sign(new(scope, source, null, null, 0, false, issued, issued.AddMinutes(2), 1));
    }

    private ServiceProvider Build()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["IdentityAdmission:VerificationKeyPem"] = _verificationKey,
            ["IdentityAdmission:AuthorityRevision"] = "1",
            ["Tenants:PubSubName"] = "pubsub",
            ["Tenants:TopicName"] = "system.tenants.events",
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Substitute.For<DaprClient>());
        services.AddParties(configuration);
        services.AddSingleton<IAuthoritativeEventStreamReader>(Streams);
        // Only synthetic plaintext event bytes enter this fixture.
        var protection = Substitute.For<IEventPayloadProtectionService>();
        protection.UnprotectEventPayloadAsync(Arg.Any<AggregateIdentity>(), Arg.Any<string>(),
            Arg.Any<byte[]>(), "json", Arg.Any<CancellationToken>())
            .Returns(call => new PayloadProtectionResult(call.Arg<byte[]>(), "json"));
        services.AddSingleton(protection);
        services.Any(d => d.ServiceType == typeof(IIdentityHistoryCustody)
            || d.ServiceType == typeof(IRetainedIdentityHistoryReader)).ShouldBeFalse();
        return services.BuildServiceProvider();
    }
}
