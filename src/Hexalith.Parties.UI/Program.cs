using System.Globalization;

using Hexalith.Commons.ServiceDefaults;
using Hexalith.FrontComposer.Shell.Extensions;
using Hexalith.Parties.AdminPortal.Extensions;
using Hexalith.Parties.AdminPortal.Services;
using Hexalith.Parties.Client.Abstractions;
using Hexalith.Parties.Client.AdminPortal;
using Hexalith.Parties.ConsumerPortal.Services;
using Hexalith.Parties.Contracts.Authorization;
using Hexalith.Parties.Picker.Extensions;
using Hexalith.Parties.UI;
using Hexalith.Parties.UI.Authentication;
using Hexalith.Parties.UI.Components;
using Hexalith.Parties.UI.Extensions;
using Hexalith.Parties.UI.IdentityBinding;
using Hexalith.Parties.UI.Services;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// The Playwright accessibility host runs under the explicit Test environment. Static web assets are
// enabled automatically only in Development, so opt the Test host in before MapStaticAssets builds
// its endpoints; otherwise blazor.web.js and Fluent/FrontComposer RCL assets fail and the lane tests
// an SSR-only page instead of the interactive keyboard surface.
if (builder.Environment.IsEnvironment("Test"))
{
    builder.WebHost.UseStaticWebAssets();
}

builder.AddHexalithServiceDefaults(ConfigurePartiesServiceDefaults);

// ADR-030 — ValidateScopes=true so a Singleton capturing a Scoped service fails at boot
// (not silently leak across tenants). MUST sit on the host builder before service resolution.
builder.Host.UseDefaultServiceProvider(o => o.ValidateScopes = true);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options => options.RootComponents.RegisterHexalithPartyPickerCustomElement());

builder.Services.AddFluentUIComponents();

builder.Services.AddHttpContextAccessor();

// Quickstart chains AddLocalization + AddHexalithShellLocalization + AddHexalithFrontComposer.
builder.Services.Configure<Hexalith.FrontComposer.Shell.Options.FrontComposerRouteOptions>(options =>
    options.ReservedSegments.UnionWith(["admin", "me", "no-party-binding"]));
builder.Services.AddHexalithFrontComposerQuickstart(o => o.ScanAssemblies(typeof(Program).Assembly));
builder.Services.AddFrontComposerDevMode(builder.Environment);
builder.Services.AddHexalithDomain<PartiesUiDomainMarker>();
builder.Services.AddHexalithPartiesAdminPortal();
builder.Services.AddHexalithPartyPicker();

// Story 1.3 (AR-D2) — register the role-claim Admin + Consumer policies UNCONDITIONALLY (not gated
// on authEnabled). <AuthorizeView Policy=…> on the nav entries and [Authorize(Policy = …)] on the
// /admin + /me areas must resolve these policies whether or not interactive OIDC is wired (tests,
// degraded boot). Mirrors Hexalith.Tenants.UI's unconditional AddAuthorizationCore(AddPolicy(...)).
builder.Services.AddPartiesUiAuthorization();

// Story 1.4 (AR-D2) — register the fail-closed party_id claim-resolution services UNCONDITIONALLY
// (not gated on authEnabled), mirroring AddPartiesUiAuthorization above. The Scoped PartyIdClaimResolver
// must resolve in every boot mode (tests, degraded boot, full sign-in) so RoleLandingRedirect can divert
// an unbound Consumer away from /me. The IClaimsTransformation it also registers is only INVOKED when
// UseAuthentication is wired, so unconditional registration is harmless. Both are Scoped (ADR-030):
// ValidateScopes=true (line 13) fails the boot if a Singleton captures them.
builder.Services.AddPartiesUiClaimsResolution();

// Story 1.5 (AR-D3 / ADR-030) — register the consumer self-scope choke point UNCONDITIONALLY (not
// gated on partiesClientEnabled), mirroring AddPartiesUiAuthorization / AddPartiesUiClaimsResolution
// above. The Scoped ISelfScopedPartiesClient is the SINGLE own-data-only data path for a Consumer: it
// resolves and injects the consumer's own party_id and, by the shape of its interface, can never issue
// list/search. It is Scoped (claims/circuit-derived); ValidateScopes=true (line 13) fails the boot if a
// Singleton captures it. Its gateway-client dependencies are resolved LAZILY — nothing resolves the
// accessor until a consumer data page exists (today /me is an empty stub), so unconditional registration
// composes cleanly even in a no-Parties:BaseUrl (degraded/test) boot.
builder.Services.AddSelfScopedPartiesClient();
builder.Services.AddScoped<IConsumerProfileDataClient, ConsumerProfileDataClient>();
builder.Services.AddScoped<IConsumerProfileEditClient, ConsumerProfileEditClient>();
builder.Services.AddScoped<IConsumerConsentClient, ConsumerConsentClient>();
builder.Services.AddScoped<IConsumerPrivacyExportClient, ConsumerPrivacyExportClient>();
builder.Services.AddScoped<IConsumerPrivacyErasureClient, ConsumerPrivacyErasureClient>();
builder.Services.AddScoped<IConsumerPrivacyProcessingClient, ConsumerPrivacyProcessingClient>();

