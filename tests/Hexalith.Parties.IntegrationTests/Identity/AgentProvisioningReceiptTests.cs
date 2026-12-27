using System.Collections.Concurrent;
using System.Text.Json;

using Hexalith.EventStore.Contracts.Commands;
using Hexalith.EventStore.Contracts.Events;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.EventStore.Contracts.Results;
using Hexalith.Parties.Client;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.Events.Rejections;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.Queries;
using Hexalith.Parties.Contracts.ValueObjects;

using Shouldly;

using static Hexalith.Parties.IntegrationTests.Identity.SyntheticIdentityHost;

namespace Hexalith.Parties.IntegrationTests.Identity;

/// <summary>Exercises the original v1 receipt independently of current eligibility and history custody.</summary>
public sealed class AgentProvisioningReceiptTests
{
    private const string Agent = "01HX0000000000000000000001";
    private static readonly AgentPartyIdentity A = new("tenant-a", Agent, "0000000000TXYDY097JGTSDVEX",
        1, "assignment-a", new string('a', 64), DateTimeOffset.UnixEpoch.AddDays(20000));
    private static readonly AgentPartyIdentity B = new("tenant-b", Agent, "0000000000T5XCJN74D4TBDG0Y",
        1, "assignment-b", new string('b', 64), DateTimeOffset.UnixEpoch.AddDays(20001));

