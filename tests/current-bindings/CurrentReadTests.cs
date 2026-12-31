using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using Hexalith.Parties.Client;
using Hexalith.Parties.Contracts.Commands;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.ValueObjects;
using Hexalith.EventStore.Contracts.Identity;

using Shouldly;

using static Hexalith.Parties.IntegrationTests.Identity.SyntheticBindingAuthority;

namespace Hexalith.Parties.IntegrationTests.Identity;

public sealed class CurrentReadTests
{
    internal static readonly AggregateIdentity Target = new("tenant-a", "party", "party-1");
    private const string Policy = "party-actor-current-v1";
    internal static async Task SeedAsync(CurrentBindingHost host, string tenant = "tenant-a")
    {
        await host.SeedAsync(new(tenant, "party", "party-1")).ConfigureAwait(false);
        (await host.HumanAsync(new(tenant, "party", "party-1"), new EstablishHumanActorBinding(tenant, "party-1",
            First, 7, 1, 0, host.Clock.UtcNow, "01HX0000000000000000000011", Policy)).ConfigureAwait(false)).ShouldNotBeNull();
    }

    private static async Task<CurrentPartyResult> ReadAsync(CurrentBindingHost host, bool caller,
        string tenant = "tenant-a", string? subject = null, string party = "party-1", string actor = First, long version = 1)
    {
        using var http = new HttpClient(new ReadTransport(host, subject ?? (caller ? "human/" + tenant : "resolver"), tenant))
            { BaseAddress = new Uri("https://synthetic.invalid/") };
        var client = new HttpPartiesIdentityClient(http, host.Clock);
        return caller ? await client.VerifyPartyCallerAsync(tenant, new(party, actor, version), host.Token).ConfigureAwait(false)
            : await client.ResolvePredefinedApproverAsync(tenant, new(party), host.Token).ConfigureAwait(false);
    }

