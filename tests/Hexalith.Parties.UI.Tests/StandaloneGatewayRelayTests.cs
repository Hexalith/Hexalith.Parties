using System.Globalization;
using System.Net;
using System.Security.Claims;

using Bunit;
using Bunit.TestDoubles;

using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.FrontComposer.Shell.Services.Auth;
using Hexalith.Parties.AdminPortal.Components;
using Hexalith.Parties.AdminPortal.Services;
using Hexalith.Parties.Client;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Client.AdminPortal;
using Hexalith.Parties.ConsumerPortal.Services;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.UI.Components;
using Hexalith.Parties.UI.Extensions;
using Hexalith.Parties.UI.Services;
using Hexalith.Parties.UI.Status;
using Hexalith.Tenants.Client.Projections;
using Hexalith.Tenants.Contracts.Enums;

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
using Microsoft.FluentUI.AspNetCore.Components;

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

    public static IEnumerable<TheoryDataRow<string, string, int, string?, string?>> OverlappingPages()
    {
        foreach ((string first, string second) in new[]
        {
            ("PartyIndex", "PartyIndex"), ("PartySearch", "PartySearch"), ("PartyIndex", "PartySearch"),
        })
        {
            foreach (int heldPage in new[] { 1, 2 })
            {
                yield return new(first, second, heldPage, "17", null);
                yield return new(first, second, heldPage, null, "17");
                yield return new(first, second, heldPage, "17", "43");
            }
        }
    }

    [Theory]
    [MemberData(nameof(OverlappingPages))]
    public async Task AdminPages_OverlappingResponses_RetainTheirOwnRowsAndHeadersAsync(
        string first, string second, int heldPage, string? firstAge, string? secondAge)
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a", role: PartiesRoles.TenantOwner);
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        var api = scope.ServiceProvider.GetRequiredService<IPartiesAdminPortalApiClient>();
        var state = scope.ServiceProvider.GetRequiredService<IDegradedStateAccessor>();
        var bothStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sendOther = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _gateway.OnPageAsync = async (operation, page) =>
        {
            operation.ShouldBe(page == 1 ? first : second);
            if (_gateway.Requests.Count == 2)
            {
                bothStarted.TrySetResult();
            }

            bool hold = page == heldPage;
            await (hold ? bothStarted : sendOther).Task.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);
            string? age = page == 1 ? firstAge : secondAge;
            return _gateway.Page(operation, page, page == 1 ? "First" : "Second", age is null ? null : "TrUe", age, hold);
        };

        Task<AdminPortalQueryMetadata> a = ReadPageAsync(api, first, 1, "First");
        Task<AdminPortalQueryMetadata> b = ReadPageAsync(api, second, 2, "Second");
        try
        {
            await _gateway.BodyStarted.ConfigureAwait(true);
            AssertSnapshot(state, heldPage == 1 ? firstAge : secondAge);
            sendOther.SetResult();
            await (heldPage == 1 ? b : a).WaitAsync(TimeSpan.FromSeconds(10));
            (heldPage == 1 ? a : b).IsCompleted.ShouldBeFalse();
            AssertSnapshot(state, heldPage == 1 ? secondAge : firstAge);
        }
        finally
        {
            sendOther.TrySetResult();
            _gateway.ReleaseBody();
            await Task.WhenAll(a, b);
        }

        AssertSnapshot(state, heldPage == 1 ? secondAge : firstAge);
        _gateway.Requests.Count.ShouldBe(2);
        _gateway.Requests.ShouldAllBe(request => request.Authorization == $"Bearer {Marker}-a" && request.Tenant == "test-tenant");
        AssertHeaders(await a.ConfigureAwait(true), firstAge is not null, firstAge);
        AssertHeaders(await b.ConfigureAwait(true), secondAge is not null, secondAge);
    }

    [Theory]
    [InlineData("PartyIndex", "TRUE", null, true, null)]
    [InlineData("PartySearch", "TrUe", null, true, null)]
    [InlineData("PartyIndex", "true", "private reason", true, null)]
    [InlineData("PartySearch", "true", "private reason", true, null)]
    [InlineData("PartyIndex", "true", "-1", true, null)]
    [InlineData("PartySearch", "true", "-1", true, null)]
    [InlineData("PartyIndex", "true", "0", true, "0")]
    [InlineData("PartySearch", "true", "0", true, "0")]
    [InlineData("PartyIndex", "true", "00017", true, "17")]
    [InlineData("PartySearch", "true", "00017", true, "17")]
    [InlineData("PartyIndex", "false", "43", false, null)]
    [InlineData("PartySearch", "false", "43", false, null)]
    [InlineData("PartyIndex", null, "43", false, null)]
    [InlineData("PartySearch", null, "43", false, null)]
    public async Task AdminPages_ParseOnlyDegradedIntegerAgeAsync(
        string operation, string? flag, string? age, bool degraded, string? expectedAge)
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a", role: PartiesRoles.TenantOwner);
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        _gateway.OnPageAsync = (query, page) => Task.FromResult(_gateway.Page(query, page, "Result", flag, age));
        var api = scope.ServiceProvider.GetRequiredService<IPartiesAdminPortalApiClient>();
        AdminPortalQueryMetadata metadata = await ReadPageAsync(api, operation, 1, "Result");
        AssertSnapshot(scope.ServiceProvider.GetRequiredService<IDegradedStateAccessor>(), expectedAge, degraded);
        AssertHeaders(metadata, degraded, expectedAge);
    }

    [Fact]
    public async Task AdminPages_TwoCircuits_KeepSuccessfulReadSnapshotsAfterFailureAndWriteAsync()
    {
        await using var host = Host();
        (ClaimsPrincipal first, _) = await SignInAsync(host, "a", role: PartiesRoles.TenantOwner);
        (ClaimsPrincipal second, _) = await SignInAsync(host, "b", role: PartiesRoles.TenantOwner);
        await using var firstScope = host.Services.CreateAsyncScope();
        await using var secondScope = host.Services.CreateAsyncScope();
        var firstState = firstScope.ServiceProvider.GetRequiredService<IDegradedStateAccessor>();
        var secondState = secondScope.ServiceProvider.GetRequiredService<IDegradedStateAccessor>();
        _gateway.OnPageAsync = (operation, page) => Task.FromResult(page == 1
            ? _gateway.Page(operation, page, "First", "true", "17", hold: true)
            : _gateway.Page(operation, page, "Second", "true", "43"));

        ActivateCircuit(firstScope.ServiceProvider, first);
        var firstApi = firstScope.ServiceProvider.GetRequiredService<IPartiesAdminPortalApiClient>();
        Task<AdminPortalQueryMetadata> pending = ReadPageAsync(firstApi, "PartyIndex", 1, "First");
        try
        {
            await _gateway.BodyStarted.ConfigureAwait(true);
            ActivateCircuit(secondScope.ServiceProvider, second);
            var secondApi = secondScope.ServiceProvider.GetRequiredService<IPartiesAdminPortalApiClient>();
            _ = await ReadPageAsync(secondApi, "PartySearch", 2, "Second");
            AssertSnapshots();
        }
        finally
        {
            _gateway.ReleaseBody();
            await pending.ConfigureAwait(true);
        }

        AssertSnapshots();
        ActivateCircuit(firstScope.ServiceProvider, first);
        _gateway.OnPageAsync = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
        {
            Headers = { RetryAfter = new(TimeSpan.Zero) },
        });
        var failure = await Should.ThrowAsync<AdminPortalQueryException>(() => firstApi.ListPartiesAsync(new(1, 20, null, null), default));
        failure.StatusCode.ShouldBe(503);
        AssertSnapshots();

        var commands = firstScope.ServiceProvider.GetRequiredService<IPartiesCommandClient>();
        (await commands.DeactivatePartyAsync("party-a", default)).ShouldBe("accepted");
        AssertSnapshots();
        _gateway.Requests.First().Authorization.ShouldBe($"Bearer {Marker}-a");
        _gateway.Requests.Single(request => request.Operation == "PartySearch").Authorization.ShouldBe($"Bearer {Marker}-b");
        _gateway.Requests.Last().Authorization.ShouldBe($"Bearer {Marker}-a");

        void AssertSnapshots()
        {
            AssertSnapshot(firstState, "17");
            AssertSnapshot(secondState, "43");
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task AdminPages_GridAnnouncesOnlyItsOwnResponseAsync(bool search, bool degraded)
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a", role: PartiesRoles.TenantOwner);
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        using var context = new BunitContext();
        var cut = await RenderGridAsync(context, scope.ServiceProvider, search);
        string operation = search ? "PartySearch" : "PartyIndex";
        string independent = search ? "PartyIndex" : "PartySearch";
        _gateway.OnPageAsync = (query, page) => Task.FromResult(page == 1
            ? _gateway.Page(query, page, "Admitted", degraded ? "true" : null, degraded ? "17" : null, hold: true, totalCount: 41)
            : _gateway.Page(query, page, "Independent", degraded ? null : "true", degraded ? null : "43", totalCount: 61));

        Task loading = SubmitAsync(cut);
        try
        {
            await _gateway.BodyStarted.ConfigureAwait(true);
            var api = scope.ServiceProvider.GetRequiredService<IPartiesAdminPortalApiClient>();
            _ = await ReadPageAsync(api, independent, 2, "Independent");
            loading.IsCompleted.ShouldBeFalse();
            AssertSnapshot(scope.ServiceProvider.GetRequiredService<IDegradedStateAccessor>(), degraded ? null : "43");
        }
        finally
        {
            _gateway.ReleaseBody();
            await loading.WaitAsync(TimeSpan.FromSeconds(10));
        }

        _gateway.Requests.Select(request => request.Operation).ShouldBe(["PartyIndex", operation, independent]);
        cut.Find("table").TextContent.ShouldContain("Admitted");
        cut.Markup.ShouldNotContain("Initial");
        cut.Markup.ShouldNotContain("Independent");
        AssertGrid(cut, degraded ? "Data may be stale or degraded" : "Parties loaded", totalPages: 3, totalCount: 41);

        _gateway.OnPageAsync = (query, page) => Task.FromResult(_gateway.Page(query, page, "Recovered", totalCount: 1));
        await SubmitAsync(cut);
        cut.Find("table").TextContent.ShouldContain("Recovered");
        cut.Markup.ShouldNotContain("Admitted");
        AssertGrid(cut, "Parties loaded", totalPages: 1, totalCount: 1);
    }

    [Theory]
    [InlineData(false, HttpStatusCode.OK, "Data may be stale or degraded")]
    [InlineData(true, HttpStatusCode.OK, "Data may be stale or degraded")]
    [InlineData(false, HttpStatusCode.Unauthorized, "Sign-in is required")]
    [InlineData(true, HttpStatusCode.Unauthorized, "Sign-in is required")]
    [InlineData(false, HttpStatusCode.Forbidden, "Administrator access is required")]
    [InlineData(true, HttpStatusCode.Forbidden, "Administrator access is required")]
    public async Task AdminPages_GridClearsSelectionOnEmptyOrDeniedReadAsync(bool search, HttpStatusCode status, string outcome)
    {
        await using var host = Host();
        (ClaimsPrincipal principal, _) = await SignInAsync(host, "a", role: PartiesRoles.TenantOwner);
        await using var scope = host.Services.CreateAsyncScope();
        ActivateCircuit(scope.ServiceProvider, principal);
        using var context = new BunitContext();
        var cut = await RenderGridAsync(context, scope.ServiceProvider, search);
        _gateway.OnPageAsync = (query, page) => Task.FromResult(_gateway.Page(query, page, "Projection", stale: true));
        await SubmitAsync(cut);
        AssertGrid(cut, "Data may be stale or degraded", totalPages: 2, totalCount: 27);
        AssertSnapshot(scope.ServiceProvider.GetRequiredService<IDegradedStateAccessor>(), null);
        cut.FindAll("fluent-button").Single(button => button.TextContent.Trim() == "Projection").Click();
        cut.WaitForAssertion(() => cut.Find(".hx-parties-admin__detail").TextContent.ShouldContain("Profile party-Projection"));

        _gateway.Status = status;
        _gateway.OnPageAsync = (query, page) => Task.FromResult(_gateway.Page(query, page, "Empty", "true", "17", totalCount: 0));
        await SubmitAsync(cut);
        _gateway.Requests.Last().Operation.ShouldBe(search ? "PartySearch" : "PartyIndex");
        cut.Markup.ShouldNotContain("Projection");
        cut.Find(".hx-parties-admin__detail").GetAttribute("data-sheet-open").ShouldBe("false");
        AssertSafe(cut.Markup);
        AssertGrid(cut, outcome, totalPages: 0, totalCount: 0);
    }

    private async Task<IRenderedComponent<PartiesAdminPortal>> RenderGridAsync(
        BunitContext context, IServiceProvider services, bool search)
    {
        var tenant = new TenantLocalState { TenantId = "test-tenant", Status = TenantStatus.Active };
        tenant.Members["user-a"] = TenantRole.TenantOwner;
        await services.GetRequiredService<ITenantProjectionStore>().SaveAsync(tenant).ConfigureAwait(false);
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddFluentUIComponents();
        context.Services.AddSingleton(services.GetRequiredService<AuthenticationStateProvider>());
        context.Services.AddSingleton(services.GetRequiredService<IAdminPortalAuthorizationService>());
        context.Services.AddSingleton(services.GetRequiredService<AdminPortalPartyQueryService>());
        context.Services.AddSingleton(services.GetRequiredService<AdminPortalEventStoreAdminLinks>());
        context.Services.AddSingleton(services.GetRequiredService<AdminPortalGdprStateCoordinator>());
        context.Services.AddSingleton(services.GetRequiredService<PartiesAdminListCoordinator>());
        context.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        _gateway.OnPageAsync = (query, page) => Task.FromResult(_gateway.Page(query, page, "Initial"));
        var cut = context.Render<PartiesAdminPortal>(parameters => parameters
            .Add(component => component.ContextKey, tenant.TenantId)
            .Add(component => component.SearchDebounceDelay, TimeSpan.FromHours(1)));
        cut.WaitForAssertion(() => cut.Find("table").TextContent.ShouldContain("Initial"));
        AssertGrid(cut, "Parties loaded", totalPages: 2, totalCount: 27);
        cut.FindAll("fluent-button").Single(button => button.TextContent.Trim() == "Email").HasAttribute("disabled").ShouldBeFalse();
        if (search)
        {
            var input = cut.FindComponent<FluentTextInput>();
            await cut.InvokeAsync(() => input.Instance.ValueChanged.InvokeAsync("needle")).ConfigureAwait(false);
        }

        return cut;
    }

    private static Task SubmitAsync(IRenderedComponent<PartiesAdminPortal> cut)
    {
        var submit = cut.FindComponents<FluentButton>().Single(button => button.Find("fluent-button").TextContent.Trim() == "Search");
        return cut.InvokeAsync(() => submit.Instance.OnClick.InvokeAsync());
    }

    private static void AssertGrid(IRenderedComponent<PartiesAdminPortal> cut, string status, int totalPages, int totalCount)
    {
        cut.Find(".hx-parties-admin__status[role='status'][aria-live='polite']").TextContent.ShouldBe(status);
        cut.Find(".hx-parties-admin__paging span").TextContent.ShouldBe($"Page 1 of {totalPages}, {totalCount} total");
        var paging = cut.FindAll(".hx-parties-admin__paging fluent-button");
        paging[0].HasAttribute("disabled").ShouldBeTrue();
        paging[1].HasAttribute("disabled").ShouldBe(totalPages <= 1);
    }

    private static async Task<AdminPortalQueryMetadata> ReadPageAsync(
        IPartiesAdminPortalApiClient api, string operation, int page, string expectedName)
    {
        if (operation == "PartySearch")
        {
            var result = await api.SearchPartiesAsync(new(expectedName, page, 20, null, null), default).ConfigureAwait(false);
            result.Payload.Page.ShouldBe(page);
            result.Payload.Items.Single().Party.DisplayName.ShouldBe(expectedName);
            return result.Metadata;
        }

        var list = await api.ListPartiesAsync(new(page, 20, null, null), default).ConfigureAwait(false);
        list.Payload.Page.ShouldBe(page);
        list.Payload.Items.Single().DisplayName.ShouldBe(expectedName);
        return list.Metadata;
    }

    private static void AssertHeaders(AdminPortalQueryMetadata metadata, bool degraded, string? age)
    {
        (metadata.ServiceDegraded, metadata.StaleDataAge).ShouldBe((degraded, age));
        metadata.IsNotModified.ShouldBeFalse();
    }

    private static void AssertSnapshot(IDegradedStateAccessor state, string? age, bool? degraded = null)
    {
        state.IsDegraded.ShouldBe(degraded ?? age is not null);
        state.StaleDataAgeSeconds?.ToString(CultureInfo.InvariantCulture).ShouldBe(age);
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
                services.AddSingleton<ITenantProjectionStore, InMemoryTenantProjectionStore>();
                services.Configure<PartiesAdminPortalOptions>(options => options.RichSearchProbeBaseAddress = new("https://gateway.example/"));
                services.AddHttpClient("parties-admin-portal-richsearch").ConfigurePrimaryHttpMessageHandler(() => _gateway);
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
        int? ticketMinutes = null,
        string role = PartiesRoles.Consumer)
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
                new Claim("roles", role),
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
