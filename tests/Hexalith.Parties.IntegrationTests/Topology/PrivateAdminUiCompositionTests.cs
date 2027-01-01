extern alias adminui;

using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;

using Hexalith.EventStore.ServiceDefaults.Authentication;
using Hexalith.EventStore.SignalR;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

using Composition = adminui::Hexalith.Parties.EventStoreAdminUI.TestHost.PrivateAdminUiComposition;

namespace Hexalith.Parties.IntegrationTests.Topology;

/// <summary>Exercises actual SDK UI services and HTTP composition; complete catalog/Dapr qualification remains the real topology's responsibility.</summary>
[Collection("Non-parallel")]
public sealed class PrivateAdminUiCompositionTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DiscoveryUsesNativeEmptyResponseOrGenuineUnmatchedClientOnly404(bool privateClient)
    {
        WebApplication app = Build(privateClient);
        await using var lifetime = app.ConfigureAwait(true);
        await app.StartAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        using HttpClient client = app.GetTestClient();
        client.BaseAddress = new Uri("http://localhost");
        app.Services.GetRequiredService<JwtHostInventory>().Report.ShouldContainKey("Bearer/human-bearer");
        if (privateClient)
        {
            HttpContext discovery = await app.GetTestServer().SendAsync(context =>
            {
                context.Request.Method = HttpMethods.Get;
                context.Request.Path = "/dapr/subscribe";
            }, TestContext.Current.CancellationToken).ConfigureAwait(true);
            discovery.GetEndpoint().ShouldBeNull();
        }
        else
        {
            using HttpResponseMessage anonymous = await client.GetAsync("/dapr/subscribe", TestContext.Current.CancellationToken).ConfigureAwait(true);
            anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
            client.DefaultRequestHeaders.Add(DaprAppChannelToken.HeaderName, app.Configuration[DaprAppChannelToken.ConfigurationKey]);
        }
        using HttpResponseMessage result = await client.GetAsync("/dapr/subscribe", TestContext.Current.CancellationToken).ConfigureAwait(true);
        result.StatusCode.ShouldBe(privateClient ? HttpStatusCode.NotFound : HttpStatusCode.OK);
        result.Headers.Location.ShouldBeNull("Discovery must not become an HTTPS redirect.");
        if (!privateClient) { (await result.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe("[]"); }
    }

    [Fact]
    public async Task PrivateUiServesExactNativeAssetsAndRetainsAuthentication()
    {
        WebApplication app = Build(privateClient: true);
        await using var lifetime = app.ConfigureAwait(true);
        await app.StartAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        using HttpClient client = app.GetTestClient();
        client.BaseAddress = new Uri("https://localhost");
        foreach (string path in new[] { "/secured-control", "/settings", "/css/app.css" })
        {
            using HttpResponseMessage denied = await client.GetAsync(path, TestContext.Current.CancellationToken).ConfigureAwait(true);
            denied.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, path);
        }
        await AuthenticateAsync(app, client).ConfigureAwait(true);
        foreach (string relative in new[] { "css/app.css", "js/interop.js", "js/download.js" })
        {
            byte[] body = await client.GetByteArrayAsync("/" + relative, TestContext.Current.CancellationToken).ConfigureAwait(true);
            body.ShouldBe(await File.ReadAllBytesAsync(NativeAssetPath(relative), TestContext.Current.CancellationToken));
            body.ShouldBe(await File.ReadAllBytesAsync(Path.Combine(OutputRoot, "wwwroot", relative), TestContext.Current.CancellationToken));
        }
        using HttpResponseMessage fluent = await client.GetAsync("/_content/Microsoft.FluentUI.AspNetCore.Components/Microsoft.FluentUI.AspNetCore.Components.bundle.scp.css", TestContext.Current.CancellationToken).ConfigureAwait(true);
        fluent.StatusCode.ShouldBe(HttpStatusCode.OK);
        fluent.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("text/css");
        (await fluent.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)).Length.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task PrivateUiRendersTheNativeRazorApplication()
    {
        WebApplication app = Build(privateClient: true);
        await using var lifetime = app.ConfigureAwait(true);
        await app.StartAsync(TestContext.Current.CancellationToken).ConfigureAwait(true);
        using HttpClient client = app.GetTestClient();
        client.BaseAddress = new Uri("https://localhost");
        await AuthenticateAsync(app, client).ConfigureAwait(true);
        string page = await client.GetStringAsync("/settings", TestContext.Current.CancellationToken).ConfigureAwait(true);
        AssertSettingsPage(page);
    }

    /// <summary>Checks the authorized page from the selected EventStore UI in both test hosts.</summary>
    internal static void AssertSettingsPage(string page)
    {
        page.ShouldContain("<title>Settings - Event Store Admin</title>", Case.Sensitive);
        page.ShouldContain("Editable Admin dashboard preferences are deferred to the Admin shell and accessibility slice.", Case.Sensitive);
        page.ShouldContain("css/app.css");
        page.ShouldContain("js/interop.js");
        page.ShouldContain("js/download.js");
        page.ShouldContain("_framework/blazor.web.js");
        page.ShouldNotContain("Something went wrong");
        page.ShouldNotContain("Authentication required");
        page.ShouldNotContain("settings-access-denied");
    }

    /// <summary>Resolves the exact native source asset bound by the completed application artifact build.</summary>
    internal static string NativeAssetPath(string relative)
    {
        string row = File.ReadLines(Path.Combine(OutputRoot, "native-admin-ui-artifact.tsv"))
            .Single(line => line.StartsWith("sourceProject|", StringComparison.Ordinal));
        string project = row["sourceProject|".Length..];
        return Path.Combine(Path.GetDirectoryName(project)!, "wwwroot", relative);
    }

    private static string OutputRoot => typeof(Composition).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "PrivateAdminUiOutputRoot").Value!;

    private static async Task AuthenticateAsync(WebApplication app, HttpClient client)
    {
        // The native UI exposes its scoped AdminApiAccessTokenProvider through this delegate.
        var provider = app.Services.GetRequiredService<EventStoreSignalRClientOptions>().AccessTokenProvider;
        string? token = await provider.ShouldNotBeNull().Invoke().ConfigureAwait(true);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>Builds a fresh Development host with isolated configuration for each startup attempt.</summary>
    internal static WebApplication Build(bool privateClient, Action<Dictionary<string, string?>>? configure = null)
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(Composition).Assembly.GetName().Name,
            EnvironmentName = Environments.Development,
            ContentRootPath = OutputRoot,
            WebRootPath = Path.Combine(OutputRoot, "wwwroot"),
        });
        builder.WebHost.UseTestServer();
        if (privateClient)
        {
            // Exercise the unmatched path even with an HTTPS redirect target available.
            builder.Services.AddHttpsRedirection(options => options.HttpsPort = 443);
        }

        // Isolate indexed settings as well as scalar values from appsettings and the environment.
        builder.Configuration.Sources.Clear();
        var settings = new Dictionary<string, string?>
        {
            [DaprAppChannelToken.ConfigurationKey] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            ["DAPR_HTTP_ENDPOINT"] = "http://127.0.0.1:1",
            ["EventStore:Authentication:Issuer"] = "https://localhost/dev-issuer",
            ["EventStore:Authentication:Audience"] = "eventstore-admin",
            ["EventStore:Authentication:AllowedAlgorithms:0"] = "HS256",
            ["EventStore:Authentication:Subject"] = "host-bootstrap-operator",
            ["EventStore:Authentication:Tenants:0"] = "acme",
            ["EventStore:Authentication:Domains:0"] = "orders",
            ["EventStore:Authentication:Permissions:0"] = "command:submit",
            ["EventStore:Authentication:SigningKey"] = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
            ["EventStore:Authentication:Authority"] = string.Empty,
        };
        configure?.Invoke(settings);
        builder.Configuration.AddInMemoryCollection(settings);
        Composition.AddNativeAdminUiServices(builder);
        WebApplication app = builder.Build();
        if (privateClient)
        {
            Composition.UsePrivateAuxiliaryAdminUI(app);
        }
        else
        {
            Composition.UseNativeAdminUi(app);
            // The upstream UI is outbound-only. Exercise real Dapr discovery solely
            // on the HTTP-only comparison host, behind the SDK's sidecar channel policy.
            app.MapSubscribeHandler().RequireEventStoreChannel();
        }
        app.MapGet("/secured-control", () => "protected").RequireAuthorization(EventStoreHttpHostSecurityExtensions.HumanPolicy);
        return app;
    }
}
