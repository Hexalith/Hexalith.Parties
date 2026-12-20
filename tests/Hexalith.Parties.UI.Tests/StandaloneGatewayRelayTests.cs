using System.Globalization;
using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.Parties.Client;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Client.AdminPortal;
using Hexalith.Parties.ConsumerPortal.Services;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.UI.Components;
using Hexalith.Parties.UI.Extensions;
using Hexalith.Parties.UI.Services;
using Hexalith.Parties.UI.Status;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using NSubstitute;

using Shouldly;

namespace Hexalith.Parties.UI.Tests;

public sealed class StandaloneGatewayRelayTests
{
    private const string Marker = "synthetic-oidc-marker";
    private readonly ManualTimeProvider _clock = new();
    private readonly RelayGateway _gateway = new();
    private readonly ILogger _log = Substitute.For<ILogger>();

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task OptionalConfiguration_BootsWithScopeValidation(bool authentication, bool gateway)
    {
        await using var host = Host(authentication, gateway);
        Should.Throw<InvalidOperationException>(() => host.Services.GetRequiredService<ISelfScopedPartiesClient>());
        await using var scope = host.Services.CreateAsyncScope();
        (scope.ServiceProvider.GetService<IPartiesQueryClient>() is not null).ShouldBe(gateway);
        if (gateway)
        {
            await AssertSignInAsync(() => scope.ServiceProvider.GetRequiredService<IPartiesQueryClient>()
                .GetPartyAsync("party-a", CancellationToken.None));
            _gateway.Requests.ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task OverlappingCircuits_RelayOnlyTheirOwnCredentialsEvenWithStaleHttpContext()
    {
        await using var host = Host();
        (ClaimsPrincipal first, _) = await SignInAsync(host, "a");
        (ClaimsPrincipal second, _) = await SignInAsync(host, "b");
        var both = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _gateway.OnQueryAsync = () =>
        {
            if (_gateway.Requests.Count == 2)
            {
                both.TrySetResult();
            }

            return both.Task.WaitAsync(TimeSpan.FromSeconds(10));
        };

        await Task.WhenAll(RunAsync(first, second, "party-a", 45), RunAsync(second, first, "party-b", 10));

        AssertSafeLogs();
        _gateway.Requests.Count.ShouldBe(8);
        _gateway.Requests.ShouldAllBe(request => request.Tenant == "test-tenant");
        foreach (string user in new[] { "a", "b" })
        {
            var sent = _gateway.Requests.Where(request => request.Party == $"party-{user}").ToArray();
            sent.Select(request => request.Operation).ShouldBe(["PartyDetail", "UpdatePartyComposite", "GetParty", "EraseParty"]);
            sent.ShouldAllBe(request => request.Authorization == $"Bearer {Marker}-{user}");
        }

        async Task RunAsync(ClaimsPrincipal current, ClaimsPrincipal stale, string expected, long age)
        {
            using var scope = host.Services.CreateScope();
            IServiceProvider services = scope.ServiceProvider;
            services.GetRequiredService<IHttpContextAccessor>().HttpContext = new DefaultHttpContext { User = stale };
            SetPrincipal(services, current);
            var handler = services.GetServices<CircuitHandler>().OfType<FrontComposerCircuitServicesHandler>().Single();
            var run = handler.CreateInboundActivityHandler(async _ =>
            {
                var profile = services.GetRequiredService<IConsumerProfileDataClient>();
                (await profile.GetMyPartyAsync().ConfigureAwait(false)).Id.ShouldBe(expected);
                var state = services.GetRequiredService<IDegradedStateAccessor>();
                state.StatusKind.ShouldBe(StatusKind.Degraded);
                state.StaleDataAgeSeconds.ShouldBe(age);
                var edit = services.GetRequiredService<IConsumerProfileEditClient>();
                (await edit.UpdateMyProfileAsync(Update()).ConfigureAwait(false)).Outcome.ShouldBe(ConsumerProfileUpdateOutcome.Accepted);
                state.StaleDataAgeSeconds.ShouldBe(age);
                var privacy = services.GetRequiredService<ISelfScopedPartiesClient>();
                (await privacy.GetMyConsentAsync().ConfigureAwait(false)).ShouldBeEmpty();
                state.StaleDataAgeSeconds.ShouldBe(77);
                (await privacy.RequestMyErasureAsync().ConfigureAwait(false)).Outcome.ShouldBe(AdminPortalGdprOutcome.Accepted);
                state.StaleDataAgeSeconds.ShouldBe(77);
            });
            await run(null!).ConfigureAwait(false);
            services.GetRequiredService<CircuitServicesAccessor>().Services.ShouldBeNull();
        }
    }

    [Theory]
    [InlineData(5, null)]
    [InlineData(1, 1)]
    public async Task ExpiryOnSameClients_DeniesReadsAndWritesBeforeTransport(int elapsedMinutes, int? ticketMinutes)
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a", ticketMinutes: ticketMinutes);
        await using var scope = host.Services.CreateAsyncScope();
        IServiceProvider services = scope.ServiceProvider;
        ActivateCircuit(services, principal);
        var read = services.GetRequiredService<IConsumerProfileDataClient>();
        var edit = services.GetRequiredService<IConsumerProfileEditClient>();
        (await read.GetMyPartyAsync()).Id.ShouldBe("party-a");
        (await edit.UpdateMyProfileAsync(Update())).Outcome.ShouldBe(ConsumerProfileUpdateOutcome.Accepted);
        _clock.Advance(TimeSpan.FromMinutes(elapsedMinutes));

        int challenges = 0;
        services.GetRequiredService<GatewaySignIn>().Required += () =>
        {
            challenges++;
            return Task.CompletedTask;
        };
        await AssertSignInAsync(() => read.GetMyPartyAsync());
        await AssertSignInAsync(() => edit.UpdateMyProfileAsync(Update()));
        (await services.GetRequiredService<IConsumerPrivacyErasureClient>().RequestMyErasureAsync())
            .Outcome.ShouldBe(ConsumerPrivacyErasureOutcome.AuthenticationRequired);
        await AssertSignInAsync(() => services.GetRequiredService<IPartiesQueryClient>().GetPartyAsync(
            "party-a",
            CancellationToken.None,
            (request, _) =>
            {
                request.Headers.Authorization = new("Bearer", "stale-header");
                return ValueTask.CompletedTask;
            }));
        challenges.ShouldBe(4);
        _gateway.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task MismatchedSessionSubject_DeniesOtherConsumersRecord()
    {
        await using var host = Host();
        (ClaimsPrincipal first, _) = await SignInAsync(host, "a");
        (ClaimsPrincipal second, _) = await SignInAsync(host, "b");
        var identity = (ClaimsIdentity)second.Identity!;
        identity.RemoveClaim(identity.FindFirst(FrontComposerTokenSession.ClaimType)!);
        identity.AddClaim(first.FindFirst(FrontComposerTokenSession.ClaimType)!);
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, second);
        var client = scope.ServiceProvider.GetRequiredService<ISelfScopedPartiesClient>();
        await AssertSignInAsync(() => client.GetMyPartyAsync());
        await AssertSignInAsync(() => client.UpdateMyProfileAsync(new SelfScopedProfileUpdateRequest()));
        _gateway.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task GatewayDenial_ChallengesOnlyOnUnauthorizedAndNeverEchoesAuthorization()
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a");
        await using var scope = host.Services.CreateAsyncScope();
        IServiceProvider services = scope.ServiceProvider;
        ActivateCircuit(services, principal);
        int challenges = 0;
        services.GetRequiredService<GatewaySignIn>().Required += () =>
        {
            challenges++;
            return Task.CompletedTask;
        };
        var client = services.GetRequiredService<ISelfScopedPartiesClient>();
        _gateway.Status = HttpStatusCode.Forbidden;
        var denied = await Should.ThrowAsync<PartiesClientException>(() => client.GetMyPartyAsync());
        StatusPresentation.FromClientException(denied).ShouldBe(StatusKind.Forbidden);
        var deniedWrite = await Should.ThrowAsync<PartiesClientException>(() =>
            services.GetRequiredService<IConsumerProfileEditClient>().UpdateMyProfileAsync(Update()));
        StatusPresentation.FromClientException(deniedWrite).ShouldBe(StatusKind.Forbidden);
        AssertSafe(denied.ToString() + denied.Title + deniedWrite + deniedWrite.Title);
        challenges.ShouldBe(0);
        _gateway.Status = HttpStatusCode.Unauthorized;
        await AssertSignInAsync(() => client.GetMyPartyAsync());
        await AssertSignInAsync(() => services.GetRequiredService<IConsumerProfileEditClient>().UpdateMyProfileAsync(Update()));
        (await services.GetRequiredService<IConsumerPrivacyErasureClient>().RequestMyErasureAsync())
            .Outcome.ShouldBe(ConsumerPrivacyErasureOutcome.AuthenticationRequired);
        (await services.GetRequiredService<IConsumerConsentClient>().WithdrawMyConsentAsync(new("consent-1")))
            .Outcome.ShouldBe(ConsumerConsentOperationOutcome.Forbidden);
        challenges.ShouldBe(4);
        _gateway.Requests.Count.ShouldBe(6);
        _gateway.Requests.ShouldAllBe(request => request.Authorization == $"Bearer {Marker}-a");
        AssertSafeLogs();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ServerRendering_UsesProtectedTicketAndPreservesLocalReturnUrl(bool expire)
    {
        await using var host = Host();
        (_, string cookie) = await SignInAsync(host, "a");
        using var browser = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        browser.DefaultRequestHeaders.Add("Cookie", cookie);
        const string url = "/me?partyId=party-b&tab=info";
        using HttpResponseMessage success = await browser.GetAsync(url);
        string markup = await success.Content.ReadAsStringAsync();
        success.StatusCode.ShouldBe(HttpStatusCode.OK);
        markup.ShouldContain("Profile party-a");
        markup.ShouldNotContain("Profile party-b");
        AssertSafe(markup + success.Headers);
        _gateway.Requests.Single().Authorization.ShouldBe($"Bearer {Marker}-a");

        if (expire)
        {
            _clock.Advance(TimeSpan.FromMinutes(5));
        }
        else
        {
            _gateway.Status = HttpStatusCode.Unauthorized;
        }

        using HttpResponseMessage challenge = await browser.GetAsync(url);
        AssertSafe(await challenge.Content.ReadAsStringAsync() + challenge.Headers);
        challenge.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        challenge.Headers.Location!.PathAndQuery.ShouldBe("/authentication/challenge?returnUrl=" + Uri.EscapeDataString(url));
        _gateway.Requests.Count.ShouldBe(expire ? 1 : 2);
        string marker = challenge.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("parties-sign-in-retry=", StringComparison.Ordinal));
        marker.ShouldContain("HttpOnly", Case.Insensitive);
        marker.ShouldContain("path=/me", Case.Insensitive);
        marker.ShouldContain("max-age=60", Case.Insensitive);

        // A fresh cookie from the IdP still receives a 401. A second redirect would loop.
        (_, string renewed) = await SignInAsync(host, "a");
        _gateway.Status = HttpStatusCode.Unauthorized;
        browser.DefaultRequestHeaders.Remove("Cookie");
        browser.DefaultRequestHeaders.Add("Cookie", renewed);
        using HttpResponseMessage repeated = await browser.GetAsync(url);
        repeated.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        repeated.Headers.Location.ShouldBeNull();
        repeated.Headers.GetValues("Content-Security-Policy").ShouldContain("script-src 'none'");
        AssertSafe(await repeated.Content.ReadAsStringAsync() + repeated.Headers);
        AssertSafeLogs();
    }

    [Fact]
    public async Task AliasOnlyTenant_IsNormalizedBeforeTokenCapture()
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a", tenantClaim: "tenant_id");
        principal.TryGetTenantId().Value.ShouldBe("test-tenant");
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        (await scope.ServiceProvider.GetRequiredService<ISelfScopedPartiesClient>().GetMyPartyAsync()).Id.ShouldBe("party-a");
        _gateway.Requests.Single().Authorization.ShouldBe($"Bearer {Marker}-a");
        _gateway.Requests.Single().Tenant.ShouldBe("test-tenant");
    }

