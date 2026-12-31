using System.Text;
using System.Text.Json;

using Hexalith.EventStore.Contracts.Identity;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Events;
using Hexalith.Parties.Contracts.ValueObjects;

using Shouldly;

namespace Hexalith.Parties.IntegrationTests.Identity;

public sealed class CurrentBindingTests
{
    private const string A = "01HX0000000000000000000001";
    private const string B = "01HX0000000000000000000002";
    private const string Policy = "party-actor-current-v1";
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch.AddDays(20000);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TwoTenantsRecoverClosedReceiptsWithoutRestoringTheFormerActor(bool encrypted)
    {
        using var host = new CurrentBindingHost(encrypted);
        foreach (string tenant in new[] { "tenant-a", "tenant-b" })
        {
            var target = new AggregateIdentity(tenant, "party", "party-1");
            host.Clock.UtcNow = Start;
            await host.SeedAsync(target);
            object[] intents =
            [
                new EstablishHumanActorBinding(tenant, "party-1", A, 7, 1, 0, Start, "01HX0000000000000000000011", Policy),
                new RebindHumanActorBinding(tenant, "party-1", B, 8, 2, 1, Start.AddDays(1), "01HX0000000000000000000012", Policy),
                new RevokeHumanActorBinding(tenant, "party-1", B, 8, 3, 2, Start.AddDays(2), "01HX0000000000000000000013", Policy),
            ];
            var receipts = new List<string>();
            for (int i = 0; i < intents.Length; i++)
            {
                host.Clock.UtcNow = Start.AddDays(i);
                var delivery = (await host.AdmitAsync(target, intents[i], "write-v1")).ShouldNotBeNull();
                string receipt = (await host.DeliverAsync(delivery)).ShouldNotBeNull($"step {i} reads {host.Streams.Accesses.Count}");
                receipts.Add(receipt);
                using JsonDocument json = JsonDocument.Parse(receipt);
                json.RootElement.GetProperty("bindingVersion").GetInt64().ShouldBe(i + 1);
                json.RootElement.GetProperty("position").GetInt64().ShouldBe(i + 2);
                var original = host.Changes(target);
                foreach (int tick in new[] { -1, 0, 1 })
                    ActiveVersion(original, host.Clock.UtcNow.AddTicks(tick)).ShouldBe(tick < 0 ? i : i == 2 ? 0 : i + 1);
                string? previous = i == 0 ? null : original[i - 1].GrantKey;
                if (previous is not null) host.Keys.Has(target, previous).ShouldBeFalse();
                host.Keys.Opens.Clear();
                host.Restart();
                (await host.EligibleAsync(target, A)).ShouldBe(i == 0);
                (await host.EligibleAsync(target, B)).ShouldBe(i == 1);
                host.Changes(target).Select(e => (e.BindingVersion, e.EffectiveAt, e.ValidUntil))
                    .ShouldBe(original.Select(e => (e.BindingVersion, e.EffectiveAt, e.ValidUntil)));
                if (previous is not null) host.Keys.Opens.ShouldNotContain(previous);
                for (int j = 0; j <= i; j++)
                {
                    (await host.HumanAsync(target, intents[j], "receipt-v1")).ShouldBe(receipts[j]);
                }

                var first = (EstablishHumanActorBinding)intents[0];
                (await host.HumanAsync(target, first with { ExpectedPartyRevision = 42 }, "receipt-v1")).ShouldBeNull();
                string observations = string.Join(" ", host.Observations);
                observations.ShouldNotContain(A);
                observations.ShouldNotContain(B);
                observations.ShouldNotContain(SyntheticBindingAuthority.Operator);
                observations.ShouldNotContain(delivery.Extensions![Hexalith.EventStore.Client.Security.IdentityAdmissionProof.ExtensionKey]);
                var stream = host.Streams.Inspect(target).SelectMany(batch => batch).ToArray();
                stream.Length.ShouldBe(i + 2);
                foreach (var item in stream.Skip(1))
                {
                    string bytes = Encoding.UTF8.GetString(item.Payload) + JsonSerializer.Serialize(item.Metadata)
                        + JsonSerializer.Serialize(item.Extensions) + receipt;
                    bytes.ShouldNotContain(SyntheticBindingAuthority.Operator);
                    bytes.ShouldNotContain("identity:admission");
                    bytes.ShouldNotContain(A);
                    bytes.ShouldNotContain(B);
                    bytes.ShouldNotContain("operatorProof");
                }
                host.Streams.Accesses.All(access => access.Target == target).ShouldBeTrue();
            }
        }
    }

    private static long ActiveVersion(CurrentHumanBindingChanged[] events, DateTimeOffset at)
        => events.Where((change, index) => change.EffectiveAt <= at && at < change.ValidUntil
            && (index == events.Length - 1 || at < events[index + 1].EffectiveAt))
            .SingleOrDefault()?.BindingVersion ?? 0;