    [Fact]
    public async Task ConcurrentDeliveryAndLostAcknowledgementPreserveTheStoredReceiptAcrossRestart()
    {
        using var host = new SyntheticIdentityHost();
        var deliveries = new ConcurrentDictionary<string, string>();
        AgentPartyIdMapping.Create(A.TenantId, Agent).ShouldBe(A.PartyId);
        AgentPartyIdMapping.Create(B.TenantId, Agent).ShouldBe(B.PartyId);
        AgentPartyIdMapping.Create(A.TenantId, "01HX0000000000000000000002").ShouldNotBe(A.PartyId);

        // A persisted rejection is a stream position, but it does not occupy the slot.
        CommandEnvelope prefix = Command(Target(B), new CreateParty
        {
            PartyId = B.PartyId,
            Type = PartyType.Organization,
            OrganizationDetails = new OrganizationDetails { LegalName = "Agent" },
        });
        (await host.DispatchAsync(prefix)).Events.Single().ShouldBeOfType<CompositeOperationConflict>();

        var issued = new Dictionary<AgentPartyIdentity, AgentPartyProvisioningResult>();
        foreach (AgentPartyIdentity intent in new[] { A, B })
        {
            AgentPartyProvisioningResult retry = await RaceAsync(host, intent, deliveries);
            issued[intent] = StoredReceipt(host, intent, inactive: false);
            retry.ShouldBe(issued[intent]);
            await AssertEligibilityAsync(host, intent, retry.ProvisioningRevision, active: true);
        }

        host.Restart();
        foreach (AgentPartyIdentity intent in new[] { A, B })
        {
            AgentPartyProvisioningResult original = issued[intent];
            StoredReceipt(host, intent, inactive: false).ShouldBe(original);
            (await ProvisionAsync(host, intent, "restarted", deliveries)).ShouldBe(original);
            DomainResult deactivated = await host.DispatchAsync(Command(Target(intent), new DeactivateParty { PartyId = intent.PartyId }));
            deactivated.Events.Single().ShouldBeOfType<PartyDeactivated>();
            (await ProvisionAsync(host, intent, "after-deactivation", deliveries)).ShouldBe(original);
            StoredReceipt(host, intent, inactive: true).ShouldBe(original);
            await AssertEligibilityAsync(host, intent, original.ProvisioningRevision + 1, active: false);

            var history = new ResolveHumanActorBindingAt(intent.TenantId, intent.PartyId, intent.CreatedAt, Agent, 1);
            HumanActorBindingResult refused = await host.HistoryAsync(host.Query(Target(intent), history));
            refused.Outcome.ShouldBe(HumanActorBindingOutcome.Unavailable);
            refused.Evidence.ShouldBeNull();
        }

        deliveries.Count.ShouldBe(8);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task GenericCreationCannotOccupyReservedStream(bool composite, bool differentPayloadId)
    {
        using var host = new SyntheticIdentityHost();
        string id = differentPayloadId ? "ordinary-party" : A.PartyId;
        var details = new OrganizationDetails { LegalName = "Agent" };
        object create = composite
            ? new CreatePartyComposite { PartyId = id, Type = PartyType.Organization, OrganizationDetails = details }
            : new CreateParty { PartyId = id, Type = PartyType.Organization, OrganizationDetails = details };

        DomainResult result = await host.DispatchAsync(Command(Target(A), create));

        result.IsRejection.ShouldBeTrue();
        if (differentPayloadId)
        {
            result.Events.Single().ShouldBeOfType<PartyCommandValidationRejected>().Failures.Single()
                .ErrorCode.ShouldBe("RouteMismatch");
        }
        else
        {
            result.Events.Single().ShouldBeOfType<CompositeOperationConflict>();
        }

        EventEnvelope rejection = host.Streams.Inspect(Target(A)).Single().Single();
        rejection.Metadata.EventTypeName.ShouldBe(result.Events.Single().GetType().FullName);
        host.Streams.Inspect(Target(B)).ShouldBeEmpty();
        host.Streams.Accesses.ShouldBe([("command", Target(A)), ("append", Target(A))]);
    }

    [Fact]
    public async Task ChangedIntentAndUnmarkedOrganizationNeverReplaceOwnership()
    {
        using var host = new SyntheticIdentityHost();
        var deliveries = new ConcurrentDictionary<string, string>();
        AgentPartyProvisioningResult receipt = await ProvisionAsync(host, A, "original", deliveries);
        receipt.ShouldBe(StoredReceipt(host, A, inactive: false));

        // Pre-existing Organization has the same label, without a provisioning marker.
        var existing = new PartyCreated
        {
            Type = PartyType.Organization,
            CreatedAt = B.CreatedAt,
            OrganizationDetails = new OrganizationDetails { LegalName = "Agent" },
        };
        host.Streams.TryAppend(Command(Target(B), new ProvisionAgentParty(B)), 0, [existing]).ShouldBeTrue();
        string original = JsonSerializer.Serialize(host.Streams.Inspect(Target(A)).Single());
        string occupiedStream = JsonSerializer.Serialize(host.Streams.Inspect(Target(B)));
        host.Restart();
        int rejectionCount = 0;

        foreach (AgentPartyIdentity changed in new[]
        {
            A with { TenantId = B.TenantId },
            A with { AgentId = "01HX0000000000000000000002" },
            A with { PartyId = B.PartyId },
            A with { ContractVersion = 2 },
            A with { LogicalId = B.LogicalId },
            A with { CreationFingerprint = B.CreationFingerprint },
            A with { CreatedAt = A.CreatedAt.AddTicks(1) },
        })
        {
            host.Streams.Accesses.Clear();
            CommandEnvelope command = Command(Target(A), new ProvisionAgentParty(changed));
            DomainResult result = await host.DispatchAsync(host.Admit(command, "agents/tenant-a", "retry"));
            result.IsRejection.ShouldBeTrue();
            result.ResultPayload.ShouldBeNull();
            if (changed.TenantId != A.TenantId || changed.PartyId != A.PartyId
                || changed.AgentId != Agent || changed.ContractVersion != 1)
            {
                // Invalid v1 mappings and versions stop at the public command validator.
                PartyValidationFailure failure = result.Events.Single().ShouldBeOfType<PartyCommandValidationRejected>()
                    .Failures.Single();
                failure.PropertyName.ShouldBe(changed.ContractVersion == 1 ? "Identity" : "Identity.ContractVersion");
            }
            else
            {
                result.Events.Single().ShouldBeOfType<AgentPartyProvisioningRejected>().ReasonCode.ShouldBe("intent-conflict");
            }

            if (changed.TenantId != A.TenantId || changed.PartyId != A.PartyId)
            {
                host.Streams.Accesses.ShouldBeEmpty();
            }
            else
            {
                host.Streams.Accesses.ShouldBe([("command", Target(A)), ("append", Target(A))]);
                rejectionCount++;
            }

            EventEnvelope[][] batches = host.Streams.Inspect(Target(A));
            batches.Length.ShouldBe(1 + rejectionCount);
            JsonSerializer.Serialize(batches[0]).ShouldBe(original);
            JsonSerializer.Serialize(host.Streams.Inspect(Target(B))).ShouldBe(occupiedStream);
        }

        host.Streams.Accesses.Clear();
        CommandEnvelope occupied = Command(Target(B), new ProvisionAgentParty(B));
        DomainResult conflict = await host.DispatchAsync(host.Admit(occupied, "agents/tenant-b", "retry"));
        conflict.Events.Single().ShouldBeOfType<AgentPartyProvisioningRejected>().ReasonCode.ShouldBe("occupied-unmarked-identity");
        conflict.ResultPayload.ShouldBeNull();
        host.Streams.Accesses.ShouldBe([("command", Target(B)), ("append", Target(B))]);
        EventEnvelope[][] occupiedBatches = host.Streams.Inspect(Target(B));
        occupiedBatches.Length.ShouldBe(2);
        Decode<PartyCreated>(occupiedBatches[0].Single()).ShouldBe(existing);
        Decode<AgentPartyProvisioningRejected>(occupiedBatches[1].Single()).ReasonCode.ShouldBe("occupied-unmarked-identity");

        string beforeRetry = Snapshot(host);
        host.Restart();
        (await ProvisionAsync(host, A, "retry", deliveries)).ShouldBe(receipt);
        Snapshot(host).ShouldBe(beforeRetry);
    }

    [Fact]
    public async Task SwappedSubjectsScopesAndProofsCannotReadOrWriteEitherStream()
    {
        using var host = new SyntheticIdentityHost();
        var deliveries = new ConcurrentDictionary<string, string>();
        foreach (AgentPartyIdentity intent in new[] { A, B })
        {
            AgentPartyProvisioningResult result = await ProvisionAsync(host, intent, "original", deliveries);
            result.ShouldBe(new(intent, 3, "original"));
        }

        string before = Snapshot(host);
        foreach (bool restart in new[] { false, true })
        {
            if (restart)
            {
                host.Restart();
            }

            host.Streams.Accesses.Clear();
            CommandEnvelope a = Command(Target(A), new ProvisionAgentParty(A));
            CommandEnvelope b = Command(Target(B), new ProvisionAgentParty(B));
            CommandEnvelope signedB = host.Admit(b, "agents/tenant-b", "provisioner");
            foreach (string subject in new[]
            {
                "agents/tenant-b", "tenant-admin/tenant-a", "tenant-member/tenant-a", "other-workload/tenant-a",
            })
            {
                CommandEnvelope refused = host.Admit(a, subject, "provisioner");
                refused.UserId.ShouldBe(subject);
                refused.Extensions!.ShouldBeEmpty();
                AssertDenied(await host.DispatchAsync(refused));
            }

            foreach (CommandEnvelope invalid in new[]
            {
                a with { Extensions = signedB.Extensions },
                host.Admit(a, "agents/tenant-a", "provisioner", scope => scope with { TenantId = B.TenantId }),
                host.Admit(a, "agents/tenant-a", "provisioner", scope => scope with { AggregateId = B.PartyId }),
                host.Admit(a, "agents/tenant-a", "provisioner", scope => scope with { MessageId = b.MessageId }),
                host.Admit(a, "agents/tenant-a", "provisioner", scope => scope with { LogicalId = B.LogicalId }),
                host.Admit(a, "agents/tenant-a", "provisioner", scope => scope with { Operation = typeof(CreateParty).FullName! }),
                host.Admit(a, "agents/tenant-a", "provisioner", scope => scope with { PayloadDigest = new string('0', 64) }),
                host.Admit(Command(Target(A), new ProvisionAgentParty(B)), "agents/tenant-a", "provisioner"),
            })
            {
                AssertDenied(await host.DispatchAsync(invalid));
            }

            var query = new ResolvePartyIdentity(A.TenantId, A.PartyId);
            foreach (var invalid in new[] { host.Query(Target(A), query, Target(B)), host.Query(Target(B), query) })
            {
                PartyIdentityResult result = await host.CurrentAsync(invalid);
                result.Outcome.ShouldBe(PartyIdentityOutcome.Unavailable);
                result.Evidence.ShouldBeNull();
            }

            host.Streams.Accesses.ShouldBeEmpty();
            Snapshot(host).ShouldBe(before);
            await AssertEligibilityAsync(host, A, 3, active: true);
            await AssertEligibilityAsync(host, B, 3, active: true);
            host.Streams.Accesses.ShouldBe([("query", Target(A)), ("query", Target(B))]);
        }
    }

    [Theory]
    [InlineData("empty")]
    [InlineData("missing-identity")]
    [InlineData("foreign-intent")]
    [InlineData("fingerprint")]
    [InlineData("created-at")]
    [InlineData("zero")]
    [InlineData("negative")]
    [InlineData("blank-source")]
    public async Task AcceptedResponseRequiresCompleteMatchingReceipt(string fault)
    {
        var valid = new AgentPartyProvisioningResult(A, 3, "original");
        object? reply = fault switch
        {
            "empty" => null,
            "missing-identity" => new { valid.ProvisioningRevision, valid.SourceId },
            "foreign-intent" => valid with { Identity = B },
            "fingerprint" => valid with { Identity = A with { CreationFingerprint = B.CreationFingerprint } },
            "created-at" => valid with { Identity = A with { CreatedAt = A.CreatedAt.AddTicks(1) } },
            "zero" => valid with { ProvisioningRevision = 0 },
            "negative" => valid with { ProvisioningRevision = -1 },
            "blank-source" => valid with { SourceId = "  " },
            _ => throw new ArgumentOutOfRangeException(nameof(fault)),
        };
        using var http = Transport(_ => Task.FromResult<JsonElement?>(reply is null ? null
            : JsonSerializer.SerializeToElement(reply, PartiesJsonOptions.Default)));
        var client = new HttpPartiesIdentityClient(http);
        PartiesClientException failure = await Should.ThrowAsync<PartiesClientException>(() =>
            client.ProvisionAgentPartyAsync(A.TenantId, new(A), TestContext.Current.CancellationToken));
        failure.Status.ShouldBe(503);
    }

    private static string Snapshot(SyntheticIdentityHost host)
        => JsonSerializer.Serialize(new[] { host.Streams.Inspect(Target(A)), host.Streams.Inspect(Target(B)) });

    private static async Task<AgentPartyProvisioningResult> RaceAsync(SyntheticIdentityHost host,
        AgentPartyIdentity intent, ConcurrentDictionary<string, string> deliveries)
    {
        // Hold one calculated append until its competitor commits and loses the reply.
        var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<AgentPartyProvisioningResult> pending = ProvisionAsync(host, intent, "competitor", deliveries, () =>
        {
            waiting.SetResult();
            return release.Task.WaitAsync(TestContext.Current.CancellationToken);
        });
        try
        {
            await waiting.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken).ConfigureAwait(false);
            await Should.ThrowAsync<HttpRequestException>(() =>
                ProvisionAsync(host, intent, "original", deliveries, loseReply: true)).ConfigureAwait(false);
            StoredReceipt(host, intent, inactive: false).SourceId.ShouldBe("original");
        }
        catch
        {
            release.TrySetResult();
            await pending.ConfigureAwait(false);
            throw;
        }

        release.SetResult();
        return await pending.ConfigureAwait(false);
    }