// Story 4.2 — host-owned admin-link identity binding provisioning. This stays outside the Parties
// command/event/projection stream: the runtime source remains the IdP party_id claim, while this service
// owns operator audit metadata, optimistic version checks, IdP attribute updates, and reconciliation.
builder.Services.AddIdentityBindingProvisioning();

// Story 1.7 (AR-D6 / ADR-030) — register the shared live-freshness mechanism (SignalR projection
// subscription + the optimistic-reconcile primitive + the degraded fallback) UNCONDITIONALLY (not gated
// on partiesClientEnabled), mirroring AddSelfScopedPartiesClient above. All services are Scoped
// (per-circuit; the multi-tenant BFF must never share one tenant/token Singleton connection across users),
// so ValidateScopes=true (line 13) fails the boot if a Singleton captures them. Composition is lazy/inert:
// the stream stays inert when EventStore:SignalR:HubUrl is empty/whitespace (test/degraded boot → nothing
// connects, IsConnected=false → polling fallback) and nothing resolves until a screen consumes the
// primitive (no page does yet — this story ships the mechanism + tests). No page/route/[Command] here.
builder.Services.AddPartiesProjectionFreshness(builder.Configuration);

// AR-D5 — FrontComposer owns the sign-in and the per-session server-side token store.
bool authEnabled =
    Uri.TryCreate(builder.Configuration["Authentication:OpenIdConnect:Authority"], UriKind.Absolute, out Uri? oidcAuthority)
    && !string.IsNullOrWhiteSpace(builder.Configuration["Authentication:OpenIdConnect:ClientId"])
    && !string.IsNullOrWhiteSpace(builder.Configuration["Authentication:OpenIdConnect:ClientSecret"]);

if (authEnabled)
{
    builder.Services.AddHexalithFrontComposerServerSecurity(o => o.UseKeycloak(
        oidcAuthority!,
        builder.Configuration["Authentication:OpenIdConnect:ClientId"]!,
        builder.Configuration["Authentication:OpenIdConnect:ClientSecret"]!,
        tenantClaimType: PartiesUiAuthorization.TenantClaimType,
        userClaimType: PartiesClaimTypes.Subject));

    // FrontComposer needs the saved tokens during TicketReceived. Remove them before
    // the cookie handler serializes the ticket, retaining the local session claim.
    builder.Services.PostConfigure<OpenIdConnectOptions>(
        FrontComposerTokenRelayServiceExtensions.OidcChallengeScheme,
        options =>
        {
            options.TokenValidationParameters.RoleClaimType = "roles";
            Func<TicketReceivedContext, Task> capture = options.Events.OnTicketReceived;
            options.Events.OnTicketReceived = async context =>
            {
                IServiceProvider services = context.HttpContext.RequestServices;
                if (context.Principal is { } principal)
                {
                    context.Principal = await services.GetRequiredService<IClaimsTransformation>()
                        .TransformAsync(principal).ConfigureAwait(false);
                }

                // An interactive circuit can survive its cookie. Never let the relay outlive
                // either expiry, and leave missing or invalid token expiries fail-closed.
                if (context.Properties is { } properties
                    && DateTimeOffset.TryParse(properties.GetTokenValue("expires_at"), CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal, out DateTimeOffset accessExpiry))
                {
                    CookieAuthenticationOptions cookie = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                        .Get(options.SignInScheme);
                    DateTimeOffset ticketExpiry = properties.ExpiresUtc
                        ?? (properties.IssuedUtc ?? cookie.TimeProvider!.GetUtcNow()) + cookie.ExpireTimeSpan;
                    if (ticketExpiry < accessExpiry)
                    {
                        properties.UpdateTokenValue("expires_at", ticketExpiry.ToString("O", CultureInfo.InvariantCulture));
                    }
                }

                await capture(context).ConfigureAwait(false);
                context.Properties?.StoreTokens([]);
            };
        });
}

builder.Services.AddPartiesGatewayClients(builder.Configuration, authEnabled, requireAuthorization: true);

bool adminPortalE2eFixtureEnabled = PartiesAdminPortalE2eFixture.IsEnabled(builder.Configuration, builder.Environment);
if (adminPortalE2eFixtureEnabled)
{
    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = PartiesAdminPortalE2eAuthenticationHandler.AuthenticationScheme;
            options.DefaultChallengeScheme = PartiesAdminPortalE2eAuthenticationHandler.AuthenticationScheme;
        })
        .AddScheme<AuthenticationSchemeOptions, PartiesAdminPortalE2eAuthenticationHandler>(
            PartiesAdminPortalE2eAuthenticationHandler.AuthenticationScheme,
            _ => { });
    builder.Services.AddSingleton<PartiesAdminPortalE2eFixtureState>();
    builder.Services.AddScoped<PartiesAdminPortalE2eWorkerScope>();
    builder.Services.Replace(ServiceDescriptor.Scoped<AuthenticationStateProvider, PartiesAdminPortalE2eAuthenticationStateProvider>());
    builder.Services.Replace(ServiceDescriptor.Scoped<Hexalith.FrontComposer.Contracts.Rendering.IUserContextAccessor, PartiesAdminPortalE2eUserContextAccessor>());
    builder.Services.Replace(ServiceDescriptor.Scoped<IAdminPortalAuthorizationService, PartiesAdminPortalE2eAuthorizationService>());
    builder.Services.Replace(ServiceDescriptor.Scoped<IPartiesAdminPortalApiClient, PartiesAdminPortalE2eApiClient>());
    builder.Services.Replace(ServiceDescriptor.Scoped<IAdminPortalGdprClient, PartiesAdminPortalE2eApiClient>());
    builder.Services.Replace(ServiceDescriptor.Scoped<IPartiesQueryClient, PartiesAdminPortalE2ePartiesQueryClient>());
    builder.Services.Replace(ServiceDescriptor.Scoped<IPartiesCommandClient, PartiesAdminPortalE2ePartiesCommandClient>());
}