    [Fact]
    public async Task DifferentConfiguredTenant_RefusesReadAndSaveBeforeTransport()
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a", tenant: "other-tenant");
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        var client = scope.ServiceProvider.GetRequiredService<ISelfScopedPartiesClient>();
        (await Should.ThrowAsync<PartiesClientException>(() => client.GetMyPartyAsync())).Status.ShouldBe(403);
        (await Should.ThrowAsync<PartiesClientException>(() => client.UpdateMyProfileAsync(new()))).Status.ShouldBe(403);
        _gateway.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task RetryAfterPrincipalChange_NeverResendsFirstUsersPayload()
    {
        await using var host = Host();
        (ClaimsPrincipal first, _) = await SignInAsync(host, "a");
        (ClaimsPrincipal second, _) = await SignInAsync(host, "b");
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, first);
        _gateway.OnSend = () =>
        {
            SetPrincipal(scope.ServiceProvider, second);
            _gateway.Status = _gateway.Requests.Count == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK;
        };
        var client = scope.ServiceProvider.GetRequiredService<IConsumerProfileEditClient>();
        (await Should.ThrowAsync<PartiesClientException>(() => client.UpdateMyProfileAsync(Update()))).Status.ShouldBe(403);
        _gateway.Requests.Single().Party.ShouldBe("party-a");
        _gateway.Requests.Single().Authorization.ShouldBe($"Bearer {Marker}-a");
        AssertSafeLogs();
    }

    [Fact]
    public async Task LateCancellation_AbandonsChallenge()
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a");
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        using var cancellation = new CancellationTokenSource();
        _gateway.Status = HttpStatusCode.Unauthorized;
        _gateway.OnSend = cancellation.Cancel;
        bool challenged = false;
        scope.ServiceProvider.GetRequiredService<GatewaySignIn>().Required += () =>
        {
            challenged = true;
            return Task.CompletedTask;
        };
        var client = scope.ServiceProvider.GetRequiredService<IConsumerProfileDataClient>();
        await Should.ThrowAsync<OperationCanceledException>(() => client.GetMyPartyAsync(cancellation.Token));
        _gateway.Requests.Count.ShouldBe(1);
        challenged.ShouldBeFalse();
    }

    [Fact]
    public async Task InteractiveExpiredSave_ForceLoadsChallengeWithCurrentLocalUrl()
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a");
        await using var scope = host.Services.CreateAsyncScope();
        IServiceProvider services = scope.ServiceProvider;
        ActivateCircuit(services, principal);
        using var context = new BunitContext();
        context.Services.AddSingleton(services.GetRequiredService<AuthenticationStateProvider>());
        context.Services.AddSingleton(services.GetRequiredService<GatewaySignIn>());
        context.ComponentFactories.AddStub<Router>();
        var nav = context.Services.GetRequiredService<NavigationManager>().ShouldBeOfType<BunitNavigationManager>();
        const string url = "/me/edit?section=name&locale=en";
        nav.NavigateTo(url);
        _ = context.Render<Routes>();
        _clock.Advance(TimeSpan.FromMinutes(5));
        await AssertSignInAsync(() => services.GetRequiredService<IConsumerProfileEditClient>().UpdateMyProfileAsync(Update()));
        nav.History.First().Options.ForceLoad.ShouldBeTrue();
        nav.Uri.ShouldEndWith("/authentication/challenge?returnUrl=" + Uri.EscapeDataString(url));
        _gateway.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task ServerRendering_ForbiddenIsNotChallengedAndDoesNotReflectCredentials()
    {
        await using var host = Host();
        (_, string cookie) = await SignInAsync(host, "a");
        using var browser = host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        browser.DefaultRequestHeaders.Add("Cookie", cookie);
        _gateway.Status = HttpStatusCode.Forbidden;
        using var response = await browser.GetAsync("/me");
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Location.ShouldBeNull();
        string markup = await response.Content.ReadAsStringAsync();
        markup.ShouldContain("role=\"alert\"");
        AssertSafe(markup + response.Headers);
        _gateway.Requests.Single().Authorization.ShouldBe($"Bearer {Marker}-a");
        AssertSafeLogs();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EmbeddedRegistration_PreservesExplicitCredentialsAndOptionalRelay(bool relay)
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a");
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTransient(_ => host.Services.GetRequiredService<FrontComposerGatewayAuthorizationHandler>());
        services.AddHexalithPartiesUiModule(host.Services.GetRequiredService<IConfiguration>(), relay);
        services.AddHttpClient(nameof(IPartiesQueryClient)).ConfigurePrimaryHttpMessageHandler(() => _gateway);
        await using var embedded = services.BuildServiceProvider(validateScopes: true);
        await using var embeddedScope = embedded.CreateAsyncScope();
        var client = embeddedScope.ServiceProvider.GetRequiredService<IPartiesQueryClient>();
        _ = await client.GetPartyAsync("party-a", CancellationToken.None, (request, _) =>
        {
            request.Headers.Authorization = new("Bearer", "caller-provided");
            return ValueTask.CompletedTask;
        });
        _ = await client.GetPartyAsync("party-a", CancellationToken.None);
        _gateway.Requests.First().Authorization.ShouldBe("Bearer caller-provided");
        _gateway.Requests.Last().Authorization.ShouldBe(relay ? $"Bearer {Marker}-a" : null);
    }

    private WebApplicationFactory<global::Program> Host(bool authentication = true, bool gateway = true)
        => new WebApplicationFactory<global::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Test");
            if (authentication)
            {
                builder.UseSetting("Authentication:OpenIdConnect:Authority", "https://idp.example/realms/test");
                builder.UseSetting("Authentication:OpenIdConnect:ClientId", "parties-ui");
                builder.UseSetting("Authentication:OpenIdConnect:ClientSecret", "test-only");
            }

            if (gateway)
            {
                builder.UseSetting("Parties:BaseUrl", "https://gateway.example/");
                builder.UseSetting("Parties:Tenant", "test-tenant");
            }

            builder.ConfigureServices(services =>
            {
                services.AddSingleton(new FrontComposerUserTokenStore(_clock));
                var provider = Substitute.For<ILoggerProvider>();
                provider.CreateLogger(Arg.Any<string>()).Returns(_log);
                _log.IsEnabled(Arg.Any<LogLevel>()).Returns(true);
                services.AddLogging(logging => logging.AddProvider(provider).AddFilter("System.Net.Http", LogLevel.Trace));
                foreach (string name in new[] { nameof(IPartiesQueryClient), nameof(IPartiesCommandClient), nameof(IAdminPortalGdprClient) })
                {
                    services.AddHttpClient(name).ConfigurePrimaryHttpMessageHandler(() => _gateway);
                }
            });
        });

    private async Task<(ClaimsPrincipal Principal, string Cookie)> SignInAsync(
        WebApplicationFactory<global::Program> host,
        string user,
        string tenantClaim = PartiesClaimTypes.EventStoreTenant,
        string tenant = "test-tenant",
        int? ticketMinutes = null)
    {
        using var scope = host.Services.CreateScope();
        IServiceProvider services = scope.ServiceProvider;
        var context = new DefaultHttpContext { RequestServices = services };
        var scheme = (await services.GetRequiredService<IAuthenticationSchemeProvider>()
            .GetSchemeAsync(FrontComposerTokenRelayServiceExtensions.OidcChallengeScheme).ConfigureAwait(false))!;
        var options = services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get(scheme.Name);
        var identity = new ClaimsIdentity(
            [
                new Claim(PartiesClaimTypes.Subject, $"user-{user}"),
                new Claim(tenantClaim, tenant),
                new Claim(PartiesClaimTypes.PartyId, $"party-{user}"),
                new Claim("roles", PartiesRoles.Consumer),
            ], scheme.Name, PartiesClaimTypes.Subject, options.TokenValidationParameters.RoleClaimType);
        var properties = new AuthenticationProperties
        {
            ExpiresUtc = ticketMinutes.HasValue ? _clock.GetUtcNow().AddMinutes(ticketMinutes.Value) : null,
        };
        properties.StoreTokens(
        [
            new AuthenticationToken { Name = "access_token", Value = $"{Marker}-{user}" },
            new AuthenticationToken { Name = "id_token", Value = $"{Marker}-id" },
            new AuthenticationToken { Name = "refresh_token", Value = $"{Marker}-refresh" },
            new AuthenticationToken { Name = "expires_at", Value = _clock.GetUtcNow().AddMinutes(5).ToString("O", CultureInfo.InvariantCulture) },
        ]);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), properties, scheme.Name);
        var received = new TicketReceivedContext(context, scheme, options, ticket);
        await options.Events.TicketReceived(received).ConfigureAwait(false);
        await context.SignInAsync(options.SignInScheme!, received.Principal!, received.Properties).ConfigureAwait(false);
        var cookie = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(options.SignInScheme);
        string header = context.Response.Headers.SetCookie.Single()!.Split(';')[0];
        AssertSafe(header);
        var saved = cookie.TicketDataFormat.Unprotect(header.Split('=', 2)[1])!;
        saved.Properties.GetTokens().ShouldBeEmpty();
        AssertSafe(string.Join(" ", saved.Properties.Items.Values.Concat(saved.Principal.Claims.Select(claim => claim.Value))));
        saved.Principal.FindFirst(FrontComposerTokenSession.ClaimType).ShouldNotBeNull();
        return (saved.Principal, header);
    }

    private static ConsumerProfileUpdateRequest Update()
        => new() { PersonDetails = new() { FirstName = "Test", LastName = "User" } };

    private static void ActivateCircuit(IServiceProvider services, ClaimsPrincipal principal)
    {
        SetPrincipal(services, principal);
        services.GetRequiredService<CircuitServicesAccessor>().Services = services;
    }

    private static void SetPrincipal(IServiceProvider services, ClaimsPrincipal principal)
    {
        var provider = (IHostEnvironmentAuthenticationStateProvider)services.GetRequiredService<AuthenticationStateProvider>();
        provider.SetAuthenticationState(Task.FromResult(new AuthenticationState(principal)));
    }

    private static async Task AssertSignInAsync(Func<Task> operation)
    {
        var error = await Should.ThrowAsync<PartiesClientException>(operation).ConfigureAwait(false);
        StatusPresentation.FromClientException(error).ShouldBe(StatusKind.SignInRequired);
        AssertSafe(error.ToString());
    }

    private void AssertSafeLogs()
    {
        var messages = _log.ReceivedCalls().Where(call => call.GetMethodInfo().Name == "Log")
            .Select(call => string.Join(" ", call.GetArguments().Take(4))).ToArray();
        messages.ShouldNotBeEmpty();
        AssertSafe(string.Join(Environment.NewLine, messages));
    }

    private static void AssertSafe(string text)
    {
        text.ShouldNotContain(Marker);
        text.ShouldNotContain("Authorization: Bearer", Case.Insensitive);
    }
}