    private static async Task<AgentPartyProvisioningResult> ProvisionAsync(SyntheticIdentityHost host,
        AgentPartyIdentity intent, string source, ConcurrentDictionary<string, string> deliveries,
        Func<Task>? beforeAppend = null, bool loseReply = false)
    {
        using var http = Transport(async command =>
        {
            deliveries.TryAdd(command.MessageId, source).ShouldBeTrue();
            command.AggregateIdentity.ShouldBe(Target(intent));
            JsonSerializer.Deserialize<ProvisionAgentParty>(command.Payload, PartiesJsonOptions.Default)!.Identity.ShouldBe(intent);
            DomainResult result = await host.DispatchAsync(host.Admit(command, $"agents/{intent.TenantId}", source), beforeAppend)
                .ConfigureAwait(false);
            result.IsRejection.ShouldBeFalse();
            if (loseReply)
            {
                result.IsSuccess.ShouldBeTrue();
                throw new HttpRequestException("Acknowledgement lost after append.");
            }

            return JsonSerializer.Deserialize<JsonElement>(result.ResultPayload!);
        });
        return await new HttpPartiesIdentityClient(http).ProvisionAgentPartyAsync(intent.TenantId,
            new(intent), TestContext.Current.CancellationToken).ConfigureAwait(false);
    }