    internal static async Task DeniedAsync(CurrentBindingHost host)
    {
        foreach (bool caller in new[] { true, false })
        {
            var result = await ReadAsync(host, caller).ConfigureAwait(false);
            result.Outcome.ShouldNotBe(PartyIdentityOutcome.Resolved);
            result.Evidence.ShouldBeNull();
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IsolateExactCallersAndDedicatedCandidatesAcrossRestartAndRevocation(bool encrypted)
    {
        using var host = new CurrentBindingHost(encrypted);
        string[] tenants = ["tenant-a", "tenant-b"];
        foreach (string tenant in tenants) await SeedAsync(host, tenant);
        foreach (bool restart in new[] { false, true })
        {
            if (restart) host.Restart();
            foreach (string tenant in tenants)
            {
                var target = new AggregateIdentity(tenant, "party", "party-1");
                byte[] original = JsonSerializer.SerializeToUtf8Bytes(host.Streams.Inspect(target));
                host.Streams.Accesses.Clear();
                (await ReadAsync(host, true, tenant, "human/" + tenants.Single(t => t != tenant))).Evidence.ShouldBeNull();
                (await ReadAsync(host, true, tenant, actor: Second)).Evidence.ShouldBeNull();
                (await ReadAsync(host, true, tenant, version: 2)).Evidence.ShouldBeNull();
                (await ReadAsync(host, true, tenant, "resolver")).Evidence.ShouldBeNull();
                (await ReadAsync(host, false, tenant, "human/" + tenant)).Evidence.ShouldBeNull();
                (await ReadAsync(host, false, tenant, "identity-writer")).Evidence.ShouldBeNull();
                (await ReadAsync(host, false, tenant, party: "party-2")).Evidence.ShouldBeNull();
                host.Authority.CandidatePermission = false;
                (await ReadAsync(host, false, tenant)).Outcome.ShouldBe(PartyIdentityOutcome.Denied);
                host.Authority.CandidatePermission = true;
                host.InjectClaim = true;
                foreach (bool caller in new[] { true, false }) (await ReadAsync(host, caller, tenant)).Evidence.ShouldBeNull();
                host.InjectClaim = false;
                host.Streams.Accesses.ShouldBeEmpty();
                var verified = (await ReadAsync(host, true, tenant)).Evidence.ShouldNotBeNull();
                var candidate = (await ReadAsync(host, false, tenant)).Evidence.ShouldNotBeNull();
                verified.ObservationId.ShouldNotBe(candidate.ObservationId);
                verified.ShouldBe(candidate with { ObservationId = verified.ObservationId });
                verified.HumanBinding.ShouldBe(new CurrentHumanEvidence(First, 7, 1, host.Clock.UtcNow, host.Clock.UtcNow.AddDays(90)));
                verified.SourcePosition.ShouldBe(2);
                host.Streams.Accesses.ShouldNotBeEmpty();
                host.Streams.Accesses.All(a => a.Target == target && a.Operation != "append").ShouldBeTrue();
                JsonSerializer.SerializeToUtf8Bytes(host.Streams.Inspect(target)).ShouldBe(original);
                await host.AssertHistoryUnavailableAsync(target, First);
            }
        }
        host.Clock.UtcNow = host.Clock.UtcNow.AddDays(1);
        (await host.HumanAsync(Target, new RevokeHumanActorBinding("tenant-a", "party-1", First, 7, 2, 1,
            host.Clock.UtcNow, "01HX0000000000000000000012", Policy))).ShouldNotBeNull();
        host.Restart();
        await DeniedAsync(host);
        (await ReadAsync(host, false, "tenant-b")).Evidence.ShouldNotBeNull();
    }

    [Fact]
    public async Task RequireDirectActiveCallerAndExactlyBoundWorkload()
    {
        using var host = new CurrentBindingHost();
        await SeedAsync(host);
        host.Streams.Accesses.Clear();
        host.ExtraClaim = new("act", "delegated");
        (await ReadAsync(host, true)).Evidence.ShouldBeNull();
        host.ExtraClaim = new("nbf", host.Clock.UtcNow.AddSeconds(1).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture));
        (await ReadAsync(host, true)).Evidence.ShouldBeNull();
        host.ExtraClaim = null;
        host.BoundParty = "party-2";
        (await ReadAsync(host, false)).Evidence.ShouldBeNull();
        host.BoundParty = null;
        host.GrantedOperation = "ResolvePartyIdentity";
        (await ReadAsync(host, false)).Evidence.ShouldBeNull();
        host.GrantedOperation = null;
        host.Lifetime = 0;
        await DeniedAsync(host);
        host.Streams.Accesses.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RefuseOrdinaryServiceReaderOverlapThroughRelease(bool caller)
    {
        using var host = new CurrentBindingHost();
        await SeedAsync(host);
        host.Streams.Accesses.Clear();
        host.ConfigureTrust = trust =>
        {
            if (caller)
            {
                trust.ReaderSources = ["service"];
                trust.JwtReaders = [new() { SourceId = "service", Subject = "human/tenant-a", Issuer = "issuer",
                    ClientId = "client", AuthenticationType = "subject" }];
                host.ExtraClaim = new("azp", "client");
            }
            else
            {
                host.BeforeRelease = () =>
                {
                    trust.ReaderSources = ["resolver"];
                    return Task.CompletedTask;
                };
            }
        };
        (await ReadAsync(host, caller)).Evidence.ShouldBeNull();
        if (caller) host.Streams.Accesses.ShouldBeEmpty();
        else host.RegistryCalls.ShouldBe(1);
    }

    [Fact]
    public async Task NoHintsOrProofSubstitutionBeforeSourceAccess()
    {
        using var host = new CurrentBindingHost();
        await SeedAsync(host);
        host.Streams.Accesses.Clear();
        foreach (string key in new[] { "actorId", "expectedActorId", "authenticatedHumanActorId", "alias", "claim", "label",
            "humanActorBindingVersion", "PartyId", "partyId" })
        {
            host.ChangeRequest = bytes => Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes)
                .Replace("\"payload\":{", "\"payload\":{\"" + key + "\":\"party-1\",", StringComparison.Ordinal));
            (await ReadAsync(host, false)).Evidence.ShouldBeNull();
        }
        host.ChangeRequest = bytes => Change(bytes, "tenant", "tenant-b");
        await DeniedAsync(host);
        host.ChangeRequest = null;
        string? saved = null;
        host.ChangeProof = proof => { saved ??= proof; return saved + "bad"; };
        await DeniedAsync(host);
        host.ChangeProof = _ => saved!;
        (await ReadAsync(host, false, "tenant-b")).Evidence.ShouldBeNull();
        host.Streams.Accesses.ShouldBeEmpty();
        host.RegistryCalls.ShouldBe(0);
    }