    private static readonly AggregateIdentity Target = new("tenant-a", "party", "party-1");
    private static EstablishHumanActorBinding Establish => new("tenant-a", "party-1", A, 7, 1, 0, Start,
        "01HX0000000000000000000011", Policy);
    private static RebindHumanActorBinding Replace => new("tenant-a", "party-1", B, 8, 2, 1, Start.AddDays(1),
        "01HX0000000000000000000012", Policy);
    private static RevokeHumanActorBinding Close => new("tenant-a", "party-1", A, 7, 2, 1, Start.AddDays(1),
        "01HX0000000000000000000013", Policy);

    private static async Task<string> GrantAsync(CurrentBindingHost host)
    {
        await host.SeedAsync(Target).ConfigureAwait(false);
        var receipt = (await host.HumanAsync(Target, Establish).ConfigureAwait(false)).ShouldNotBeNull();
        host.Clock.UtcNow = Start.AddDays(1);
        return receipt;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RevokeInEitherOrderAndRecoverWithoutNewAuthority(bool disableFirst)
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        var registry = host.Authority.Registry;
        var request = Close;
        if (disableFirst)
        {
            registry[A] = registry[A] with { Active = false, Revision = 8 };
            (await host.EligibleAsync(Target, A)).ShouldBeFalse();
            (await host.HumanAsync(Target, Close)).ShouldBeNull();
            request = Close with { ActorRevision = 8 };
            (await host.HumanAsync(Target, request, "cleanup-v1")).ShouldBeNull();
            host.Authority.Cleanup = true;
            (await host.HumanAsync(Target, Replace with { ActorId = A })).ShouldBeNull();
        }
        host.LoseReply = true;
        (await host.HumanAsync(Target, request, disableFirst ? "cleanup-v1" : "write-v1")).ShouldBeNull();
        host.LoseReply = false;
        string result = host.LastCommittedReceipt.ShouldNotBeNull();
        registry[A] = registry[A] with { Active = disableFirst, Revision = disableFirst ? 9 : 8 };
        host.Restart();
        host.Authority.Cleanup = false;
        if (disableFirst)
        {
            (await host.HumanAsync(Target, request, "cleanup-receipt-v1")).ShouldBeNull();
            (await host.HumanAsync(Target, request, "receipt-v1")).ShouldBeNull();
            host.Authority.Cleanup = true;
        }
        string purpose = disableFirst ? "cleanup-receipt-v1" : "receipt-v1";
        (await host.HumanAsync(Target, request, purpose)).ShouldBe(result);
        (await host.HumanAsync(Target, request with { LogicalId = Replace.LogicalId }, purpose)).ShouldBeNull();
        var changes = host.Changes(Target);
        changes.Length.ShouldBe(2);
        changes[1].Grant.ShouldBeNull();
        changes[1].BindingVersion.ShouldBe(2);
        changes[1].EffectiveAt.ShouldBe(Close.EffectiveAt);
        var outcome = host.Keys.InspectReceipt(Target, changes[1]);
        outcome.GrantRevision.ShouldBe(7);
        outcome.ObservedRevision.ShouldBe(disableFirst ? 8 : 7);
        outcome.Disabled.ShouldBe(disableFirst);
        foreach (int tick in new[] { -1, 0, 1 })
            ActiveVersion(changes, Close.EffectiveAt.AddTicks(tick)).ShouldBe(tick < 0 ? 1 : 0);
        host.Keys.Grants(Target).ShouldBe(0);
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
    }