    private static AgentPartyProvisioningResult StoredReceipt(SyntheticIdentityHost host, AgentPartyIdentity intent, bool inactive)
    {
        EventEnvelope[][] batches = host.Streams.Inspect(Target(intent));
        int prefix = intent == B ? 1 : 0;
        batches.Length.ShouldBe(prefix + 1 + (inactive ? 1 : 0));
        if (prefix == 1)
        {
            _ = Decode<CompositeOperationConflict>(batches[0].Single());
        }

        EventEnvelope[] issued = batches[prefix];
        issued.Length.ShouldBe(3);
        PartyCreated created = Decode<PartyCreated>(issued[0]);
        created.Type.ShouldBe(PartyType.Organization);
        created.CreatedAt.ShouldBe(intent.CreatedAt);
        created.OrganizationDetails!.LegalName.ShouldBe("Agent");
        created.OrganizationDetails.IsNaturalPerson.ShouldBeFalse();
        Decode<PartyDisplayNameDerived>(issued[1]).DisplayName.ShouldBe("Agent");
        AgentPartyProvisioningResult stored = Decode<AgentPartyProvisioned>(issued[2]).Result;
        stored.Identity.ShouldBe(intent);
        stored.ProvisioningRevision.ShouldBe(issued[2].Metadata.SequenceNumber);
        stored.ProvisioningRevision.ShouldBe(prefix + 3);
        stored.SourceId.ShouldBe("original");
        if (inactive)
        {
            _ = Decode<PartyDeactivated>(batches[^1].Single());
        }

        return stored;
    }

