using System.Globalization;
using System.Security.Claims;
using System.Text.Json;

using Dapr.Actors;
using Dapr.Actors.Client;

using Hexalith.EventStore.Authentication;
using Hexalith.EventStore.ServiceDefaults.Authentication;
using static Hexalith.EventStore.ServiceDefaults.Authentication.EventStoreWorkloadAuthenticationDefaults;
using Hexalith.EventStore.Authorization;
using Hexalith.EventStore.Client.Security;
using Hexalith.EventStore.Contracts.Queries;
using Hexalith.EventStore.Contracts.Security;
using Hexalith.EventStore.Server.Actors;
using Hexalith.EventStore.Server.Identity;
using Hexalith.Parties.Contracts;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.Queries;
using Hexalith.Parties.Domain;
using Hexalith.Parties.Authorization;
using Hexalith.EventStore.Contracts.Identity;
using Hexalith.Platform.Identity;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using NSubstitute;

namespace Hexalith.Parties.IntegrationTests.Identity;

internal sealed partial class CurrentBindingHost
{
    internal TimeSpan ReadTimeout
    {
        get => _services.GetRequiredService<IOptionsMonitor<PartyIdentityOptions>>().CurrentValue.QueryTimeout;
        set => _services.GetRequiredService<IOptionsMonitor<PartyIdentityOptions>>().CurrentValue.QueryTimeout = value;
    }

    internal async Task AppendOverlappingGrantAsync(AggregateIdentity target)
    {
        var next = Changes(target).Single() with { Position = 3, BindingVersion = 2,
            GrantKey = await Keys.StageAsync(target, "overlap", Token).ConfigureAwait(false) };
        byte[] auth = Keys.Authenticate(target, JsonSerializer.SerializeToUtf8Bytes(
            new { facts = CurrentBindingLifecycle.Facts(next), next.Grant, next.Receipt }));
        var change = next with { Authentication = auth };
        var command = SyntheticIdentityHost.Command(target, change);
        if (!Streams.TryAppend(command, 2, [change], prepareCommit: source => Keys.PrepareCommit(target, change, source)))
            throw new InvalidOperationException();
    }
    internal Func<Task>? DuringRegistry { get; set; }
    internal Func<byte[], byte[]>? ChangeRequest { get; set; }
    internal Func<byte[], byte[]>? ChangeObservation { get; set; }
    internal Func<string, string>? ChangeProof { get; set; }
    internal JsonElement LastReadPayload { get; private set; }
    internal string? Confirmation { get; set; }
    internal string? ReplayConfirmation { get; set; }
    internal string? BoundParty { get; set; }
    internal string? GrantedOperation { get; set; }
    internal int Lifetime { get; set; } = 120;
    internal Action<PlatformIdentityOptions>? ConfigureTrust { get; set; }
    internal Claim? ExtraClaim { get; set; }
    internal bool InjectClaim { get; set; }
    internal int RegistryCalls { get; private set; }