    private static byte[] Change(byte[] bytes, string field, string value)
    {
        var node = JsonNode.Parse(bytes)!;
        node[field] = value;
        return JsonSerializer.SerializeToUtf8Bytes(node);
    }

    public static TheoryData<string, bool> RefusalCases()
    {
        var cases = new TheoryData<string, bool>();
        foreach (string change in new[] { "alias", "tenant", "permission", "disable", "revision", "expired",
            "regress", "source", "custody", "proof", "missing", "wrong-actor", "inactive", "restricted",
            "erasing", "production", "gap", "stale", "late", "assertion-expired", "binding-proof", "overlap",
            "ambiguous", "disabled-before-cleanup", "regressed-revision", "unbound", "unknown", "changed-mapping" })
        {
            cases.Add(change, true);
            cases.Add(change, false);
        }
        return cases;
    }

    [Theory]
    [MemberData(nameof(RefusalCases))]
    public async Task NoEvidenceOnUncertaintyOrAuthorityChange(string change, bool caller)
    {
        using var host = new CurrentBindingHost();
        if (change == "unbound") await host.SeedAsync(Target);
        else if (change != "unknown") await SeedAsync(host);
        var at = host.Clock.UtcNow;
        if (change == "expired") host.Clock.UtcNow = at.AddDays(90).AddTicks(-1);
        if (change == "disabled-before-cleanup") host.Authority.Registry[First] = new(First, 8, false, "source");
        if (change == "regressed-revision") host.Authority.Registry[First] = new(First, 6, true, "source");
        if (change == "assertion-expired") host.Lifetime = 2;
        if (change == "changed-mapping") host.DuringRegistry = () =>
        {
            host.Authority.AliasGeneration++;
            return Task.CompletedTask;
        };
        if (change == "ambiguous") host.OverrideRead = source => [.. source, source[^1]];
        if (change == "overlap") await host.AppendOverlappingGrantAsync(Target);
        if (change == "binding-proof") host.ChangeObservation = bytes =>
        {
            var value = JsonNode.Parse(bytes)!;
            value["humanBinding"]!["humanActorBindingVersion"] = 2;
            return JsonSerializer.SerializeToUtf8Bytes(value);
        };
        if (change == "missing") host.Authority.Registry.Remove(First);
        if (change == "wrong-actor") host.Authority.Registry[First] = new(Second, 7, true, "source");
        if (change == "inactive") (await host.OrdinaryAsync(Target, new DeactivateParty { PartyId = "party-1" })).IsSuccess.ShouldBeTrue();
        if (change == "restricted") (await host.OrdinaryAsync(Target, new RestrictProcessing
            { TenantId = "tenant-a", PartyId = "party-1", Reason = "test", ActorUserId = "operator" })).IsSuccess.ShouldBeTrue();
        if (change == "erasing") (await host.OrdinaryAsync(Target, new EraseParty { TenantId = "tenant-a", PartyId = "party-1" })).IsSuccess.ShouldBeTrue();
        if (change == "production") host.Restart(false);
        if (change == "gap") host.Authority.Gap = "tenants";
        if (change == "stale") host.OverrideRead = events => events[..1];
        if (change == "proof") host.ChangeObservation = bytes => Change(bytes, "observationId", Second);
        int pauses = 0;
        host.BeforeRelease = () =>
        {
            pauses++;
            switch (change)
            {
                case "alias": host.Authority.AliasGeneration++; break;
                case "tenant": host.Authority.ReadMember = false; break;
                case "permission": host.Authority.Permission = false; break;
                case "disable": host.Authority.Registry[First] = new(First, 8, false, "source"); break;
                case "revision": host.Authority.Registry[First] = new(First, 8, true, "source"); break;
                case "expired": host.Clock.UtcNow = at.AddDays(90); break;
                case "regress": host.Clock.UtcNow = at.AddTicks(-1); break;
                case "assertion-expired": host.Clock.UtcNow = at.AddSeconds(2); break;
                case "late": host.Clock.UtcNow = host.Clock.UtcNow.AddSeconds(30); break;
                case "source": host.OverrideRead = events => [events[0], events[0]]; break;
                case "custody": host.Keys.Available = false; break;
            }
            return Task.CompletedTask;
        };
        var original = JsonSerializer.SerializeToUtf8Bytes(host.Streams.Inspect(Target));
        var result = await ReadAsync(host, caller);
        result.Evidence.ShouldBeNull();
        result.Outcome.ShouldNotBe(PartyIdentityOutcome.Resolved);
        host.LastReadPayload.EnumerateObject().Single().Name.ShouldBe("outcome");
        host.LastReadPayload.GetProperty("outcome").GetString().ShouldBe(result.Outcome.ToString());
        if (change is "alias" or "tenant" or "permission" or "disable" or "revision" or "expired" or "regress"
            or "source" or "custody" or "late" or "assertion-expired") pauses.ShouldBe(1);
        JsonSerializer.SerializeToUtf8Bytes(host.Streams.Inspect(Target)).ShouldBe(original);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplayAndRebindingDuringRegistryReadRequireFreshResolution(bool caller)
    {
        using var host = new CurrentBindingHost();
        await SeedAsync(host);
        (await ReadAsync(host, false)).Evidence.ShouldNotBeNull();
        host.ReplayConfirmation = host.Confirmation.ShouldNotBeNull();
        await DeniedAsync(host);
        host.ReplayConfirmation = null;
        host.DuringRegistry = async () =>
        {
            host.DuringRegistry = null;
            host.Clock.UtcNow = host.Clock.UtcNow.AddTicks(1);
            (await host.HumanAsync(Target, new RebindHumanActorBinding("tenant-a", "party-1", Second, 8, 2, 1,
                host.Clock.UtcNow, "01HX0000000000000000000012", Policy)).ConfigureAwait(false)).ShouldNotBeNull();
        };
        (await ReadAsync(host, caller)).Evidence.ShouldBeNull();
        host.LastReadPayload.EnumerateObject().Single().Name.ShouldBe("outcome");
        (await ReadAsync(host, true)).Evidence.ShouldBeNull();
        (await ReadAsync(host, false)).Evidence.ShouldNotBeNull().HumanBinding.ShouldNotBeNull().AuthenticatedHumanActorId.ShouldBe(Second);
        host.Authority.Version = 2;
        host.Authority.MappedActor = Second;
        (await ReadAsync(host, true, actor: Second, version: 2)).Evidence.ShouldNotBeNull();
    }

    [Fact]
    public async Task WholeReadBudgetCoversNonCooperativeConfirmation()
    {
        using var host = new CurrentBindingHost();
        await SeedAsync(host);
        host.ReadTimeout = TimeSpan.FromMilliseconds(300);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        host.BeforeRelease = async () =>
        {
            entered.SetResult();
            await release.Task.ConfigureAwait(false);
            finished.SetResult();
        };
        var pending = ReadAsync(host, false);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(2), host.Token);
            (await pending.WaitAsync(TimeSpan.FromSeconds(2), host.Token)).Evidence.ShouldBeNull();
        }
        finally
        {
            release.SetResult();
            if (entered.Task.IsCompleted) await finished.Task.WaitAsync(host.Token);
            await pending.ConfigureAwait(true);
        }
    }

    [Fact]
    public async Task CancellationDuringConfirmationPropagates()
    {
        using var host = new CurrentBindingHost();
        await SeedAsync(host);
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(host.Token);
        host.Token = cancel.Token;
        host.DuringRegistry = cancel.CancelAsync;
        await Should.ThrowAsync<OperationCanceledException>(() => ReadAsync(host, false));
    }
}