// The internal browser specimen needs a valid shell scope. Ordinary routes continue to use
// the context selected above, and Production never registers this specimen wrapper.
if (Hexalith.Parties.UI.Components.Specimens.PartiesAccessibilitySpecimenRoutes.IsEnabled(builder.Configuration, builder.Environment))
{
    PartiesAccessibilitySpecimenUserContextAccessor.Register(builder.Services);
}

WebApplication app = builder.Build();

app.MapStaticAssets();
app.UseStaticFiles();
app.UseRequestLocalization();

if (authEnabled || adminPortalE2eFixtureEnabled)
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(
        typeof(Hexalith.FrontComposer.Shell.Components.Layout.FrontComposerShell).Assembly,
        typeof(Hexalith.Parties.AdminPortal.Components.PartiesAdminPortal).Assembly,
        typeof(Hexalith.Parties.ConsumerPortal.Components.MyProfilePage).Assembly);

if (authEnabled)
{
    _ = app.MapHexalithFrontComposerAuthenticationEndpoints();
}
else if (adminPortalE2eFixtureEnabled)
{
    app.MapGet("/authentication/challenge", () => Results.Unauthorized()).AllowAnonymous();
}

app.MapHexalithDefaultEndpoints(ConfigurePartiesServiceDefaults);

if (adminPortalE2eFixtureEnabled)
{
    app.MapGet(
        "/__parties/specimens/consumer-portal/privacy-contact",
        () => Results.Text("Privacy contact fixture"));
    app.MapGet(
        PartiesAdminPortalE2eFixture.RequestsRoute,
        (HttpContext httpContext, PartiesAdminPortalE2eFixtureState state) =>
            Results.Json(state.ForWorker(PartiesAdminPortalE2eFixture.WorkerKey(httpContext)).Snapshot()));
    app.MapPost(
        PartiesAdminPortalE2eFixture.ResetRoute,
        (HttpContext httpContext, PartiesAdminPortalE2eFixtureState state) =>
        {
            state.ForWorker(PartiesAdminPortalE2eFixture.WorkerKey(httpContext)).Reset();
            return Results.NoContent();
        });
    app.MapPost(
        PartiesAdminPortalE2eFixture.ConsumerProfileLoadGateArmRoute,
        (HttpContext httpContext, PartiesAdminPortalE2eFixtureState state) =>
        {
            state.ForWorker(PartiesAdminPortalE2eFixture.WorkerKey(httpContext)).ConsumerProfileLoadGate.Arm();
            return Results.NoContent();
        });
    app.MapPost(
        PartiesAdminPortalE2eFixture.ConsumerProfileLoadGateReleaseRoute,
        (HttpContext httpContext, PartiesAdminPortalE2eFixtureState state) =>
        {
            state.ForWorker(PartiesAdminPortalE2eFixture.WorkerKey(httpContext)).ConsumerProfileLoadGate.Release();
            return Results.NoContent();
        });
    app.MapPost(
        PartiesAdminPortalE2eFixture.ConsumerProfileSaveGateArmRoute,
        (HttpContext httpContext, PartiesAdminPortalE2eFixtureState state) =>
        {
            state.ForWorker(PartiesAdminPortalE2eFixture.WorkerKey(httpContext)).ConsumerProfileSaveGate.Arm();
            return Results.NoContent();
        });
    app.MapPost(
        PartiesAdminPortalE2eFixture.ConsumerProfileSaveGateReleaseRoute,
        (HttpContext httpContext, PartiesAdminPortalE2eFixtureState state) =>
        {
            state.ForWorker(PartiesAdminPortalE2eFixture.WorkerKey(httpContext)).ConsumerProfileSaveGate.Release();
            return Results.NoContent();
        });
}

app.Run();

static void ConfigurePartiesServiceDefaults(HexalithServiceDefaultsOptions options)
{
    options.HealthEndpointPath = "/health";
    options.LivenessEndpointPath = "/alive";
    options.ReadinessEndpointPath = "/ready";
    options.RegisterDefaultSelfCheck = false;
    options.ActivitySourceNames.Add("Hexalith.Parties");
}

/// <summary>
/// Entry point class, made partial for WebApplicationFactory test access.
/// </summary>
public partial class Program;