    internal async Task<byte[]> QueryAsync(string subject, string tenant, byte[] request, string correlation, CancellationToken ct)
    {
        var options = Options.Create(new PlatformIdentityOptions { AuthorityRevision = 1, ApproverResolver = "resolver",
            CallerScheme = "subject", TrustedIssuers = ["issuer"], RegistryServiceSourceId = "registry" });
        ConfigureTrust?.Invoke(options.Value);
        var registry = Substitute.For<IIdentityActorRegistryActor>();
        registry.ReadAsync(Arg.Any<string>(), false, Arg.Any<string>(), Arg.Any<string>()).Returns(async call =>
        {
            RegistryCalls++;
            var actor = Authority.Registry.GetValueOrDefault(call.ArgAt<string>(0));
            if (DuringRegistry is not null) await DuringRegistry().ConfigureAwait(false);
            return actor;
        });
        var proxies = Substitute.For<IActorProxyFactory>();
        proxies.CreateActorProxy<IIdentityActorRegistryActor>(Arg.Any<ActorId>(), IdentityActorRegistryActor.ActorTypeName).Returns(registry);
        var signer = Signer(_gateway);
        var verifier = _services.GetRequiredService<IIdentityAdmissionProof>();
        var gateway = new PlatformIdentityGatewayAdmission(options, signer, new(proxies, signer, options, Clock),
            new ClaimsTenantValidator(), new ClaimsRbacValidator(), Clock, new(verifier, options));
        bool caller = subject.StartsWith("human/", StringComparison.Ordinal);
        string expiry = Clock.UtcNow.AddSeconds(Lifetime).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        ClaimsPrincipal principal;
        if (caller)
        {
            principal = new(new ClaimsIdentity([new Claim(PartiesClaimTypes.EventStoreTenant, tenant),
                new Claim("eventstore:domain", "party"), new Claim("eventstore:permission", "query:read"),
                new Claim(PartiesClaimTypes.Subject, subject), new Claim("iss", "issuer"), new Claim("exp", expiry)], "subject"));
        }
        else
        {
            using var doc = JsonDocument.Parse(request);
            string party = BoundParty ?? doc.RootElement.GetProperty("aggregateId").GetString()!;
            var validated = new ClaimsPrincipal(new ClaimsIdentity([
                new Claim(CallerClaimType, subject), new Claim("exp", expiry),
                new Claim("iat", Clock.UtcNow.AddSeconds(-5).ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
                new Claim(OperationClaimType, GrantedOperation ?? typeof(Hexalith.Parties.Contracts.Queries.ResolvePredefinedApprover).FullName!),
                new Claim(TenantBindingClaimType, tenant), new Claim(DomainBindingClaimType, "party"),
                new Claim(BindingClaimPrefix + "party", party), new Claim(RouteCatalogSurfacePolicy.ClaimType, "service")], "verified"));
            principal = WorkloadAssertionEvaluator.Evaluate(validated, DaprInternalAuthenticationOptions.SchemeName,
                new(), [subject], subject, Clock.UtcNow, TimeSpan.Zero).Principal ?? throw new InvalidOperationException();
        }
        if (ExtraClaim is not null) principal.Identities.Single().AddClaim(ExtraClaim);
        if (InjectClaim) principal.Identities.Single().AddClaim(new(PartiesClaimTypes.Subject, "hint"));
        using var services = _services.CreateScope();
        var reader = services.ServiceProvider.GetRequiredService<CurrentPartyIdentityReader>();
        var dispatch = new CurrentIdentityReadDispatch(verifier, Clock, ReadTimeout);
        var response = await dispatch.ExecuteAsync(ChangeRequest?.Invoke(request) ?? request, correlation, _fence,
            async (scope, bytes, token) =>
            {
                var initial = await gateway.AdmitReadAsync(principal, scope, bytes, Authority, token).ConfigureAwait(false);
                if (initial is not { } grant) return null;
                if (AfterValidation is not null) await AfterValidation().ConfigureAwait(false);
                async Task<string?> ConfirmAsync(byte[] observation, CancellationToken cancellation)
                {
                    Confirmation = await grant.Confirm(ChangeObservation?.Invoke(observation) ?? observation, cancellation).ConfigureAwait(false);
                    if (BeforeRelease is not null) await BeforeRelease().ConfigureAwait(false);
                    return ReplayConfirmation ?? Confirmation;
                }
                return (grant.Scope, ChangeProof?.Invoke(grant.Proof) ?? grant.Proof, grant.Current, ConfirmAsync);
            },
            target => OverrideRead?.Invoke(Streams.Read(target)) ?? Streams.Read(target), Keys.ConfirmSource, reader.SelectAsync, ct)
            .ConfigureAwait(false);
        LastReadPayload = response.Payload;
        return JsonSerializer.SerializeToUtf8Bytes(response, PartiesJsonOptions.Default);
    }
}