    private static T Decode<T>(EventEnvelope item)
    {
        item.Metadata.EventTypeName.ShouldBe(typeof(T).FullName);
        return JsonSerializer.Deserialize<T>(item.Payload, PartiesJsonOptions.Default)!;
    }

    private static async Task AssertEligibilityAsync(SyntheticIdentityHost host, AgentPartyIdentity intent, long head, bool active)
    {
        var query = new ResolvePartyIdentity(intent.TenantId, intent.PartyId);
        PartyIdentityResult result = await host.CurrentAsync(host.Query(Target(intent), query)).ConfigureAwait(false);
        result.Outcome.ShouldBe(active ? PartyIdentityOutcome.Resolved : PartyIdentityOutcome.Ineligible);
        PartyIdentityEvidence evidence = result.Evidence.ShouldNotBeNull();
        evidence.TenantId.ShouldBe(intent.TenantId);
        evidence.PartyId.ShouldBe(intent.PartyId);
        evidence.Classification.ShouldBe(PartyIdentityClassification.Organization);
        evidence.SourcePosition.ShouldBe(head);
        evidence.IsActive.ShouldBe(active);
        evidence.HumanBinding.ShouldBeNull();
    }

    private static void AssertDenied(DomainResult result)
    {
        result.IsRejection.ShouldBeTrue();
        result.ResultPayload.ShouldBeNull();
        result.Events.Single().ShouldBeOfType<PartyCommandValidationRejected>().Failures.Single()
            .ErrorCode.ShouldBe("AuthorityUnavailable");
    }

    private static HttpClient Transport(Func<CommandEnvelope, Task<JsonElement?>> deliver)
        => new(new SyntheticProvisioningTransport(deliver)) { BaseAddress = new Uri("https://gateway.invalid/") };

    private static AggregateIdentity Target(AgentPartyIdentity intent) => new(intent.TenantId, "party", intent.PartyId);
}