    [Fact]
    public async Task RenewalExpiryAndGapUseExclusiveUtcBoundaries()
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        var end = Start.AddDays(90);
        host.Clock.UtcNow = end.AddTicks(-1);
        (await host.EligibleAsync(Target, A)).ShouldBeTrue();
        var renewal = Replace with { ActorId = A, ActorRevision = 7, EffectiveAt = host.Clock.UtcNow };
        (await host.HumanAsync(Target, renewal)).ShouldNotBeNull();
        var changes = host.Changes(Target);
        changes[0].ValidUntil.ShouldBe(end);
        changes[1].EffectiveAt.ShouldBe(end.AddTicks(-1));
        var expiry = end.AddDays(90).AddTicks(-1);
        changes[1].ValidUntil.ShouldBe(expiry);
        host.Clock.UtcNow = expiry.AddTicks(-1);
        (await host.EligibleAsync(Target, A)).ShouldBeTrue();
        host.Clock.UtcNow = expiry;
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
        host.Keys.Sweep();
        host.Keys.Grants(Target).ShouldBe(0);
        host.Clock.UtcNow = expiry.AddTicks(1);
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
        (await host.HumanAsync(Target, renewal with { EffectiveAt = host.Clock.UtcNow })).ShouldBeNull();
        host.Clock.UtcNow = expiry.AddDays(2);
        var fresh = Establish with { LogicalId = Close.LogicalId, EffectiveAt = host.Clock.UtcNow,
            ExpectedBindingVersion = 2, ExpectedPartyRevision = 3 };
        (await host.HumanAsync(Target, fresh)).ShouldNotBeNull();
        host.Changes(Target)[2].BindingVersion.ShouldBe(3);
        host.Changes(Target)[2].EffectiveAt.ShouldBe(expiry.AddDays(2));
        host.Restart();
        var update = new UpdatePersonDetails { PartyId = Target.AggregateId, PersonDetails = new() { FirstName = "Demo", LastName = "Test" } };
        (await host.OrdinaryAsync(Target, update)).IsSuccess.ShouldBeTrue();
        (await host.EligibleAsync(Target, A)).ShouldBeTrue();
    }

    [Theory]
    [InlineData("erasure")]
    [InlineData("before-save")]
    [InlineData("during-stage")]
    [InlineData("after-validation")]
    [InlineData("expired-proof")]
    [InlineData("expired-term")]
    [InlineData("rollback")]
    [InlineData("canceled")]
    [InlineData("head")]
    [InlineData("append")]
    public async Task InvalidationBeforeCommitCannotRetireTheLiveGrant(string fault)
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        using var cancellation = new CancellationTokenSource();
        host.Token = cancellation.Token;
        if (fault == "expired-term") host.Clock.UtcNow = Start.AddDays(90).AddTicks(-1);
        async Task Invalidate()
        {
            switch (fault)
            {
                case "erasure":
                    (await host.OrdinaryAsync(Target, new EraseParty { TenantId = Target.TenantId, PartyId = Target.AggregateId })
                        .ConfigureAwait(false)).IsSuccess.ShouldBeTrue();
                    break;
                case "before-save": host.Authority.Membership = false; break;
                case "during-stage": host.Authority.Administrator = false; break;
                case "after-validation": host.Authority.Registry[B] = new(B, 9, false, "source"); break;
                case "expired-proof": host.Clock.UtcNow = host.Clock.UtcNow.AddSeconds(30); break;
                case "expired-term": host.Clock.UtcNow = Start.AddDays(90); break;
                case "rollback": host.Clock.UtcNow = Start; break;
                case "canceled": await cancellation.CancelAsync().ConfigureAwait(false); break;
                case "head": (await host.OrdinaryAsync(Target, new DeactivateParty { PartyId = "party-1" }).ConfigureAwait(false)).IsSuccess.ShouldBeTrue(); break;
                case "append": host.FailAppend = true; break;
            }
        }

        if (fault == "during-stage") host.Keys.DuringStage = Invalidate;
        else if (fault == "after-validation") host.AfterValidation = Invalidate;
        else host.BeforeCommit = Invalidate;
        Task<string?> attempt = host.HumanAsync(Target, Replace with { EffectiveAt = host.Clock.UtcNow });
        if (fault == "canceled") await Should.ThrowAsync<OperationCanceledException>(() => attempt);
        else (await attempt.ConfigureAwait(true)).ShouldBeNull();
        host.Changes(Target).Length.ShouldBe(1);
        host.Keys.Grants(Target).ShouldBe(1);
        host.Keys.Has(Target, host.Changes(Target)[0].GrantKey!).ShouldBeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConcurrentCandidatesAtOneHeadHaveOneWinner(bool competingRevoke)
    {
        using var host = new CurrentBindingHost();
        string first = await GrantAsync(host);
        var paused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        host.BeforeCommit = () => { paused.SetResult(); return resume.Task; };
        object other = competingRevoke ? Close : Replace with { LogicalId = Close.LogicalId, ActorId = A, ActorRevision = 7 };
        Task<string?> delayed = host.HumanAsync(Target, other);
        await paused.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        host.BeforeCommit = null;
        string? winner;
        try { winner = await host.HumanAsync(Target, Replace); }
        finally { resume.SetResult(); }
        (await delayed.ConfigureAwait(true)).ShouldBeNull();
        winner.ShouldNotBeNull();
        host.Restart();
        (await host.HumanAsync(Target, other, "receipt-v1")).ShouldBeNull();
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBe(first);
        (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldBe(winner);
        host.Changes(Target).Length.ShouldBe(2);
        host.Keys.Grants(Target).ShouldBe(1);
        (await host.EligibleAsync(Target, B)).ShouldBeTrue();
    }

    [Fact]
    public async Task LostReplyReactivationAliasChangeAndLateCleanupNeverReopenAnActor()
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        host.Authority.Cleanup = true;
        var registry = host.Authority.Registry;
        (await host.EligibleAsync(Target, A, () => registry[A] = new(A, 8, false, "source"))).ShouldBeFalse();
        var delivery = (await host.AdmitAsync(Target, Close with { ActorRevision = 8 }, "cleanup-v1")).ShouldNotBeNull();
        registry[A] = new(A, 9, true, "source");
        (await host.DeliverAsync(delivery)).ShouldBeNull();
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
        registry[A] = new(A, 10, true, "alias");
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
        registry[B] = new(B, 9, false, "source");
        (await host.HumanAsync(Target, Close with { ActorId = B, ActorRevision = 9 }, "cleanup-v1")).ShouldBeNull();
        host.LoseReply = true;
        host.Keys.DelayRetirement = true;
        var close = Close with { ActorRevision = 10 };
        (await host.HumanAsync(Target, close)).ShouldBeNull();
        host.Restart();
        host.LoseReply = false;
        (await host.HumanAsync(Target, close, "receipt-v1")).ShouldNotBeNull();
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
        host.Keys.DelayRetirement = false;
        host.Keys.Sweep();
        host.Keys.Grants(Target).ShouldBe(0);
        host.Changes(Target).Length.ShouldBe(2);
    }

    [Fact]
    public async Task FailClosedAcrossRestoreTamperMissingKeyAndDegradedAuthority()
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        var old = host.Streams.Read(Target);
        (await host.HumanAsync(Target, Replace)).ShouldNotBeNull();
        host.Restart();
        host.OverrideRead = _ => old;
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBeNull();
        host.OverrideRead = source => [source[0], source[2]];
        (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldBeNull();
        host.OverrideRead = source =>
        {
            var change = host.Changes(Target)[0];
            change.Receipt[0] ^= 1;
            source[1] = new(source[1].Metadata, JsonSerializer.SerializeToUtf8Bytes(change), source[1].Extensions);
            return source;
        };
        (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldBeNull();
        host.OverrideRead = null;
        host.Keys.Available = false;
        (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldBeNull();
        host.Keys.Available = true;
        host.Keys.Retire(Target, host.Changes(Target)[1].GrantKey!);
        (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldBeNull();
        host.Keys.Grants(Target).ShouldBe(0);
    }

    [Fact]
    public async Task WrongTenantAuthorityAndSubstitutedProofFailBeforePartyAccess()
    {
        using var host = new CurrentBindingHost();
        var foreign = new AggregateIdentity("tenant-b", "party", "party-1");
        await host.SeedAsync(Target);
        await host.SeedAsync(foreign);
        foreach (bool restart in new[] { false, true })
        {
            if (restart) host.Restart();
            host.Streams.Accesses.Clear();
            var valid = (await host.AdmitAsync(Target, Establish, "write-v1")).ShouldNotBeNull();
            var other = (await host.AdmitAsync(foreign, Establish with { TenantId = "tenant-b" }, "write-v1")).ShouldNotBeNull();
            using var otherRequest = JsonDocument.Parse(other.Payload);
            host.SubstituteOperatorProof = otherRequest.RootElement.GetProperty("operatorProof").GetString();
            (await host.HumanAsync(Target, Establish)).ShouldBeNull();
            host.SubstituteOperatorProof = null;
            (await host.DeliverAsync(other with { Extensions = valid.Extensions })).ShouldBeNull();
            (await host.DeliverAsync(valid with { TenantId = "tenant-b" })).ShouldBeNull();
            (await host.DeliverAsync(valid with { Payload = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(valid.Payload)
                .Replace("write-v1", "receipt-v1", StringComparison.Ordinal)) })).ShouldBeNull();
            (await host.DeliverAsync(valid with { AggregateId = "party-2" })).ShouldBeNull();
            (await host.DeliverAsync(valid with { Payload = other.Payload })).ShouldBeNull();
            host.Subject = "admin/tenant-b";
            (await host.HumanAsync(Target, Establish)).ShouldBeNull();
            host.Subject = null;
            foreach (var workload in new[] { "reader", "provisioner", "role-only" })
            {
                host.Workload = workload;
                (await host.HumanAsync(Target, Establish)).ShouldBeNull();
                host.Authority.Registry[A] = new(A, 8, false, "disabled");
                (await host.HumanAsync(Target, Close with { ActorRevision = 8 }, "cleanup-v1")).ShouldBeNull();
                host.Authority.Registry[A] = new(A, 7, true, "source");
            }
            host.Workload = null;
            foreach (var gap in new[] { "tenants", "global-administrators" })
            {
                host.Authority.Gap = gap;
                (await host.HumanAsync(Target, Establish)).ShouldBeNull();
            }
            host.Authority.Gap = null;
            host.Streams.Accesses.ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ErasureCancellationAndProfilePrerequisiteSurviveRestart(bool encrypted)
    {
        using var host = new CurrentBindingHost(encrypted);
        var first = await GrantAsync(host);
        var erase = new EraseParty { TenantId = "tenant-a", PartyId = "party-1" };
        var update = new UpdatePersonDetails { PartyId = "party-1", PersonDetails = new() { FirstName = "Demo", LastName = "Test" } };
        (await host.OrdinaryAsync(Target, update)).IsSuccess.ShouldBeTrue();
        (await host.OrdinaryAsync(Target, erase)).IsSuccess.ShouldBeTrue();
        host.Restart();
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBeNull();
        (await host.OrdinaryAsync(Target, new CancelPartyErasure { TenantId = "tenant-a", PartyId = "party-1" })).IsSuccess.ShouldBeTrue();
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBe(first);
        var requested = (ErasePartyRequested)(await host.OrdinaryAsync(Target, erase)).Events.Single();
        var begin = new BeginPartyErasure { TenantId = "tenant-a", PartyId = "party-1", ExpectedRequestedAt = requested.RequestedAt,
            GracePeriodEndsAt = requested.RequestedAt, StartedAt = requested.RequestedAt };
        (await host.OrdinaryAsync(Target, begin)).IsSuccess.ShouldBe(encrypted);
        if (!encrypted) return;
        await CurrentReadTests.DeniedAsync(host);
        var deleted = new MarkPartyEncryptionKeyDeleted { TenantId = "tenant-a", PartyId = "party-1", DeletedAt = requested.RequestedAt };
        host.Keys.DelayRetirement = true;
        host.Keys.Destroy(Target).ShouldBeFalse();
        (await host.OrdinaryAsync(Target, deleted)).IsRejection.ShouldBeTrue();
        host.Keys.DelayRetirement = false;
        host.Keys.Destroy(Target).ShouldBeTrue();
        host.Restart();
        (await host.OrdinaryAsync(Target, deleted)).IsSuccess.ShouldBeTrue();
        await host.DeleteProfileAsync(Target);
        host.Restart();
        (await host.OrdinaryAsync(Target, new MarkErasureVerified { TenantId = "tenant-a", PartyId = "party-1",
            VerifiedAt = requested.RequestedAt, VerificationReportId = "synthetic" })).IsSuccess.ShouldBeTrue();
        (await host.OrdinaryAsync(Target, new CompletePartyErasure { TenantId = "tenant-a", PartyId = "party-1",
            ErasedAt = requested.RequestedAt })).IsSuccess.ShouldBeTrue();
        host.Restart();
        await CurrentReadTests.DeniedAsync(host);
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBeNull();
    }

    [Theory]
    [InlineData("membership")]
    [InlineData("administrator")]
    [InlineData("role")]
    [InlineData("expiry")]
    [InlineData("operator")]
    [InlineData("erasure")]
    public async Task RecheckBeforeReceiptRelease(string change)
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        host.BeforeRelease = async () =>
        {
            if (change == "erasure")
            {
                var erasure = new EraseParty { TenantId = Target.TenantId, PartyId = Target.AggregateId };
                (await host.OrdinaryAsync(Target, erasure).ConfigureAwait(false)).IsSuccess.ShouldBeTrue();
            }
            if (change == "membership") host.Authority.Membership = false;
            if (change == "administrator") host.Authority.Administrator = false;
            if (change == "role") host.Authority.Permission = false;
            if (change == "expiry") host.Clock.UtcNow = host.Clock.UtcNow.AddSeconds(30);
            if (change == "operator") host.Authority.Registry[SyntheticBindingAuthority.Operator] =
                new(SyntheticBindingAuthority.Operator, 6, false, "disabled");
        };
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBeNull();
        host.Changes(Target).Length.ShouldBe(1);
    }

    [Fact]
    public async Task DenyConflictsAndNewGrantsAfterDeactivationButPreserveExactReceipt()
    {
        using var host = new CurrentBindingHost();
        string first = await GrantAsync(host);
        (await host.HumanAsync(Target, Replace with { ExpectedPartyRevision = 1 })).ShouldBeNull();
        (await host.HumanAsync(Target, Replace with { ExpectedBindingVersion = 2 })).ShouldBeNull();
        (await host.HumanAsync(Target, Replace with { EffectiveAt = Start })).ShouldBeNull();
        (await host.HumanAsync(Target, Replace with { EffectiveAt = Replace.EffectiveAt.AddTicks(1) })).ShouldBeNull();
        (await host.HumanAsync(Target, Replace with { LogicalId = Establish.LogicalId })).ShouldBeNull();
        (await host.HumanAsync(Target, Establish with { ActorId = B, ActorRevision = 8 }, "receipt-v1")).ShouldBeNull();
        (await host.HumanAsync(Target, Establish with { ExpectedBindingVersion = 1 }, "receipt-v1")).ShouldBeNull();
        (await host.HumanAsync(Target, Establish with { ExpectedPartyRevision = 2 }, "receipt-v1")).ShouldBeNull();
        (await host.HumanAsync(Target, Establish with { ActorRevision = 6 }, "receipt-v1")).ShouldBeNull();
        (await host.OrdinaryAsync(Target, new DeactivateParty { PartyId = "party-1" })).IsSuccess.ShouldBeTrue();
        (await host.HumanAsync(Target, Close with { ExpectedPartyRevision = 3 })).ShouldBeNull();
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBe(first);
        host.Changes(Target).Length.ShouldBe(1);
    }

    [Fact]
    public async Task MissingAuthorityRestrictedOrNonPersonAndProductionDeny()
    {
        using var host = new CurrentBindingHost();
        await host.SeedAsync(Target);
        host.Restart(development: false);
        (await host.HumanAsync(Target, Establish)).ShouldBeNull();
        host.Restart();
        var registry = host.Authority.Registry;
        registry.Remove(A);
        (await host.HumanAsync(Target, Establish)).ShouldBeNull();
        registry[A] = new(B, 7, true, "wrong-id");
        (await host.HumanAsync(Target, Establish)).ShouldBeNull();
        registry[A] = new(A, 6, true, "regressed");
        (await host.HumanAsync(Target, Establish)).ShouldBeNull();
        registry[A] = new(A, 7, true, "current");
        (await host.OrdinaryAsync(Target, new RestrictProcessing { TenantId = Target.TenantId, PartyId = Target.AggregateId,
            Reason = "test", ActorUserId = "operator" })).IsSuccess.ShouldBeTrue();
        (await host.HumanAsync(Target, Establish with { ExpectedPartyRevision = 2 })).ShouldBeNull();
        var org = new AggregateIdentity("tenant-b", "party", "party-1");
        await host.SeedAsync(org, PartyType.Organization);
        (await host.HumanAsync(org, Establish with { TenantId = org.TenantId })).ShouldBeNull();
        host.Changes(Target).ShouldBeEmpty();
        host.Changes(org).ShouldBeEmpty();
    }

    [Fact]
    public async Task CancellationDoesNotExtendAGrantAndExpiredRebindCannotRestoreIt()
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        (await host.OrdinaryAsync(Target, new EraseParty { TenantId = Target.TenantId, PartyId = Target.AggregateId })).IsSuccess.ShouldBeTrue();
        host.Clock.UtcNow = Start.AddDays(90);
        (await host.OrdinaryAsync(Target, new CancelPartyErasure { TenantId = Target.TenantId, PartyId = Target.AggregateId })).IsSuccess.ShouldBeTrue();
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
        (await host.HumanAsync(Target, Close with { EffectiveAt = host.Clock.UtcNow, ExpectedPartyRevision = 4 })).ShouldBeNull();
        host.Clock.UtcNow = DateTimeOffset.MaxValue.AddDays(-1);
        (await host.HumanAsync(Target, Establish with { LogicalId = Close.LogicalId, ExpectedBindingVersion = 1,
            ExpectedPartyRevision = 4, EffectiveAt = host.Clock.UtcNow })).ShouldBeNull();
        host.Changes(Target).Length.ShouldBe(1);
    }

    [Theory]
    [InlineData("release")]
    [InlineData("receipt")]
    [InlineData("replace")]
    [InlineData("rollback")]
    [InlineData("outage")]
    [InlineData("corrupt-seal")]
    [InlineData("regression")]
    [InlineData("collision")]
    [InlineData("eligible")]
    public async Task RecheckCustodyAndExactPrefixThroughRelease(string fault)
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        string key = host.Changes(Target).Single().GrantKey!;
        switch (fault)
        {
            case "eligible":
                (await host.EligibleAsync(Target, A, () => host.Keys.Retire(Target, key))).ShouldBeFalse();
                return;
            case "rollback":
                (await host.EligibleAsync(Target, A, () => host.Clock.UtcNow = Start)).ShouldBeFalse();
                return;
            case "corrupt-seal":
                host.Keys.CorruptSeal = true;
                (await host.HumanAsync(Target, Replace)).ShouldBeNull();
                host.Changes(Target).Length.ShouldBe(1);
                (await host.EligibleAsync(Target, A)).ShouldBeTrue();
                return;
            case "outage":
                host.BeforeCommit = () => { host.Keys.Available = false; return Task.CompletedTask; };
                (await host.HumanAsync(Target, Replace)).ShouldBeNull();
                host.Keys.Available = true;
                host.Restart();
                host.Keys.Sweep();
                host.Keys.Grants(Target).ShouldBe(1);
                host.Keys.Has(Target, key).ShouldBeTrue();
                return;
            case "collision":
                (await host.HumanAsync(Target, Replace with { LogicalId = B })).ShouldBeNull();
                return;
            case "regression":
                host.Authority.Registry[A] = host.Authority.Registry[A] with { Revision = 6 };
                (await host.HumanAsync(Target, Replace with { ActorId = A, ActorRevision = 6 })).ShouldBeNull();
                return;
        }

        host.BeforeRelease = () =>
        {
            if (fault == "replace") host.OverrideRead = stream => [stream[0], stream[0]];
            else host.Keys.Retire(Target, fault == "receipt" ? "receipt" : key);
            return Task.CompletedTask;
        };
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBeNull();
    }

    [Fact]
    public async Task ConcurrentRedeliveryDoesNotDeleteTheFirstAttempt()
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        var delivery = (await host.AdmitAsync(Target, Replace, "write-v1")).ShouldNotBeNull();
        var paused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        host.BeforeCommit = () => { paused.SetResult(); return resume.Task; };
        Task<string?> pending = host.DeliverAsync(delivery);
        await paused.Task.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        host.BeforeCommit = null;
        string? other = await host.DeliverAsync(delivery);
        resume.SetResult();
        var results = new[] { other, await pending.ConfigureAwait(true) };
        results.Count(r => r is not null).ShouldBe(1);
        host.Keys.Grants(Target).ShouldBe(1);
        (await host.EligibleAsync(Target, B)).ShouldBeTrue();
    }

    [Fact]
    public async Task LostRebindReplyRequiresTheSameAuthorizedWriterAndOperator()
    {
        using var host = new CurrentBindingHost();
        string first = await GrantAsync(host);
        host.LoseReply = true;
        (await host.HumanAsync(Target, Replace)).ShouldBeNull();
        host.LoseReply = false;
        host.Restart();
        host.Workload = SyntheticBindingAuthority.SecondWriter;
        var otherWriter = (await host.AdmitAsync(Target, Replace, "receipt-v1")).ShouldNotBeNull();
        (await host.DeliverAsync(otherWriter)).ShouldBeNull();
        host.Workload = null;
        host.OperatorId = SyntheticBindingAuthority.SecondOperator;
        var otherOperator = (await host.AdmitAsync(Target, Replace, "receipt-v1")).ShouldNotBeNull();
        (await host.DeliverAsync(otherOperator)).ShouldBeNull();
        host.OperatorId = SyntheticBindingAuthority.Operator;
        var recovered = (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldNotBeNull();
        recovered.ShouldBe(host.LastCommittedReceipt);
        (await host.HumanAsync(Target, Replace, "write-v1")).ShouldBe(recovered);
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBe(first);
        (await host.EligibleAsync(Target, B)).ShouldBeTrue();
        host.Keys.Grants(Target).ShouldBe(1);
        host.Changes(Target).Length.ShouldBe(2);
    }

    [Fact]
    public async Task CurrentStateCannotBecomeHistoryOrAnUnverifiedSnapshot()
    {
        using var host = new CurrentBindingHost();
        await host.SeedAsync(Target);
        var original = (await host.Streams.ReadAsync(Target, TestContext.Current.CancellationToken)).Stream!;
        Hexalith.Parties.Queries.PartyIdentitySourceFold.Fold(original).HasBeenCreated.ShouldBeTrue();
        (await host.HumanAsync(Target, Establish)).ShouldNotBeNull();
        host.Restart();
        (await host.EligibleAsync(Target, A)).ShouldBeTrue();
        await host.AssertHistoryUnavailableAsync(Target, A);
        await host.AssertSnapshotRefusalAsync(Target);
        var current = (await host.Streams.ReadAsync(Target, TestContext.Current.CancellationToken)).Stream!;
        Should.Throw<InvalidOperationException>(() => Hexalith.Parties.Queries.PartyIdentitySourceFold.Fold(current));
        host.Restart(development: false);
        (await host.OrdinaryAsync(Target, new DeactivateParty { PartyId = Target.AggregateId })).IsRejection.ShouldBeTrue();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task VerifiedCurrentFoldRejectsLegacyInEitherOrder(bool legacyFirst)
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        var source = (await host.Streams.ReadAsync(Target, TestContext.Current.CancellationToken)).Stream!;
        var legacy = new HumanActorBindingEstablished(new(new(Target.TenantId, Target.AggregateId, A, 1, 7,
            Start, Start.AddDays(365), "writer", "operator",
            new("legacy", "party-actor-history-v1", Start.AddDays(365), 1, "custody", true, true, true)),
            "logical", "digest"), Start, 0);
        var previous = source.Events[1] with { EventTypeName = typeof(HumanActorBindingEstablished).FullName!,
            Payload = JsonSerializer.SerializeToUtf8Bytes(legacy, Hexalith.Parties.Contracts.PartiesJsonOptions.Default) };
        var current = source.Events[1];
        var readable = source with { Events = [source.Events[0], previous] };
        var token = TestContext.Current.CancellationToken;
        Hexalith.Parties.Queries.PartyIdentitySourceFold.Fold(readable).HumanBindingVersion.ShouldBe(1);
        var change = host.Changes(Target).Single() with { Position = 3 };
        var mixed = source with { Head = 3, Events = legacyFirst
            ? [source.Events[0], previous, current with { SequenceNumber = 3,
                Payload = JsonSerializer.SerializeToUtf8Bytes(change, Hexalith.Parties.Contracts.PartiesJsonOptions.Default) }]
            : [source.Events[0], current, previous with { SequenceNumber = 3 }] };
        if (legacyFirst)
            Should.Throw<InvalidOperationException>(() => Hexalith.Parties.Queries.PartyIdentitySourceFold.Fold(mixed, token, true));
        else
            Should.Throw<System.Reflection.TargetInvocationException>(() =>
                Hexalith.Parties.Queries.PartyIdentitySourceFold.Fold(mixed, token, true))
                .InnerException.ShouldBeOfType<InvalidOperationException>();
    }

    [Fact]
    public async Task ReactivationDuringCleanupPreventsCommit()
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        host.Authority.Registry[A] = new(A, 8, false, "disabled");
        host.Authority.Cleanup = true;
        host.BeforeCommit = () =>
        {
            host.Authority.Registry[A] = new(A, 9, true, "reactivated");
            return Task.CompletedTask;
        };
        (await host.HumanAsync(Target, Close with { ActorRevision = 8 }, "cleanup-v1")).ShouldBeNull();
        host.Changes(Target).Length.ShouldBe(1);
        (await host.EligibleAsync(Target, A)).ShouldBeFalse();
    }

    [Fact]
    public async Task InterruptedReconciliationRecognizesTheCommittedSuccessor()
    {
        using var host = new CurrentBindingHost();
        await GrantAsync(host);
        host.BeforeRelease = () => { host.Keys.Available = false; return Task.CompletedTask; };
        (await host.HumanAsync(Target, Replace)).ShouldBeNull();
        host.Keys.Available = true;
        host.BeforeRelease = null;
        host.Restart();
        host.Keys.Grants(Target).ShouldBe(1);
        (await host.EligibleAsync(Target, B)).ShouldBeTrue();
        (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldNotBeNull();
        host.Changes(Target).Length.ShouldBe(2);
    }

    [Fact]
    public async Task ReadInterruptionAfterAtomicRenamePreservesTheWinner()
    {
        using var host = new CurrentBindingHost();
        string first = await GrantAsync(host);
        host.Streams.FailReadsAfterAppend = true;
        (await host.HumanAsync(Target, Replace)).ShouldBeNull();
        host.Restart();
        var changes = host.Changes(Target);
        host.Keys.Has(Target, changes[1].GrantKey!).ShouldBeTrue();
        (await host.EligibleAsync(Target, B)).ShouldBeTrue();
        (await host.HumanAsync(Target, Establish, "receipt-v1")).ShouldBe(first);
        (await host.HumanAsync(Target, Replace, "receipt-v1")).ShouldNotBeNull();
        host.Keys.Grants(Target).ShouldBe(1);
    }

    [Fact]
    public async Task ForeignCiphertextKeyOrPositionNeverEntersTheVerifiedFold()
    {
        using var host = new CurrentBindingHost();
        var foreign = new AggregateIdentity("tenant-b", Target.Domain, Target.AggregateId);
        await host.SeedAsync(Target);
        await host.SeedAsync(foreign);
        (await host.HumanAsync(Target, Establish)).ShouldNotBeNull();
        (await host.HumanAsync(foreign, Establish with { TenantId = foreign.TenantId })).ShouldNotBeNull();
        host.Restart();
        var here = host.Changes(Target).Single();
        var there = host.Changes(foreign).Single();
        foreach (var substituted in new[] { there, here with { GrantKey = there.GrantKey }, here with { Grant = there.Grant },
            here with { Position = 3 }, here with { Receipt = there.Receipt }, here with { Format = 2 } })
        {
            var events = host.Streams.Read(Target);
            events[1] = new(events[1].Metadata, JsonSerializer.SerializeToUtf8Bytes(substituted,
                Hexalith.Parties.Contracts.PartiesJsonOptions.Default), null);
            var lifecycle = new Hexalith.Parties.Domain.CurrentBindingLifecycle(host.Keys, host.Clock);
            Should.Throw<InvalidOperationException>(() => lifecycle.Replay(Target, new(null, events, 0, events.Length),
                TestContext.Current.CancellationToken));
        }
        host.Streams.Accesses.All(a => a.Target == Target).ShouldBeTrue();
        host.Keys.Opens.ShouldBeEmpty();
        host.Changes(Target).Length.ShouldBe(1);
        host.Changes(foreign).Length.ShouldBe(1);
    }
}
