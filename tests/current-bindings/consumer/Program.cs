using System.Text.Json.Nodes;

using Hexalith.Agents.Identity.Tests;
using Hexalith.Parties.Client;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Contracts.Models;
using Hexalith.Parties.Contracts.ValueObjects;

const string actor = "01HX0000000000000000000001";
var clock = new ObservationClock();
var start = clock.Now;
clock.Now = start.AddTicks(1);
using var transport = new ObservationTransport();
using var http = new HttpClient(transport) { BaseAddress = new Uri(args.Single()) };
IPartiesIdentityClient client = new HttpPartiesIdentityClient(http, clock);
int checks = 0;
void Require(bool condition)
{
    if (!condition) throw new InvalidOperationException($"Failed vector {checks + 1}.");
    checks++;
}

foreach (string tenant in new[] { "tenant-a", "tenant-b" })
{
    transport.Tenant = tenant;
    foreach (bool caller in new[] { false, true })
    {
        transport.Subject = caller ? "human/" + tenant : "resolver";
        Task<CurrentPartyResult> ReadAsync() => caller
            ? client.VerifyPartyCallerAsync(tenant, new("party-1", actor, 1))
            : client.ResolvePredefinedApproverAsync(tenant, new("party-1"));
        var result = await ReadAsync();
        Require(result.Outcome == PartyIdentityOutcome.Resolved && result.Evidence is { } e
            && e.TenantId == tenant && e.PartyId == "party-1" && e.SourcePosition == 2 && e.ObservedAt == clock.Now
            && e.HumanBinding == new CurrentHumanEvidence(actor, 7, 1, start, start.AddDays(90)));
        string original = transport.Last;
        var evidence = JsonNode.Parse(original)!["payload"]!["evidence"]!.AsObject();
        Require(evidence.Select(p => p.Key).Order().SequenceEqual(new[] { "classification", "contractVersion", "humanBinding",
            "isActive", "isErasingOrErased", "isRestricted", "observationId", "observedAt", "partyId", "sourcePosition", "tenantId" }));
        Require(evidence["humanBinding"]!.AsObject().Select(p => p.Key).Order().SequenceEqual(new[]
            { "actorRevision", "authenticatedHumanActorId", "humanActorBindingVersion", "validFrom", "validUntil" }));
        async Task RefuseAsync(Func<string, string> change)
        {
            transport.Change = change;
            var denied = await ReadAsync();
            transport.Change = null;
            Require(denied is { Outcome: PartyIdentityOutcome.Unavailable, Evidence: null });
        }
        clock.ExpireOnSend = transport.Stall = true;
        Require(await ReadAsync() is { Outcome: PartyIdentityOutcome.Unavailable, Evidence: null });
        clock.ExpireOnSend = transport.Stall = false;
        DateTimeOffset sent = clock.Now;
        await RefuseAsync(s => { clock.Now = sent.AddSeconds(30); return s; });
        clock.Now = sent;
        await RefuseAsync(s =>
        {
            var node = JsonNode.Parse(s)!;
            var binding = node["payload"]!["evidence"]!["humanBinding"]!;
            clock.Now = sent.AddTicks(1);
            binding["validFrom"] = clock.Now.AddDays(-90);
            binding["validUntil"] = clock.Now;
            return node.ToJsonString();
        });
        clock.Now = sent;
        await RefuseAsync(_ => original);
        await RefuseAsync(s => s.Replace("\"isActive\":true", "\"isActive\":false,\"isActive\":true"));
        await RefuseAsync(s => s.Replace("\"isRestricted\":false,", ""));
        await RefuseAsync(s => s.Replace("\"isErasingOrErased\":false,", ""));
        await RefuseAsync(s => s.Replace("\"success\":true", "\"success\":true,\"metadata\":{\"isStale\":true}"));
        foreach (var (key, value) in new (string, object?)[]
        {
            ("tenantId", "other"), ("partyId", "other"), ("contractVersion", 2), ("classification", "human"),
            ("classification", 1), ("classification", "Unknown"), ("classification", "Organization"),
            ("isRestricted", true), ("isErasingOrErased", true), ("isActive", false), ("sourcePosition", 0),
            ("observedAt", start.AddTicks(-1)), ("observedAt", clock.Now.AddTicks(1)), ("observedAt", start.ToOffset(TimeSpan.FromHours(1))),
            ("observationId", "stale"), ("humanBinding", null), ("displayName", "withheld"),
            ("humanBinding.actorRevision", 0), ("humanBinding.authenticatedHumanActorId", "alias"),
            ("humanBinding.humanActorBindingVersion", 0), ("humanBinding.humanActorBindingVersion", 2),
            ("humanBinding.validFrom", clock.Now.AddTicks(1)), ("humanBinding.validUntil", start),
            ("humanBinding.validUntil", start.AddDays(91)), ("humanBinding.custody", "withheld")
        })
        {
            await RefuseAsync(s =>
            {
                var node = JsonNode.Parse(s)!;
                var target = node["payload"]!["evidence"]!;
                if (key.Contains('.')) target = target["humanBinding"]!;
                target[key.Split('.').Last()] = JsonValue.Create(value);
                return node.ToJsonString();
            });
        }
        if (caller)
        {
            await RefuseAsync(s => s.Replace(actor, "01HX0000000000000000000002"));
            await RefuseAsync(s => s.Replace("\"sourcePosition\":2", "\"sourcePosition\":3")
                .Replace("\"humanActorBindingVersion\":1", "\"humanActorBindingVersion\":2"));
        }
        transport.Subject = caller ? "resolver" : "human/" + tenant;
        Require(await ReadAsync() is { Outcome: PartyIdentityOutcome.Denied, Evidence: null });
    }
}
transport.Subject = "resolver";
transport.Tenant = "tenant-a";
var empty = new HashSet<string>();
var excluded = new HashSet<string> { actor };
int before = transport.Calls;
async Task<(string? Refusal, CurrentHumanEvidence? Candidate)> DecideAsync(string party, bool config,
    bool readable = true, bool conflict = false) => await PredefinedApproverExample.EvaluateAsync(client, "tenant-a",
        party, config, readable, conflict ? excluded : empty, CancellationToken.None);
Require(await DecideAsync("org", true) == ("ApproverPartyInvalid(NonHuman)", null));
Require(await DecideAsync("org", false) == (null, null));
Require(await DecideAsync("party-2", true) == ("ApproverPartyInvalid(Unavailable)", null));
Require(await DecideAsync("party-1", false, false) == (null, null));
Require(await DecideAsync("party-1", false, conflict: true) == (null, null));
Require((await DecideAsync("party-1", false)).Candidate?.AuthenticatedHumanActorId == actor);
Require(transport.Calls == before + 6);
transport.Tenant = "tenant-c";
foreach (bool caller in new[] { true, false })
{
    transport.Subject = caller ? "human/tenant-c" : "resolver";
    var result = caller
        ? await client.VerifyPartyCallerAsync(transport.Tenant, new("party-1", actor, 1))
        : await client.ResolvePredefinedApproverAsync(transport.Tenant, new("party-1"));
    Require(result is { Outcome: PartyIdentityOutcome.Unavailable, Evidence: null }
        && JsonNode.Parse(transport.Last)!["payload"]!.AsObject().Single().Key == "outcome");
}
Console.WriteLine($"{checks} current identity vectors passed");
